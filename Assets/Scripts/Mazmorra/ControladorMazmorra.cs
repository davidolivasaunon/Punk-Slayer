using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// RESULTADO DE UNA ACCIÓN DE MAZMORRA  (lo que recibe la UI)
// ─────────────────────────────────────────────────────────────────────────────
public enum TipoResultadoMazmorra { Victoria, Derrota, Barrido }

public class ResultadoMazmorra
{
    public string id;                   // id de la mazmorra que generó el resultado
    public TipoResultadoMazmorra tipo;
    public int nivel;                   // nivel jugado
    public ResultadoCombate resultado;  // del motor; null en Barrido
    public List<ItemEquipo> recompensas; // piezas obtenidas (mazmorra de equipo); null si no aplica
    public long nucleosGanados;          // moneda obtenida (mazmorra de Núcleos); 0 si no aplica
}

// Qué suelta una mazmorra al completar/barrer un nivel.
public enum TipoRecompensaMazmorra { Equipo, Nucleos }

// Nombres para la UI (evita que cada pantalla tenga que mapear el enum por su cuenta).
public static class TipoRecompensaMazmorraExtensiones
{
    public static string NombreDisplay(this TipoRecompensaMazmorra tipo)
    {
        switch (tipo)
        {
            case TipoRecompensaMazmorra.Nucleos: return "Núcleos de datos";
            default: return "Equipamiento";
        }
    }
}

// Configuración de recompensa POR mazmorra (por id). Si una mazmorra no aparece en
// la lista del controlador, por defecto suelta Equipo (mazmorra clásica).
[Serializable]
public class ConfigRecompensaMazmorra
{
    public string id = ControladorMazmorra.ID_NUCLEOS;
    public TipoRecompensaMazmorra tipo = TipoRecompensaMazmorra.Nucleos;
    [Tooltip("Núcleos que suelta el nivel 1.")]
    public long nucleosBase = 50;
    [Tooltip("Crecimiento de Núcleos por nivel (1.14 = +14%/nivel).")]
    public double nucleosFactor = 1.14;
}

// ─────────────────────────────────────────────────────────────────────────────
// CONTROLADOR DE MAZMORRAS PvE  (MonoBehaviour: lógica del modo)
// · Cada mazmorra (por id) lleva SU progreso y SUS intentos (EstadoMazmorra).
// · Cada nivel es UNA pelea del Dios contra un jefe escalado. Dos acciones:
//     - PELEAR  (nivel nuevo = nivelSuperado+1): se simula el combate; al ganar
//       sube el nivel, gasta intento y suelta equipo.
//     - BARRIDO (nivel ya superado): instantáneo, sin simular; suelta equipo y
//       gasta intento. No cambia el nivel superado.
// · 3 intentos diarios POR mazmorra; solo se gastan al ganar un Pelear o al
//   hacer un Barrido. Perder no gasta. Reset por fecha UTC.
// · LLAVES: cada mazmorra tiene SU llave (contador en el GameManager, por id).
//   Sin intentos diarios, jugar cobra 1 llave EN EL MOMENTO de pelear/barrer
//   (nunca se pre-convierte en intento → nada que el reset pueda pisar).
// · El ESTADO persistente lo guarda el GameManager (sobrevive a la Purga); este
//   controlador solo aplica la lógica. No toca el idle, el motor ni la demás
//   serialización.
// ─────────────────────────────────────────────────────────────────────────────
public class ControladorMazmorra : MonoBehaviour
{
    public static ControladorMazmorra Instance { get; private set; }

    // Id de la mazmorra de equipo (recompensa: piezas).
    public const string ID_EQUIPO = "equipo";
    // Id de la mazmorra de Núcleos (recompensa: moneda de Investigación).
    public const string ID_NUCLEOS = "nucleos";

    [Header("Recompensa por mazmorra")]
    [Tooltip("Define qué suelta cada mazmorra. Las que no estén aquí sueltan Equipo por defecto.")]
    [SerializeField] private List<ConfigRecompensaMazmorra> configsRecompensa = new List<ConfigRecompensaMazmorra>();

    // ─── Constantes de balance (todas juntas) ────────────────────────────────
    public const int MAX_INTENTOS_MAZMORRA = 3;   // intentos diarios por mazmorra
    public const int PIEZAS_MIN = 2;              // recompensas mínimas por completar nivel
    public const int PIEZAS_MAX = 4;              // recompensas máximas (se rola 2..4)

    // ─── Eventos para la UI ──────────────────────────────────────────────────
    public event Action<ResultadoMazmorra> OnResultado; // tras Pelear/Barrido
    public event Action OnEstadoCambiado;               // nivel/intentos cambian
    public event Action OnSinIntentos;                  // se intentó jugar sin intentos

    // Nivel sobre el que actúan los menús de debug de balance (abajo).
    [Header("Debug de balance")]
    [SerializeField] private int nivelDebug = 1;
    [Tooltip("TEST: si está marcado, jugar NO gasta intentos (intentos infinitos).")]
    [SerializeField] private bool intentosInfinitos = false;
    [Tooltip("Mazmorra objetivo del menú de debug de llaves (ej. \"equipo\" o \"nucleos\").")]
    [SerializeField] private string idMazmorraDebug = ID_NUCLEOS;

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
    }

    // ─── Estado por mazmorra ─────────────────────────────────────────────────
    // Busca el estado por id; si no existe, lo crea con defaults. Aplica el reset
    // diario y, si cambió algo, guarda. Devuelve null solo si no hay GameManager.
    public EstadoMazmorra ObtenerEstado(string id)
    {
        if (gameManager == null) return null;

        EstadoMazmorra estado = gameManager.Mazmorras.Find(m => m != null && m.id == id);
        if (estado == null)
        {
            estado = new EstadoMazmorra
            {
                id = id,
                nivelSuperado = 0,
                intentos = IntentosMaximos(),
                fechaReset = ""
            };
            gameManager.Mazmorras.Add(estado);
        }

        // Sanea valores por si vinieran corruptos de un save manipulado.
        estado.nivelSuperado = Mathf.Max(0, estado.nivelSuperado);
        estado.intentos = Mathf.Clamp(estado.intentos, 0, IntentosMaximos());

        if (ComprobarResetDiario(estado))
            GuardarPartida();

        return estado;
    }

    public int NivelABatir(string id)
    {
        EstadoMazmorra e = ObtenerEstado(id);
        return (e != null ? e.nivelSuperado : 0) + 1;
    }

    public int IntentosRestantes(string id)
    {
        EstadoMazmorra e = ObtenerEstado(id);
        return e != null ? e.intentos : 0;
    }

    // Intentos diarios MÁXIMOS efectivos: base + extra del árbol de Investigación,
    // con tope duro en 5 (rama "Acceso Prioritario"). Es lo que rellena el reset diario.
    public int IntentosMaximos()
    {
        int extra = 0;
        if (GestorInvestigacion.Instance != null)
            extra = (int)System.Math.Round(GestorInvestigacion.Instance.ObtenerReduccion(TipoEfectoInvestigacion.IntentosMazmorraExtra));
        return Mathf.Clamp(MAX_INTENTOS_MAZMORRA + extra, MAX_INTENTOS_MAZMORRA, 5);
    }

    // Si se puede jugar AHORA: con intentos diarios o pagando una llave de ESTA
    // mazmorra (respeta el flag de test intentosInfinitos).
    public bool PuedeJugar(string id)
    {
        return intentosInfinitos || IntentosRestantes(id) > 0 || LlavesDisponibles(id) > 0;
    }

    // Llaves acumuladas de ESTA mazmorra (cada mazmorra tiene su propia llave).
    public long LlavesDisponibles(string id)
    {
        return gameManager != null ? gameManager.ObtenerLlaves(id) : 0;
    }

    // True si jugar AHORA cobraría una llave (sin intentos diarios pero con llave).
    // La UI lo usa para poner el precio en el botón ("Pelear · 1 Llave").
    public bool JugariaConLlave(string id)
    {
        return !intentosInfinitos && IntentosRestantes(id) <= 0 && LlavesDisponibles(id) > 0;
    }

    // Ids de mazmorras conocidas (las dos fijas + cualquier config extra). Lo usan
    // las recompensas para repartir llaves "de una mazmorra al azar".
    public List<string> IdsMazmorras()
    {
        var ids = new List<string> { ID_EQUIPO, ID_NUCLEOS };
        if (configsRecompensa != null)
            foreach (var cfg in configsRecompensa)
                if (cfg != null && !string.IsNullOrEmpty(cfg.id) && !ids.Contains(cfg.id))
                    ids.Add(cfg.id);
        return ids;
    }

    // DEBUG: regala una llave de 'idMazmorraDebug' para probar sin farmear.
    [ContextMenu("Debug · +1 Llave (idMazmorraDebug)")]
    private void DebugAnadirLlave()
    {
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        if (gameManager != null) { gameManager.AnadirLlaves(idMazmorraDebug, 1); gameManager.GuardarPartida(); }
    }

    // Piso equivalente del que sale el botín de un nivel (para la UI de tabla).
    public int NivelEquipoBotin(string id, int nivel)
    {
        return GeneradorJefeMazmorra.PisoEquivalente(nivel);
    }

    // Probabilidades por tier del botín de un nivel (para pintar la tabla).
    public System.Collections.Generic.Dictionary<TierEquipo, float> ProbabilidadesBotin(string id, int nivel)
    {
        int piso = GeneradorJefeMazmorra.PisoEquivalente(nivel);
        return TablaDropsEquipo.ProbabilidadesPorTier(piso, esSuperjefe: true);
    }

    // ─── Jugar un nivel (Pelear si es nuevo, Barrido si ya superado) ─────────
    public void Jugar(string id, int nivel)
    {
        EstadoMazmorra estado = ObtenerEstado(id);
        if (estado == null)
        {
            Debug.LogWarning("Mazmorra: no hay GameManager; no se puede jugar.");
            return;
        }

        // Robustez: sin equipo del Dios no se puede jugar (no petar).
        if (GestorEquipoDios.Instance == null)
        {
            Debug.LogWarning("Mazmorra: GestorEquipoDios.Instance es null; no se puede jugar.");
            return;
        }

        int nivelABatir = estado.nivelSuperado + 1;
        nivel = Mathf.Clamp(nivel, 1, nivelABatir);

        // Sin intentos diarios → se juega COBRANDO UNA LLAVE de esta mazmorra (el
        // botón de la UI ya mostró el precio). Sin intentos NI llaves → avisar y
        // salir. Con intentosInfinitos (test) saltamos este corte.
        bool usaLlave = false;
        if (!intentosInfinitos && estado.intentos <= 0)
        {
            if (LlavesDisponibles(id) > 0) usaLlave = true;
            else { OnSinIntentos?.Invoke(); return; }
        }

        bool esNuevo = (nivel == nivelABatir);
        ResultadoMazmorra rm;

        if (esNuevo)
        {
            // ── PELEAR: se simula el combate ──
            StatsCombate dios = StatsCombate.DesdeDios();
            StatsCombate jefe = GeneradorJefeMazmorra.Generar(nivel);
            int semilla = System.Environment.TickCount; // aleatorio por pelea
            ResultadoCombate r = MotorCombate.Simular(dios, jefe, semilla);

            bool victoria = r.ganador == LadoCombate.A; // Dios = lado A

            if (victoria)
            {
                if (!intentosInfinitos) CobrarIntento(estado, usaLlave);
                estado.nivelSuperado = nivel;             // sube el progreso

                rm = new ResultadoMazmorra
                {
                    tipo = TipoResultadoMazmorra.Victoria,
                    nivel = nivel,
                    resultado = r
                };
                AsignarRecompensa(id, nivel, rm);
                GuardarPartida();
            }
            else
            {
                // Derrota: no se descuenta intento; reintento gratis.
                rm = new ResultadoMazmorra
                {
                    tipo = TipoResultadoMazmorra.Derrota,
                    nivel = nivel,
                    resultado = r,
                    recompensas = null
                };
            }
        }
        else
        {
            // ── BARRIDO: instantáneo, sin simular ──
            if (!intentosInfinitos) CobrarIntento(estado, usaLlave);

            rm = new ResultadoMazmorra
            {
                tipo = TipoResultadoMazmorra.Barrido,
                nivel = nivel,
                resultado = null
            };
            AsignarRecompensa(id, nivel, rm);
            GuardarPartida();
        }

        rm.id = id; // marca de qué mazmorra es este resultado
        OnResultado?.Invoke(rm);
        OnEstadoCambiado?.Invoke();
    }

    // Cobra el coste de jugar: 1 intento diario o, si se jugó "con llave", 1 llave
    // de esta mazmorra. Solo se llama en Victoria y Barrido (perder no cobra, ni
    // siquiera la llave: reintento gratis como con los intentos normales).
    private void CobrarIntento(EstadoMazmorra estado, bool usaLlave)
    {
        if (usaLlave)
        {
            if (gameManager != null) gameManager.GastarLlaves(estado.id, 1);
        }
        else
        {
            estado.intentos = Mathf.Max(0, estado.intentos - 1);
        }
    }

    // ─── Recompensa según el tipo de la mazmorra ─────────────────────────────
    // Rellena rm con la recompensa: equipo (piezas, al inventario) o Núcleos (moneda).
    private void AsignarRecompensa(string id, int nivel, ResultadoMazmorra rm)
    {
        if (TipoRecompensaDe(id) == TipoRecompensaMazmorra.Nucleos)
        {
            rm.nucleosGanados = GenerarRecompensaNucleos(id, nivel);
            rm.recompensas = null;
        }
        else
        {
            rm.recompensas = GenerarRecompensa(nivel);
        }
    }

    // Calcula (SIN entregar) los Núcleos que soltaría un nivel: base * factor^(nivel-1).
    // Público para que la UI pueda previsualizar la recompensa del nivel seleccionado.
    public long PreviewNucleos(string id, int nivel)
    {
        ConfigRecompensaMazmorra cfg = ConfigDe(id);
        long baseN = cfg != null ? Math.Max(1, cfg.nucleosBase) : 50;
        double factor = cfg != null ? Math.Max(1.0, cfg.nucleosFactor) : 1.14;

        double cantidad = baseN * Math.Pow(factor, Mathf.Max(0, nivel - 1));
        return (double.IsInfinity(cantidad) || cantidad >= long.MaxValue)
            ? long.MaxValue
            : Math.Max(1, (long)Math.Floor(cantidad));
    }

    // Calcula y ENTREGA los Núcleos del nivel. Suma al GameManager.
    private long GenerarRecompensaNucleos(string id, int nivel)
    {
        long ganados = PreviewNucleos(id, nivel);
        if (gameManager != null) gameManager.AnadirNucleos(ganados);
        return ganados;
    }

    // Tipo de recompensa de una mazmorra (Equipo por defecto si no está configurada).
    public TipoRecompensaMazmorra TipoRecompensaDe(string id)
    {
        ConfigRecompensaMazmorra cfg = ConfigDe(id);
        return cfg != null ? cfg.tipo : TipoRecompensaMazmorra.Equipo;
    }

    private ConfigRecompensaMazmorra ConfigDe(string id)
    {
        if (configsRecompensa != null)
            for (int i = 0; i < configsRecompensa.Count; i++)
                if (configsRecompensa[i] != null && configsRecompensa[i].id == id)
                    return configsRecompensa[i];
        return null;
    }

    // ─── Recompensa (equipo) ─────────────────────────────────────────────────
    // Suelta entre PIEZAS_MIN y PIEZAS_MAX piezas (2..4). Cada una: tier con boost
    // de superjefe, slot aleatorio, nivelItem = piso equivalente. Las añade al
    // inventario del Dios y devuelve la lista para que la UI las muestre.
    private List<ItemEquipo> GenerarRecompensa(int nivel)
    {
        int pisoEquivalente = GeneradorJefeMazmorra.PisoEquivalente(nivel);

        // Random.Range(int, int) excluye el máximo → +1 para incluir PIEZAS_MAX.
        int cantidad = UnityEngine.Random.Range(PIEZAS_MIN, PIEZAS_MAX + 1);
        List<ItemEquipo> piezas = new List<ItemEquipo>(cantidad);

        int numSlots = Enum.GetValues(typeof(SlotEquipo)).Length;
        for (int i = 0; i < cantidad; i++)
        {
            TierEquipo tier = TablaDropsEquipo.RodarTier(pisoEquivalente, esSuperjefe: true);
            SlotEquipo slot = (SlotEquipo)UnityEngine.Random.Range(0, numSlots);

            ItemEquipo item = GeneradorEquipo.GenerarItem(slot, tier, pisoEquivalente);
            GestorEquipoDios.Instance.AnadirAlInventario(item);
            piezas.Add(item);
        }

        return piezas;
    }

    // ─── Reset diario por fecha UTC (por mazmorra) ───────────────────────────
    private bool ComprobarResetDiario(EstadoMazmorra estado)
    {
        if (estado == null) return false;

        string hoy = System.DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (estado.fechaReset != hoy)
        {
            estado.intentos = IntentosMaximos();
            estado.fechaReset = hoy;
            return true;
        }
        return false;
    }

    private void GuardarPartida()
    {
        if (gameManager != null) gameManager.GuardarPartida();
    }

    // Resetea TODO el progreso de mazmorras (nivel superado e intentos de todas).
    // Borra la lista de estados; al volver a entrar se recrean en nivel 0 / 3 intentos.
    [ContextMenu("Debug · Resetear mazmorras")]
    public void DebugResetearMazmorras()
    {
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        if (gameManager == null)
        {
            Debug.LogWarning("Mazmorra: no hay GameManager; no se puede resetear.");
            return;
        }

        gameManager.Mazmorras.Clear();
        GuardarPartida();
        OnEstadoCambiado?.Invoke();
        Debug.Log("Mazmorras reseteadas (nivel 0 / 3 intentos en todas).");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // DEBUG DE BALANCE (solo herramientas de editor; no entran en el juego)
    // Sirven para calibrar GeneradorJefeMazmorra.DIFICULTAD viendo los números
    // sin pelear a ciegas. Úsalos en Play (el Dios real necesita su equipo).
    // ─────────────────────────────────────────────────────────────────────────

    [ContextMenu("Debug · Comparar Dios vs Jefe (nivel)")]
    public void DebugCompararNivel()
    {
        Debug.Log(ResumenComparativa(nivelDebug));
    }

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

        bool hayDios = GestorEquipoDios.Instance != null;
        StatsCombate dios = hayDios ? StatsCombate.DesdeDios() : estimado;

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

    private static double DpsAprox(StatsCombate atacante, StatsCombate defensor)
    {
        double danoBase = (atacante.ataque * atacante.ataque) / (atacante.ataque + defensor.defensa);
        double factorCrit = 1.0 + atacante.probCritico * atacante.danoCritico;
        return danoBase * factorCrit * atacante.velocidadAtaque;
    }
}
