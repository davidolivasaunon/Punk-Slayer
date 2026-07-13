using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// GESTOR DE INVESTIGACIÓN  (catálogo de árboles + lógica de compra/efectos)
// · El CATÁLOGO de nodos (definiciones) se configura en el Inspector.
// · El NIVEL comprado de cada nodo es estado persistente: lo guarda el GameManager
//   (Construir/AplicarSaveData) vía Exportar/ImportarEstado, igual que el equipo.
// · La MONEDA (Núcleos de Datos) la posee el GameManager; aquí solo se pide cobrar.
// · Sobrevive a la Purga (el GameManager no toca este estado al purgar).
// · La UI consulta los niveles/costes/prerrequisitos y se suscribe a OnCambiado.
// ─────────────────────────────────────────────────────────────────────────────
public class GestorInvestigacion : MonoBehaviour
{
    public static GestorInvestigacion Instance { get; private set; }

    // ANTI-WIPE: true cuando el estado en memoria (niveles + en-curso) es
    // AUTORITATIVO, es decir, o se cargó de un save (ImportarEstado) o se confirmó
    // "jugador nuevo" (ConfirmarEstadoCargado). Mientras sea false, el estado NO
    // refleja el guardado bueno (timing de arranque, singleton aún sin poblar) y
    // NO debe persistirse encima del save: lo machacaría con vacío. Lo consulta
    // GameManager.ConstruirSaveData antes de volcar la investigación.
    public bool EstadoCargado { get; private set; }

    // Estado pendiente de aplicar/confirmar si el singleton todavía no existía
    // cuando el GameManager cargó la partida. Estáticos para sobrevivir al hueco
    // temporal entre AplicarSaveData y el Awake de este gestor.
    private static List<InvestigacionSaveData> _pendienteDatos;
    private static bool _hayCargaPendiente;
    private static bool _hayConfirmacionPendiente;

    [Header("Catálogo de nodos (todos los árboles)")]
    [SerializeField] private List<NodoInvestigacion> nodos = new List<NodoInvestigacion>();

    [Header("Reglas de investigación")]
    [Tooltip("Si está activo, solo se puede tener UNA investigación en curso a la vez.")]
    [SerializeField] private bool unaInvestigacionALaVez = true;
    [Tooltip("TEST: multiplica la duración. 1 = real, 0 = instantáneo, 0.05 = muy rápido.")]
    [SerializeField] private float multiplicadorDuracionDebug = 1f;

    // Nivel comprado por nodo (id -> nivel). Estado de runtime; lo serializa el GameManager.
    private readonly Dictionary<string, int> nivelesPorId = new Dictionary<string, int>();

    // Investigaciones EN CURSO: id -> marca UTC (ticks) de finalización. La ausencia
    // de clave significa "no se está investigando". También se serializa.
    private readonly Dictionary<string, long> finInvestigacionPorId = new Dictionary<string, long>();

    private GameManager gameManager;

    // Avisa a la UI cuando cambia algo (compra, importación de save…).
    public event Action OnCambiado;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        // Consumimos cualquier carga/confirmación que llegara ANTES de que este
        // singleton existiera (el GameManager cargó la partida con Instance==null).
        if (_hayCargaPendiente)
        {
            ImportarEstado(_pendienteDatos);
            _pendienteDatos = null;
            _hayCargaPendiente = false;
            _hayConfirmacionPendiente = false;
        }
        else if (_hayConfirmacionPendiente)
        {
            EstadoCargado = true;
            _hayConfirmacionPendiente = false;
        }
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
    }

    // ─── API estática anti-wipe (no depende de que Instance exista ahora) ─────
    // Aplica un estado de investigación CARGADO de un save. Si el singleton aún no
    // existe (timing de arranque), lo ALMACENA y se aplicará en su Awake, en vez
    // de descartarlo en silencio. Marca el estado como autoritativo (EstadoCargado).
    public static void AplicarEstadoCargado(List<InvestigacionSaveData> datos)
    {
        if (Instance != null)
        {
            Instance.ImportarEstado(datos);
        }
        else
        {
            _pendienteDatos = datos;
            _hayCargaPendiente = true;
            _hayConfirmacionPendiente = false;
        }
    }

    // Confirma que el estado ACTUAL en memoria es autoritativo (caso "jugador
    // nuevo" o "cuenta sin partida previa": no había nada que cargar y el estado
    // actual —vacío o no— es el real). No borra nada; solo habilita persistirlo.
    // Si el singleton aún no existe, se confirma en su Awake.
    public static void ConfirmarEstadoCargado()
    {
        if (Instance != null) Instance.EstadoCargado = true;
        else if (!_hayCargaPendiente) _hayConfirmacionPendiente = true;
    }

    private void Start()
    {
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
    }

    private GameManager GM => gameManager != null ? gameManager : (gameManager = FindAnyObjectByType<GameManager>());

    // Finaliza las investigaciones cuyo tiempo ya se cumplió (sube el nivel). Una vez
    // por frame; solo recalcula/guarda si algo se completó (no toca nada en idle).
    private void Update()
    {
        if (finInvestigacionPorId.Count == 0) return;

        long ahora = DateTime.UtcNow.Ticks;
        List<string> completadas = null;
        foreach (KeyValuePair<string, long> par in finInvestigacionPorId)
        {
            if (par.Value <= ahora)
            {
                if (completadas == null) completadas = new List<string>();
                completadas.Add(par.Key);
            }
        }

        if (completadas == null) return;

        for (int i = 0; i < completadas.Count; i++)
        {
            string id = completadas[i];
            nivelesPorId[id] = ObtenerNivel(id) + 1;
            finInvestigacionPorId.Remove(id);
        }

        if (GM != null) { GM.RecalcularTodo(); GM.GuardarPartida(); }
        OnCambiado?.Invoke();
    }

    // ─── Catálogo ──────────────────────────────────────────────────────────────
    public List<NodoInvestigacion> Nodos => nodos;

    public NodoInvestigacion ObtenerNodo(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || nodos == null) return null;
        for (int i = 0; i < nodos.Count; i++)
            if (nodos[i] != null && nodos[i].id == id) return nodos[i];
        return null;
    }

    public List<NodoInvestigacion> ObtenerNodosDeCategoria(CategoriaInvestigacion categoria)
    {
        List<NodoInvestigacion> lista = new List<NodoInvestigacion>();
        if (nodos == null) return lista;
        for (int i = 0; i < nodos.Count; i++)
            if (nodos[i] != null && nodos[i].categoria == categoria) lista.Add(nodos[i]);
        return lista;
    }

    // ─── Estado por nodo ─────────────────────────────────────────────────────────
    public int ObtenerNivel(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return 0;
        return nivelesPorId.TryGetValue(id, out int n) ? Mathf.Max(0, n) : 0;
    }

    // ¿Están cumplidos los prerrequisitos del nodo? (raíz = siempre sí)
    public bool PrerrequisitosCumplidos(string id)
    {
        NodoInvestigacion nodo = ObtenerNodo(id);
        if (nodo == null) return false;
        if (nodo.prerequisitos == null || nodo.prerequisitos.Count == 0) return true;

        int nivelRequerido = Mathf.Max(1, nodo.nivelRequeridoPrereq);
        for (int i = 0; i < nodo.prerequisitos.Count; i++)
        {
            string pre = nodo.prerequisitos[i];
            if (string.IsNullOrWhiteSpace(pre)) continue;

            // Modo "anillo entero maxeado": cada prereq debe estar a SU propio máximo
            // (las ramas tienen topes distintos: núcleos a 5, enem/try a 1).
            int objetivo = nivelRequerido;
            if (nodo.requierePrereqsAlMaximo)
            {
                NodoInvestigacion previo = ObtenerNodo(pre);
                objetivo = previo != null ? Mathf.Max(1, previo.nivelMaximo) : nivelRequerido;
            }

            if (ObtenerNivel(pre) < objetivo) return false;
        }
        return true;
    }

    // Un nodo está "desbloqueado" si ya tiene nivel o si cumple prerrequisitos.
    public bool EstaDesbloqueado(string id)
    {
        return ObtenerNivel(id) > 0 || PrerrequisitosCumplidos(id);
    }

    public bool EstaAlMaximo(string id)
    {
        NodoInvestigacion nodo = ObtenerNodo(id);
        if (nodo == null) return true;
        if (nodo.sinTope) return false;
        return ObtenerNivel(id) >= nodo.nivelMaximo;
    }

    // Coste del SIGUIENTE nivel del nodo (long.MaxValue si está al máximo o no existe).
    public long CalcularCosteSiguiente(string id)
    {
        NodoInvestigacion nodo = ObtenerNodo(id);
        if (nodo == null) return long.MaxValue;

        int nivelActual = ObtenerNivel(id);
        if (!nodo.sinTope && nivelActual >= nodo.nivelMaximo) return long.MaxValue;

        long costeBaseSeguro = Math.Max(1, nodo.costeBase);
        double coste;

        if (nodo.modoCoste == ModoCosteInvestigacion.Polinomico)
        {
            double exp = Math.Max(0.1, nodo.exponenteCoste);
            coste = costeBaseSeguro * Math.Pow(nivelActual + 1, exp);
        }
        else
        {
            double factor = Math.Max(1.01, nodo.factorCoste);
            coste = costeBaseSeguro * Math.Pow(factor, nivelActual);
        }

        // Descuento del árbol (Compilador Eficiente): cap -50%, excluyendo el propio nodo.
        double redCoste = Math.Min(ObtenerReduccion(TipoEfectoInvestigacion.ReduccionCosteInvestigacion, idExcluir: id), 0.5);
        coste *= (1.0 - redCoste);

        if (double.IsNaN(coste) || coste <= 0) return costeBaseSeguro;
        if (double.IsInfinity(coste) || coste >= long.MaxValue) return long.MaxValue;
        return Math.Max(1, (long)Math.Ceiling(coste));
    }

    // ─── Investigación temporizada ──────────────────────────────────────────────
    // Duración (segundos) del SIGUIENTE nivel del nodo: base * factor^nivelActual,
    // por el multiplicador de debug. 0 = instantáneo.
    public double DuracionSiguienteSegundos(string id)
    {
        NodoInvestigacion nodo = ObtenerNodo(id);
        if (nodo == null) return 0.0;

        double dur = Math.Max(0.0, nodo.duracionBaseSegundos)
                     * Math.Pow(Math.Max(1.0, nodo.factorDuracion), ObtenerNivel(id));

        // Descuento de tiempo del árbol (Overclock de Cómputo): cap -50%, excluyendo el propio nodo.
        double redTiempo = Math.Min(ObtenerReduccion(TipoEfectoInvestigacion.ReduccionTiempoInvestigacion, idExcluir: id), 0.5);
        dur *= (1.0 - redTiempo);

        dur *= Mathf.Max(0f, multiplicadorDuracionDebug);

        if (double.IsNaN(dur) || dur < 0) return 0.0;
        return dur;
    }

    public bool EstaInvestigando(string id)
    {
        return finInvestigacionPorId.TryGetValue(id, out long fin) && fin > DateTime.UtcNow.Ticks;
    }

    public double SegundosRestantes(string id)
    {
        if (finInvestigacionPorId.TryGetValue(id, out long fin))
        {
            double s = new TimeSpan(fin - DateTime.UtcNow.Ticks).TotalSeconds;
            return s > 0 ? s : 0;
        }
        return 0;
    }

    public bool HayInvestigacionEnCurso()
    {
        long ahora = DateTime.UtcNow.Ticks;
        foreach (KeyValuePair<string, long> par in finInvestigacionPorId)
            if (par.Value > ahora) return true;
        return false;
    }

    public string IdInvestigacionEnCurso()
    {
        long ahora = DateTime.UtcNow.Ticks;
        foreach (KeyValuePair<string, long> par in finInvestigacionPorId)
            if (par.Value > ahora) return par.Key;
        return null;
    }

    // ¿Se puede INICIAR la investigación del nodo ahora mismo?
    public bool PuedeIniciar(string id)
    {
        NodoInvestigacion nodo = ObtenerNodo(id);
        if (nodo == null) return false;
        if (!PrerrequisitosCumplidos(id)) return false;
        if (EstaAlMaximo(id)) return false;
        if (EstaInvestigando(id)) return false;
        if (unaInvestigacionALaVez && HayInvestigacionEnCurso()) return false;

        long coste = CalcularCosteSiguiente(id);
        if (coste <= 0 || coste == long.MaxValue) return false;

        return GM != null && GM.ObtenerNucleos() >= coste;
    }

    // Inicia la investigación: cobra Núcleos y arranca el temporizador (o sube el
    // nivel al instante si la duración es 0). El nivel sube cuando el tiempo termina.
    public bool IniciarInvestigacion(string id)
    {
        if (!PuedeIniciar(id)) return false;

        long coste = CalcularCosteSiguiente(id);
        if (GM == null || !GM.GastarNucleos(coste)) return false;

        double dur = DuracionSiguienteSegundos(id);
        if (dur <= 0)
        {
            finInvestigacionPorId.Remove(id);
            nivelesPorId[id] = ObtenerNivel(id) + 1;
            GM.RecalcularTodo();
        }
        else
        {
            finInvestigacionPorId[id] = DateTime.UtcNow.AddSeconds(dur).Ticks;
        }

        GM.GuardarPartida();
        OnCambiado?.Invoke();
        return true;
    }

    // Cancela una investigación en curso y REEMBOLSA los Núcleos gastados.
    public bool CancelarInvestigacion(string id)
    {
        if (!EstaInvestigando(id)) return false;

        long reembolso = CalcularCosteSiguiente(id);   // el coste del nivel en curso
        finInvestigacionPorId.Remove(id);
        if (GM != null)
        {
            GM.AnadirNucleos(reembolso);
            GM.GuardarPartida();
        }
        OnCambiado?.Invoke();
        return true;
    }

    // ─── Agregación de efectos ───────────────────────────────────────────────────
    // Factor multiplicador (>=0) de un efecto: combina aditivos (1 + Σ nivel*valor)
    // y multiplicativos (Π valor^nivel), igual que los Amuletos de Prestigio.
    public double ObtenerFactor(TipoEfectoInvestigacion tipo)
    {
        double aditivo = 0.0;
        double multiplicativo = 1.0;

        if (nodos == null) return 1.0;
        for (int i = 0; i < nodos.Count; i++)
        {
            NodoInvestigacion nodo = nodos[i];
            if (nodo == null || nodo.tipoEfecto != tipo) continue;

            int nivel = ObtenerNivel(nodo.id);
            if (nivel <= 0) continue;

            if (nodo.modoEfecto == ModoEfectoInvestigacion.Multiplicativo)
                multiplicativo *= Math.Pow(nodo.valorPorNivel, nivel);
            else
                aditivo += nivel * nodo.valorPorNivel;
        }

        return Math.Max(0.0, (1.0 + aditivo) * multiplicativo);
    }

    // Reducción aditiva acumulada (Σ nivel*valor) de un efecto reductor. El llamante
    // la acota (p.ej. máx 0.9). Pasa filtrarHabilidad=true para los efectos de CD.
    public double ObtenerReduccion(TipoEfectoInvestigacion tipo, TipoHabilidadActiva habilidad = TipoHabilidadActiva.LluviaDeGolpes, bool filtrarHabilidad = false, string idExcluir = null)
    {
        double reduccion = 0.0;
        if (nodos == null) return 0.0;

        for (int i = 0; i < nodos.Count; i++)
        {
            NodoInvestigacion nodo = nodos[i];
            if (nodo == null || nodo.tipoEfecto != tipo) continue;
            if (filtrarHabilidad && nodo.habilidadObjetivo != habilidad) continue;
            if (idExcluir != null && nodo.id == idExcluir) continue;

            int nivel = ObtenerNivel(nodo.id);
            if (nivel <= 0) continue;

            reduccion += nivel * nodo.valorPorNivel;
        }

        return reduccion;
    }

    // ─── Persistencia (la coordina el GameManager) ──────────────────────────────
    public List<InvestigacionSaveData> ExportarEstado()
    {
        // Reúne todos los ids con nivel comprado o investigación en curso.
        HashSet<string> ids = new HashSet<string>();
        foreach (string k in nivelesPorId.Keys) ids.Add(k);
        foreach (string k in finInvestigacionPorId.Keys) ids.Add(k);

        List<InvestigacionSaveData> lista = new List<InvestigacionSaveData>();
        foreach (string id in ids)
        {
            if (string.IsNullOrWhiteSpace(id)) continue;
            int nivel = ObtenerNivel(id);
            long fin = finInvestigacionPorId.TryGetValue(id, out long f) ? f : 0;
            if (nivel <= 0 && fin <= 0) continue;
            lista.Add(new InvestigacionSaveData { idNodo = id, nivel = nivel, finInvestigacionUtcTicks = fin });
        }
        return lista;
    }

    public void ImportarEstado(List<InvestigacionSaveData> datos)
    {
        nivelesPorId.Clear();
        finInvestigacionPorId.Clear();

        // El estado en memoria pasa a ser AUTORITATIVO: ya se puede persistir.
        EstadoCargado = true;

        long ahora = DateTime.UtcNow.Ticks;
        if (datos != null)
        {
            for (int i = 0; i < datos.Count; i++)
            {
                InvestigacionSaveData d = datos[i];
                if (d == null || string.IsNullOrWhiteSpace(d.idNodo)) continue;

                int nivel = Mathf.Max(0, d.nivel);
                long fin = d.finInvestigacionUtcTicks;

                // Si la investigación ya terminó mientras estábamos fuera, la completamos.
                if (fin > 0 && fin <= ahora) { nivel += 1; fin = 0; }

                if (nivel > 0) nivelesPorId[d.idNodo] = nivel;
                if (fin > 0) finInvestigacionPorId[d.idNodo] = fin;
            }
        }
        OnCambiado?.Invoke();
    }

    // Resetea TODO el progreso de investigación (todos los nodos a nivel 0).
    [ContextMenu("Debug · Resetear investigación")]
    public void DebugResetear()
    {
        nivelesPorId.Clear();
        finInvestigacionPorId.Clear();
        // Wipe explícito pedido por el usuario: el vacío es intencionado y persistible.
        EstadoCargado = true;
        if (GM != null) GM.GuardarPartida();
        OnCambiado?.Invoke();
        Debug.Log("Investigación reseteada (todos los nodos a nivel 0).");
    }
}
