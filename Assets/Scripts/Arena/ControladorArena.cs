using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// RESULTADO DE UN COMBATE DE ARENA  (lo que recibe la UI)
// ─────────────────────────────────────────────────────────────────────────────
public class ResultadoArena
{
    public bool victoria;
    public double ratingAnterior;
    public double nuevoRating;
    public int delta;                            // +/- puntos
    public ResultadoCombate resultado;           // del motor de combate
    public GestorRankingArena.EntradaArena rival;
}

// ─────────────────────────────────────────────────────────────────────────────
// CONTROLADOR DE ARENA PvP  (MonoBehaviour: lógica del modo)
// · 5 combates diarios (se gastan al pelear, gane o pierda). Reset por fecha UTC.
// · Sin combates diarios se puede pelear COBRANDO UN TICKET de Arena (moneda
//   permanente que dan las recompensas de atención; espejo de las llaves de
//   mazmorra). Se cobra al pelear, gane o pierda, como el combate diario.
// · Matchmaking entre vecinos del ranking de arena: 2 por encima + 2 por debajo;
//   si no hay suficientes de un lado, se rellena con el otro (el #1 solo pelea
//   hacia abajo).
// · Puntuación ELO de una cara (solo cambia tu rating). La PUNTUACIÓN vive en el
//   leaderboard de arena (UGS); los combates diarios se guardan en el save.
// · El combate es instantáneo (sin animación): se simula con el motor determinista.
// ─────────────────────────────────────────────────────────────────────────────
public class ControladorArena : MonoBehaviour
{
    public static ControladorArena Instance { get; private set; }

    // ─── Constantes de balance ───────────────────────────────────────────────
    public const int MAX_COMBATES_ARENA = 5;   // combates diarios
    // Pedimos 6 por lado para que, si estás en un extremo del ranking, el otro lado
    // pueda cubrir los 6 rivales por sí solo (rellenado en ObtenerOpciones).
    public const int RANGO_VECINOS = 6;        // hasta 6 por encima y 6 por debajo
    private const int OPCIONES_ARRIBA = 3;     // rivales propuestos por encima
    private const int OPCIONES_ABAJO = 3;      // rivales propuestos por debajo

    // ─── Eventos para la UI ──────────────────────────────────────────────────
    public event Action<ResultadoArena> OnResultado;
    public event Action OnEstadoCambiado;
    public event Action OnSinCombates;

    private GameManager gameManager;
    [SerializeField] private bool combatesInfinitos = false; // TEST

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void Start()
    {
        gameManager = FindAnyObjectByType<GameManager>();
    }

    // ─── Estado / combates diarios ───────────────────────────────────────────
    private EstadoArena ObtenerEstado()
    {
        if (gameManager == null) return null;
        EstadoArena e = gameManager.ArenaEstado;
        if (e == null) return null;

        // Sanea y aplica reset diario por fecha UTC.
        e.combates = Mathf.Clamp(e.combates, 0, MAX_COMBATES_ARENA);
        if (ComprobarResetDiario(e))
            GuardarPartida();
        return e;
    }

    public int CombatesRestantes()
    {
        EstadoArena e = ObtenerEstado();
        return e != null ? e.combates : 0;
    }

    // Si se puede pelear AHORA: con combates diarios o pagando un ticket.
    public bool PuedePelear()
    {
        return combatesInfinitos || CombatesRestantes() > 0 || TicketsDisponibles() > 0;
    }

    // Tickets de Arena acumulados (el saldo vive en GameManager/EstadoArena).
    public long TicketsDisponibles()
    {
        return gameManager != null ? gameManager.ObtenerTicketsArena() : 0;
    }

    // True si pelear AHORA cobraría un ticket (sin combates diarios pero con ticket).
    // La UI lo usa para poner el precio en el botón ("Pelear · 1 Ticket").
    public bool PeleariaConTicket()
    {
        return !combatesInfinitos && CombatesRestantes() <= 0 && TicketsDisponibles() > 0;
    }

    private bool ComprobarResetDiario(EstadoArena e)
    {
        if (e == null) return false;
        string hoy = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (e.fechaReset != hoy)
        {
            e.combates = MAX_COMBATES_ARENA;
            e.fechaReset = hoy;
            return true;
        }
        return false;
    }

    // ─── Asegurar mi entrada (para ser rankeable y centrar el matchmaking) ───
    public async Task AsegurarEntrada()
    {
        if (GestorRankingArena.Instance == null) return;

        var mia = await GestorRankingArena.Instance.ObtenerMiEntrada();
        if (mia == null)
        {
            // Crea la entrada aunque GestorEquipoDios aún no esté listo (race condition al arrancar).
            ArenaSnapshot snap = GestorEquipoDios.Instance != null
                ? ArenaSnapshot.DesdeDios()
                : new ArenaSnapshot();
            await GestorRankingArena.Instance.SubirEntrada(ArenaElo.RATING_BASE, snap);
        }
        OnEstadoCambiado?.Invoke();
    }

    // ─── Opciones de combate (2 arriba + 2 abajo, con bordes) ────────────────
    public async Task<List<GestorRankingArena.EntradaArena>> ObtenerOpciones()
    {
        var resultado = new List<GestorRankingArena.EntradaArena>();
        if (GestorRankingArena.Instance == null) return resultado;

        // Me aseguro de existir para que GetPlayerRange me centre.
        await AsegurarEntrada();

        // Ambas consultas son independientes: las lanzamos en paralelo para reducir latencia.
        var tareaEntrada = GestorRankingArena.Instance.ObtenerMiEntrada();
        var tareaVecinos = GestorRankingArena.Instance.ObtenerVecinos(RANGO_VECINOS);
        await Task.WhenAll(tareaEntrada, tareaVecinos);
        var miEntrada = tareaEntrada.Result;
        var vecinos = tareaVecinos.Result;

        int miPuesto = miEntrada.HasValue ? miEntrada.Value.puesto : int.MaxValue;

        var arriba = new List<GestorRankingArena.EntradaArena>();
        var abajo = new List<GestorRankingArena.EntradaArena>();
        foreach (var v in vecinos)
        {
            if (v.esYo) continue;
            if (v.snapshot == null) continue; // sin stats no se puede pelear
            if (v.puesto < miPuesto) arriba.Add(v); else abajo.Add(v);
        }

        Barajar(arriba);
        Barajar(abajo);

        // 2 de arriba, 2 de abajo, y se rellena hasta 4 con lo que sobre.
        int total = OPCIONES_ARRIBA + OPCIONES_ABAJO;
        TomarHasta(resultado, arriba, OPCIONES_ARRIBA);
        TomarHasta(resultado, abajo, OPCIONES_ABAJO);
        TomarHasta(resultado, abajo, total - resultado.Count);
        TomarHasta(resultado, arriba, total - resultado.Count);

        // La SELECCIÓN es aleatoria (barajado arriba), pero se MUESTRAN en orden de
        // ranking (puesto ascendente), como pidió el diseño.
        resultado.Sort((a, b) => a.puesto.CompareTo(b.puesto));

        return resultado;
    }

    // ─── Pelear contra un rival ──────────────────────────────────────────────
    public async Task<ResultadoArena> Pelear(GestorRankingArena.EntradaArena rival)
    {
        EstadoArena estado = ObtenerEstado();
        if (estado == null) { Debug.LogWarning("[Arena] Sin GameManager."); return null; }

        if (GestorEquipoDios.Instance == null)
        {
            Debug.LogWarning("[Arena] GestorEquipoDios.Instance es null.");
            return null;
        }
        if (rival.snapshot == null)
        {
            Debug.LogWarning("[Arena] El rival no tiene snapshot; no se puede pelear.");
            return null;
        }

        if (!PuedePelear())
        {
            OnSinCombates?.Invoke();
            return null;
        }

        // Gasta combate diario o, sin diarios, 1 ticket (al pelear, gane o pierda;
        // el botón de la UI ya mostró el precio).
        if (!combatesInfinitos)
        {
            if (estado.combates > 0)
                estado.combates--;
            else if (gameManager == null || !gameManager.GastarTicketsArena(1))
            {
                OnSinCombates?.Invoke();
                return null;
            }
        }

        // Simulación instantánea (yo = lado A).
        StatsCombate yo = StatsCombate.DesdeDios();
        StatsCombate rivalStats = rival.snapshot.AStatsCombate();
        int semilla = System.Environment.TickCount;
        ResultadoCombate r = MotorCombate.Simular(yo, rivalStats, semilla);
        bool victoria = r.ganador == LadoCombate.A;

        // ELO: mi rating actual (o base si aún no tengo entrada) vs el del rival.
        var miEntrada = await GestorRankingArena.Instance.ObtenerMiEntrada();
        double miRating = miEntrada.HasValue ? miEntrada.Value.rating : ArenaElo.RATING_BASE;
        double nuevoRating = ArenaElo.NuevoRating(miRating, rival.rating, victoria);
        int delta = (int)Math.Round(nuevoRating - miRating);

        // Subo el nuevo rating + snapshot fresco de mi equipo (mejor esfuerzo).
        await GestorRankingArena.Instance.SubirEntrada(nuevoRating, ArenaSnapshot.DesdeDios());

        GuardarPartida();

        var res = new ResultadoArena
        {
            victoria = victoria,
            ratingAnterior = miRating,
            nuevoRating = nuevoRating,
            delta = delta,
            resultado = r,
            rival = rival
        };

        OnResultado?.Invoke(res);
        OnEstadoCambiado?.Invoke();
        return res;
    }

    // ─── Utilidades ──────────────────────────────────────────────────────────
    private static void TomarHasta(List<GestorRankingArena.EntradaArena> destino,
                                   List<GestorRankingArena.EntradaArena> fuente, int n)
    {
        for (int i = 0; i < n && fuente.Count > 0; i++)
        {
            destino.Add(fuente[0]);
            fuente.RemoveAt(0);
        }
    }

    private static void Barajar(List<GestorRankingArena.EntradaArena> lista)
    {
        for (int i = lista.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            var tmp = lista[i];
            lista[i] = lista[j];
            lista[j] = tmp;
        }
    }

    private void GuardarPartida()
    {
        if (gameManager != null) gameManager.GuardarPartida();
    }
}
