using System;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// RESULTADO DE UNA PELEA DE MAZMORRA  (lo que recibe la UI)
// ─────────────────────────────────────────────────────────────────────────────
public class ResultadoMazmorra
{
    public bool victoria;             // true si ganó el Dios (lado A)
    public int nivel;                 // nivel de mazmorra jugado
    public ResultadoCombate resultado; // resultado crudo del motor de combate
    public ItemEquipo recompensa;     // pieza obtenida (null si derrota)
}

// ─────────────────────────────────────────────────────────────────────────────
// CONTROLADOR DE MAZMORRA PvE  (MonoBehaviour: lógica del modo)
// · Mazmorra de niveles infinitos. Cada nivel es UNA pelea del Dios contra un
//   jefe de stats escalados (GeneradorJefeMazmorra). Al ganar, suelta equipo.
// · 3 intentos diarios que SOLO se gastan al GANAR. Perder es reintento gratis.
// · Puedes pelear el nivel nuevo (superado+1) o farmear cualquier nivel ≤ superado.
// · El ESTADO persistente (nivel superado, intentos, fecha de reset) lo guarda el
//   GameManager (sobrevive a la Purga); este controlador solo aplica la lógica.
// · No toca el idle, el motor ni el resto de la serialización.
// ─────────────────────────────────────────────────────────────────────────────
public class ControladorMazmorra : MonoBehaviour
{
    public static ControladorMazmorra Instance { get; private set; }

    // ─── Constantes de balance (todas juntas) ────────────────────────────────
    public const int MAX_INTENTOS_MAZMORRA = 3;   // intentos diarios
    public const int PIEZAS_POR_VICTORIA = 1;     // recompensas por victoria

    // ─── Eventos para la UI ──────────────────────────────────────────────────
    public event Action<ResultadoMazmorra> OnResultado; // tras cada pelea
    public event Action OnEstadoCambiado;               // nivel/intentos cambian
    public event Action OnSinIntentos;                  // intento sin intentos

    // Nivel sobre el que actúan los menús de debug de balance (abajo).
    [Header("Debug de balance")]
    [SerializeField] private int nivelDebug = 1;

    private GameManager gameManager;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void Start()
    {
        // GameManager no es singleton; lo buscamos una vez (es el dueño del estado).
        gameManager = FindAnyObjectByType<GameManager>();

        // Reset diario al iniciar el juego (idempotente: solo actúa si cambió el día).
        if (ComprobarResetDiario())
        {
            GuardarPartida();
            OnEstadoCambiado?.Invoke();
        }
    }

    // ─── Consulta de estado ──────────────────────────────────────────────────
    public int NivelABatir()
    {
        // El nivel a batir es el primero NO superado.
        return (gameManager != null ? gameManager.MazmorraNivelSuperado : 0) + 1;
    }

    public int IntentosRestantes()
    {
        return gameManager != null ? gameManager.MazmorraIntentos : 0;
    }

    public bool PuedePelear()
    {
        return IntentosRestantes() > 0;
    }

    // Que la UI lo llame al abrir el panel: refresca el reset diario.
    public void RefrescarEstado()
    {
        if (ComprobarResetDiario())
        {
            GuardarPartida();
        }
        OnEstadoCambiado?.Invoke();
    }

    // ─── Pelea de un nivel ───────────────────────────────────────────────────
    // 1 <= nivel <= NivelABatir(). Se clampa por seguridad.
    public void IntentarNivel(int nivel)
    {
        // 1. Reset diario si toca (antes de mirar los intentos).
        if (ComprobarResetDiario())
        {
            GuardarPartida();
            OnEstadoCambiado?.Invoke();
        }

        // Robustez: sin equipo del Dios no se puede pelear (no petar).
        if (GestorEquipoDios.Instance == null)
        {
            Debug.LogWarning("Mazmorra: GestorEquipoDios.Instance es null; no se puede pelear.");
            return;
        }

        // 2. Sin intentos → avisar por evento y salir.
        if (!PuedePelear())
        {
            OnSinIntentos?.Invoke();
            return;
        }

        // Clamp del nivel a [1, NivelABatir()].
        int nivelABatir = NivelABatir();
        nivel = Mathf.Clamp(nivel, 1, nivelABatir);

        // 3. Stats del Dios (real) y del jefe (escalado por nivel).
        StatsCombate dios = StatsCombate.DesdeDios();
        StatsCombate jefe = GeneradorJefeMazmorra.Generar(nivel);

        // 4. Simular. Semilla aleatoria por pelea (no necesita determinismo aquí).
        int semilla = System.Environment.TickCount;
        ResultadoCombate r = MotorCombate.Simular(dios, jefe, semilla);

        bool victoria = r.ganador == LadoCombate.A; // Dios = lado A
        ItemEquipo recompensa = null;

        if (victoria)
        {
            // 5. Victoria: gasta 1 intento, sube el nivel si era el nuevo, recompensa.
            if (gameManager != null)
                gameManager.MazmorraIntentos = Mathf.Max(0, gameManager.MazmorraIntentos - 1);

            // Solo sube el nivel superado si peleabas el nivel NUEVO (no farmeando).
            if (nivel == nivelABatir && gameManager != null)
                gameManager.MazmorraNivelSuperado = gameManager.MazmorraNivelSuperado + 1;

            recompensa = GenerarRecompensa(nivel);

            GuardarPartida();
        }
        // 6. Derrota: no se descuenta intento; reintento gratis.

        ResultadoMazmorra rm = new ResultadoMazmorra
        {
            victoria = victoria,
            nivel = nivel,
            resultado = r,
            recompensa = recompensa
        };

        OnResultado?.Invoke(rm);
        OnEstadoCambiado?.Invoke();
    }

    // ─── Recompensa (equipo) ─────────────────────────────────────────────────
    // Tier con boost de superjefe (tiers altos algo más probables, justificado por
    // los intentos limitados). Slot aleatorio entre los 8. nivelItem = pisoEquiv.
    private ItemEquipo GenerarRecompensa(int nivel)
    {
        int pisoEquivalente = GeneradorJefeMazmorra.PisoEquivalente(nivel);
        ItemEquipo ultima = null;

        for (int i = 0; i < PIEZAS_POR_VICTORIA; i++)
        {
            // Boost de tiers altos vía el flag de superjefe de la tabla de drops.
            TierEquipo tier = TablaDropsEquipo.RodarTier(pisoEquivalente, esSuperjefe: true);

            // Slot aleatorio entre los 8 tipos de pieza.
            int numSlots = Enum.GetValues(typeof(SlotEquipo)).Length;
            SlotEquipo slot = (SlotEquipo)UnityEngine.Random.Range(0, numSlots);

            ItemEquipo item = GeneradorEquipo.GenerarItem(slot, tier, pisoEquivalente);
            GestorEquipoDios.Instance.AnadirAlInventario(item);
            ultima = item;
        }

        // Devolvemos la última pieza como representativa para mostrar en la UI.
        return ultima;
    }

    // ─── Reset diario por fecha UTC ──────────────────────────────────────────
    // Devuelve true si ha reseteado los intentos (cambió el día).
    private bool ComprobarResetDiario()
    {
        if (gameManager == null) return false;

        string hoy = System.DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (gameManager.MazmorraFechaReset != hoy)
        {
            gameManager.MazmorraIntentos = MAX_INTENTOS_MAZMORRA;
            gameManager.MazmorraFechaReset = hoy;
            return true;
        }
        return false;
    }

    private void GuardarPartida()
    {
        if (gameManager != null) gameManager.GuardarPartida();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // DEBUG DE BALANCE (solo herramientas de editor; no entran en el juego)
    // Sirven para calibrar GeneradorJefeMazmorra.DIFICULTAD viendo los números
    // sin pelear a ciegas. Úsalos en Play (el Dios real necesita su equipo).
    // ─────────────────────────────────────────────────────────────────────────

    // Compara, para 'nivelDebug', el Dios real vs la estimación vs el jefe.
    [ContextMenu("Debug · Comparar Dios vs Jefe (nivel)")]
    public void DebugCompararNivel()
    {
        Debug.Log(ResumenComparativa(nivelDebug));
    }

    // Tabla rápida de los primeros niveles para ver la curva de un vistazo.
    [ContextMenu("Debug · Tabla niveles 1..10")]
    public void DebugTablaNiveles()
    {
        for (int n = 1; n <= 10; n++)
            Debug.Log(ResumenComparativa(n));
    }

    private string ResumenComparativa(int nivel)
    {
        int piso = GeneradorJefeMazmorra.PisoEquivalente(nivel);
        StatsCombate jefe = GeneradorJefeMazmorra.Generar(nivel);
        StatsCombate estimado = GeneradorJefeMazmorra.EstimarEquipoDios(piso);

        // El Dios real puede no estar disponible fuera de Play; lo marcamos.
        bool hayDios = GestorEquipoDios.Instance != null;
        StatsCombate dios = hayDios ? StatsCombate.DesdeDios() : estimado;

        // Pronóstico aproximado: daño/golpe medio (con crítico esperado), DPS y
        // segundos para matar. Da la intuición de si la pelea está calibrada.
        double dpsDios = DpsAprox(dios, jefe);
        double dpsJefe = DpsAprox(jefe, dios);
        double matarJefe = dpsDios > 0 ? jefe.vida / dpsDios : 999;
        double matarDios = dpsJefe > 0 ? dios.vida / dpsJefe : 999;
        string pronostico = matarJefe < matarDios
            ? $"gana DIOS (~{matarJefe:0.#}s vs {matarDios:0.#}s)"
            : $"gana JEFE (~{matarDios:0.#}s vs {matarJefe:0.#}s)";

        return
            $"── Nivel {nivel} (piso {piso}) ──\n" +
            (hayDios ? $"  Dios REAL:  {Linea(dios)}\n" : "  Dios REAL:  (no disponible fuera de Play)\n") +
            $"  Estimado:   {Linea(estimado)}\n" +
            $"  JEFE:       {Linea(jefe)}\n" +
            $"  Pronóstico (sin azar de la simulación): {pronostico}";
    }

    private static string Linea(StatsCombate s)
    {
        return $"atk {s.ataque:0.#} | vida {s.vida:0.#} | def {s.defensa:0.#} | " +
               $"crit {s.probCritico * 100:0.#}% | dCrit +{s.danoCritico * 100:0.#}% | vel {s.velocidadAtaque:0.##}/s";
    }

    // DPS aproximado de atacante contra defensor: daño/golpe (fórmula del motor)
    // × factor de crítico esperado × velocidad. No mete el azar del combate real.
    private static double DpsAprox(StatsCombate atacante, StatsCombate defensor)
    {
        double danoBase = (atacante.ataque * atacante.ataque) / (atacante.ataque + defensor.defensa);
        double factorCrit = 1.0 + atacante.probCritico * atacante.danoCritico;
        return danoBase * factorCrit * atacante.velocidadAtaque;
    }
}
