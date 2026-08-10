using UnityEngine;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;
using System.Threading.Tasks;

public class GameManager : MonoBehaviour
{
    [Header("UI Global")]
    public TextMeshProUGUI textoOroComponente; 
    public TextMeshProUGUI textoNivelProgreso;   // ya existe - será el del PISO (izquierda)
    public TextMeshProUGUI textoEstadoPiso;      // ← AÑADE ESTA - será el ESTADO (derecha)
    public TextMeshProUGUI textoVidaEnemigo;   // NUEVO: Para la barra de vida del punk actual
    public TextMeshProUGUI textoTemporizador;  // NUEVO: Solo se activa en los Jefes (30s)
    public GameObject panelTemporizador;
    public Slider sliderVidaEnemigo;
    public UnityEngine.UI.Image imagenEnemigo; // El componente que acabamos de crear en el Paso 1
    private List<Sprite> spritesPunksNormales = new List<Sprite>();
    
    [Header("Configuración del Prefab")]
    public GameObject heroePrefab;       
    public Transform contenedorHeroes;  
    
    // Variables de economía y daño
    private double oroActual = 0;
    private double dañoPorClick = 1; // Daño final del clic
    private double dañoClickSliceDps = 0; // Trozo del clic que proviene del % de DPS pasivo (escala con buffs temporales de DPS)
    private double dañoPorSegundoTotal = 0; // DPS automático total: héroes pasivos + autoclick

    // DPS real de héroes pasivos. No incluye autoclick.
    // Lo usamos para offline y para BonusClickPorcentajeDpsGlobal.
    private double dpsPasivoHeroes = 0;

    [Header("Mejoras Pasivas")]
    [SerializeField] private double probabilidadCriticoClickBase = 0.0; // 0.05 = 5%
    [SerializeField] private double multiplicadorCriticoClickBase = 2.0; // x2

    private double multiplicadorClickGlobal = 1;
    private double multiplicadorDpsGlobal = 1;
    private double multiplicadorOroGlobal = 1;
    private double multiplicadorGananciasOfflineMejoras = 1;

    private double bonusHorasMaximasOffline = 0;
    private double probabilidadCriticoClickActual = 0;
    private double multiplicadorCriticoClickActual = 2;
    private double autoClicksPorSegundo = 0;
    private double acumuladorAutoClicks = 0;
    private float tiempoDesdeUltimoRefrescoMejoras = 0f;
    private const float intervaloRefrescoMejoras = 0.5f;

    // Rendimiento UI: refresco completo de interfaz limitado durante el combate.
    private float tiempoDesdeUltimoRefrescoInterfaz = 0f;
    private const float intervaloRefrescoInterfaz = 0.1f; // 10 refrescos/seg
    private bool interfazPendiente = false;
    private int ultimoNivelTemaAplicado = -1;             // evita reaplicar el tema cada frame
    private Coroutine corrutinaTembleque;                 // referencia cacheada del tembleque
    private double porcentajeDpsGlobalAlClick = 0;

    // Lógica del sistema de oleadas / Punk Slayer
    [Header("Sistema Punk Slayer")]
    public int nivelActual = 1;
    public int punksDerrotados = 0;
    public const int PUNKS_PARA_JEFE = 10;                 // base; la Investigación lo reduce
    private int punksParaJefeActual = PUNKS_PARA_JEFE;     // valor efectivo (recalculado en AplicarMejorasGlobalesCompradas)

    [Header("Balance Vida Enemigos")]
    [SerializeField] private double vidaBaseEnemigo = 10;
    [SerializeField] private double factorVidaPorNivel = 1.05;
    [SerializeField] private double multiplicadorVidaBoss = 10;

    [Header("Balance Oro Enemigos")]
    [SerializeField] private double oroBase = 5;
    [SerializeField] private double factorOroPorNivel = 1.07;
    [SerializeField] private double multiplicadorOroBoss = 8;

    [Header("Control de Pisos")]
    public int nivelMaximoDesbloqueado = 1;
    // Récord de piso alcanzado en CUALQUIER run: a diferencia de nivelMaximoDesbloqueado,
    // la Purga Sagrada NO lo resetea. Lo usan las recompensas de "atención" (popup fugaz,
    // cofres por tiempo) para no desplomarse justo después de ascender.
    public int pisoMaximoHistorico = 1;
    [SerializeField] private bool avanceAutomatico = true;

    [Header("UI Control de Pisos")]
    public Button botonPisoAnterior;
    public Button botonPisoSiguiente;
    public Button botonAutoAvance;
    public Sprite spriteAutoOn;    // ← AÑADE
    public Sprite spriteAutoOff;   // ← AÑADE
    public TextMeshProUGUI textoBotonAutoAvance;

    private double enemigoVidaMaxima;
    private double enemigoVidaActual;
    private float tiempoJefeRestante = 30f;
    private bool esNivelDeJefe = false;
    private bool enemigoEsDeOro = false;   // Objetivo de Valor: el enemigo actual suelta ×oro al morir

    [HideInInspector]
    public List<UIHeroe> listaUIHeroes = new List<UIHeroe>();
    public List<Heroe> listaHeroes;

    [Header("Sistema de Texto Flotante")]
    public GameObject prefabTextoDaño;       // Aquí arrastraremos el Prefab que acabamos de hacer
    public Transform contenedorTextoDaño;   // El Canvas o el panel donde nacerán los textos

    // Pool de textos flotantes: se reutilizan en vez de Instantiate/Destroy por
    // golpe (clave en móvil, sobre todo con autoclicker rápido). Tope para no
    // saturar el Canvas; al llegar al tope se recicla el más antiguo.
    private const int MAX_TEXTOS_FLOTANTES = 30;
    private readonly List<TextoFlotante> poolTextosFlotantes = new List<TextoFlotante>();
    private int indiceReciclajeTexto = 0;

    private Vector3 posicionOriginalBicho;
    private bool posicionGuardada = false;
    [Header("Sistema de Guardado")]
    [SerializeField] private float intervaloAutoguardado = 10f;
    private float tiempoDesdeUltimoGuardado = 0f;
    private float tiempoDesdeUltimaSubidaNube = 0f;
    [SerializeField] private float intervaloSubidaNube = 120f; // cada 2 minutos
    private bool guardadoPendiente = false;
    private bool puedeGuardar = false;
    private string playerId = "";

    // ── DEBUG TEMPORAL: trazas del ciclo de guardado del EQUIPAMIENTO ──────────
    // Sirve para reproducir/confirmar el bug del wipe de equipo. Ponlo en false
    // cuando esté verificado resuelto (las salvaguardas anti-wipe quedan activas).
    public static bool LogEquipo = true;

    // Fecha (ticks) del último guardado de la NUBE que este dispositivo conoce.
    // Arranca en 0: hasta que no verifiquemos la nube, NO subimos nada que pueda
    // pisar un guardado existente (anti multi-dispositivo).
    private long ticksNubeConocida = 0;

    private string nick = "";

    // Avatar/personaje elegido por el jugador (id de FichaCombatiente). Lo posee el
    // GameManager (como el nick): se guarda/carga y sobrevive a la Purga.
    private string avatarSeleccionado = "";

    [Header("Prestigio / Purga Sagrada")]
    [SerializeField] private long esquirlasSagradas = 0;
    [SerializeField] private int totalPurgasRealizadas = 0;
    [SerializeField] private bool primeraPurgaRealizada = false;

    [Header("Monedas UI")]
    public TMPro.TextMeshProUGUI textoChatarra;
    [SerializeField] private long chatarra = 0;

    [Header("Núcleos de Datos UI")]
    public TMPro.TextMeshProUGUI textoNucleos;
    // Moneda de la mazmorra de Núcleos. Se gasta en el árbol de Investigación.
    // La posee el GameManager (como Chatarra/Esquirlas): se guarda/carga y SOBREVIVE
    // a la Purga (ResetearRunPorPurga no la toca).
    [SerializeField] private long nucleosDatos = 0;

    // ─── Llaves de mazmorra ──────────────────────────────────────────────────
    // Moneda PERMANENTE con contador POR mazmorra (id → cantidad). La dan las
    // recompensas de atención; se cobra 1 al Pelear/Barrer sin intentos diarios.
    // NO se resetea. Se persiste como lista en SaveData.llavesMazmorra.
    private readonly Dictionary<string, long> llavesPorMazmorra = new Dictionary<string, long>();
    // Aviso a la UI (pantalla de mazmorra) cuando cambia algún contador de llaves.
    public event Action OnLlavesCambiadas;
    // Aviso a la UI (pantalla de Arena) cuando cambia el contador de tickets.
    public event Action OnTicketsArenaCambiados;

    // ─── Progreso de Mazmorras PvE ───────────────────────────────────────────
    // El GameManager es el "dueño" de estos datos persistentes (como las
    // esquirlas): así se guardan/cargan con el orden correcto y SOBREVIVEN a la
    // Purga (ResetearRunPorPurga no los toca). La LÓGICA vive en ControladorMazmorra,
    // que lee/muta los EstadoMazmorra de esta lista (por id).
    [SerializeField] private List<EstadoMazmorra> mazmorras = new List<EstadoMazmorra>();
    public List<EstadoMazmorra> Mazmorras => mazmorras;

    // Estado de la Arena (combates diarios; la puntuación vive en UGS). Lo posee el
    // GameManager igual que las mazmorras: se guarda/carga y sobrevive a la Purga.
    [SerializeField] private EstadoArena arena = new EstadoArena();
    public EstadoArena ArenaEstado => arena;

    // Preparado para futuros Amuletos.
    // Todavía no se usan en gameplay.
    private List<AmuletoPrestigioSaveData> amuletosPrestigioGuardados = new List<AmuletoPrestigioSaveData>();

    [Header("Balance Purga Sagrada")]
    [SerializeField] private int pisoMinimoEsquirlasSagradas = 100;
    [SerializeField] private double esquirlasBasePurga = 25.0;
    [SerializeField] private double exponenteEsquirlasPurga = 1.5;

    [Header("Amuletos de Prestigio")]
    [SerializeField] private List<AmuletoPrestigio> amuletosPrestigioDisponibles = new List<AmuletoPrestigio>();

    [Header("Ganancias Offline")]
    [SerializeField] private bool activarGananciasOffline = true;
    [SerializeField] private float multiplicadorGananciaOffline = 0.10f;
    [SerializeField] private float horasMaximasOffline = 8f;
    [SerializeField] private float segundosMinimosParaOffline = 30f;

    [Header("UI Ganancias Offline")]
    public GameObject panelGananciasOffline;
    public TextMeshProUGUI textoGananciasOffline;
    public RectTransform cajaPopupGananciasOffline;

    [Header("Popup de Mejoras de Héroe")]
    public PopupMejorasHeroe popupMejorasHeroe;

    public const int MODO_COMPRA_MAX = -1;

    [Header("Compra múltiple")]
    // Cantidad de niveles a comprar de golpe: 1, 10, 25, 100... o MODO_COMPRA_MAX.
    public int cantidadCompraSeleccionada = 1;

    [Header("Habilidades Activas")]
    [SerializeField] private ActiveSkillManager activeSkillManager;

    [Header("Drops de equipo del héroe-dios")]
    [SerializeField] private bool dropsEquipoActivados = true;
    [SerializeField] private double probDropJefe = 0.25;          // 25% en jefes normales

    public event System.Action OnNickCambiado;

 
    private async void Start()
    {

        listaUIHeroes.Clear();

        // Gestor de buffs temporales (sin UI): existe antes de cargar para recoger el
        // estado guardado directamente en su Awake.
        if (GestorBuffs.Instance == null)
            new GameObject("GestorBuffs").AddComponent<GestorBuffs>();

        PrepararEstadoInicialHeroes();
        await CargarPartida();      // antes: CargarPartidaSiExiste();
        if (GestorNube.Instancia != null)
        {
            GestorNube.Instancia.AlVincularCuenta += OnCuentaRecuperada;
            GestorNube.Instancia.AlCerrarSesion += OnSesionCerrada;
        }

    // Creación física de los prefabs
    for (int i = 0; i < listaHeroes.Count; i++)
    {
        GameObject nuevaFilaGO = Instantiate(heroePrefab, contenedorHeroes);
        nuevaFilaGO.name = $"FilaHeroe_{i}";

        UIHeroe scriptUI = nuevaFilaGO.GetComponentInChildren<UIHeroe>();
        if (scriptUI != null)
        {
            scriptUI.Inicializar(i, this);
            listaUIHeroes.Add(scriptUI);
        }
    }

    ComprobarDesbloqueos();

    GenerarEnemigo();
    CalcularDañoBanda();

    ActualizarTodasLasFilasHeroes();
    ActualizarInterfaz();

    Debug.Log("Ruta de guardado: " + SaveManager.ObtenerRutaGuardado());
    if (GestorEquipoDios.Instance != null) GestorEquipoDios.Instance.OnEquipoCambiado += OnEquipoDiosCambiado;
    if (GestorRanking.Instance != null) GestorRanking.Instance.Inicializar(this);
}

    private void Update()
    {
        tiempoDesdeUltimaSubidaNube += Time.deltaTime;
        if (tiempoDesdeUltimaSubidaNube >= intervaloSubidaNube)
        {
            tiempoDesdeUltimaSubidaNube = 0f;
            SubirGuardadoANube();   // ya está protegido por puedeGuardar y EstaListo
        }
        // 1. DAÑO PROGRESIVO CONTINUO DE HÉROES
        if (enemigoVidaActual > 0)
        {
            double dpsActual = ObtenerDpsAutomaticoTotalActual();

            if (dpsActual > 0)
            {
                double dañoDps = dpsActual * Time.deltaTime;
                AtacarEnemigo(dañoDps);
            }
        }

        // 2. AUTOCLICKER REAL
        ActualizarAutoclicker();

        // 3. Control del reloj del Jefe
        if (esNivelDeJefe)
        {
            tiempoJefeRestante -= Time.deltaTime;
            if (tiempoJefeRestante <= 0)
            {
                FalloJefe();
            }
            ActualizarTextoTemporizador();
        }

        // Refresco periódico de los colores de las mejoras (estado de dinero)
        tiempoDesdeUltimoRefrescoMejoras += Time.deltaTime;
        if (tiempoDesdeUltimoRefrescoMejoras >= intervaloRefrescoMejoras)
        {
            tiempoDesdeUltimoRefrescoMejoras = 0f;
            RefrescarColoresMejoras();
        }

        // Refresco completo de interfaz, limitado a intervaloRefrescoInterfaz.
        if (interfazPendiente)
        {
            tiempoDesdeUltimoRefrescoInterfaz += Time.deltaTime;
            if (tiempoDesdeUltimoRefrescoInterfaz >= intervaloRefrescoInterfaz)
            {
                tiempoDesdeUltimoRefrescoInterfaz = 0f;
                interfazPendiente = false;
                ActualizarInterfaz();
            }
        }

        GestionarAutoguardado();
    }
    private async void OnCuentaRecuperada()
    {
        puedeGuardar = false;

        SaveData nube = null;
        for (int intento = 0; intento < 6; intento++)
        {
            await Task.Delay(intento == 0 ? 500 : 800);
            nube = await GestorNube.Instancia.DescargarDeNube();
            if (nube != null) break;
        }

        if (nube != null)
        {
            // En una recuperación, la partida de la CUENTA (nube) MANDA. El estado
            // local pertenece a la sesión anónima anterior (otra identidad) y suele
            // tener una fecha más reciente, así que NO lo comparamos: aplicamos la nube.
            AplicarSaveData(nube);
            SaveManager.Guardar(nube);
            ticksNubeConocida = nube.ultimaFechaGuardadoUtcTicks;
            ActualizarTodasLasFilasHeroes();
            ActualizarInterfaz();
            GenerarEnemigo();
            CalcularDañoBanda();

            puedeGuardar = true;
            Debug.Log("[GameManager] Cuenta recuperada. Partida restaurada. Guardado ACTIVADO.");
        }
        else if (!GestorNube.Instancia.UltimaDescargaFallo)
        {
            // El estado ACTUAL (sesión anónima) se conserva y pasa a ser el de la
            // cuenta. Confirmamos los sistemas de escena en memoria como
            // autoritativos: sin esto, ConstruirSaveData los trataría como "no
            // fiables" y no los guardaría.
            ConfirmarEstadoSistemasDeEscena();
            puedeGuardar = true;
            Debug.Log("[GameManager] Cuenta sin partida previa. Guardado ACTIVADO con estado actual.");
        }
        else
        {
            puedeGuardar = false;
            Debug.LogWarning("[GameManager] Recuperación fallida por conexión. Guardado DESACTIVADO.");
        }
    }

    // Tras cerrar sesión se EMPIEZA PARTIDA NUEVA: la partida de la cuenta
    // antigua queda intacta en SU nube (se recupera volviendo a entrar con ese
    // correo) y aquí no debe quedar rastro. En vez de resetear sistema a sistema
    // (frágil), borramos la copia local y recargamos la escena: el arranque
    // normal verá "sin local + nube (de la identidad anónima nueva) vacía" y
    // pasará por el camino ya probado de "jugador nuevo confirmado".
    // Este evento solo se dispara si el cambio de identidad terminó bien, así
    // que borrar aquí nunca toca datos de una sesión que siga viva.
    private void OnSesionCerrada()
    {
        puedeGuardar = false;      // que nada escriba el estado de la cuenta vieja
        ticksNubeConocida = 0;
        SaveManager.BorrarGuardado();
        Debug.Log("[GameManager] Sesión cerrada. Borrado el guardado local; recargando escena para partida nueva.");

        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    private async void OnCuentaVinculadaORecuperada()
    {
        SaveData nube = await GestorNube.Instancia.DescargarDeNube();

        if (nube == null)
        {
            Debug.Log("[GameManager] No hay partida en la nube para esta cuenta.");
            return;
        }

        Debug.Log("[GameManager] Partida recuperada de la nube. Aplicando...");
        AplicarSaveData(nube);
        SaveManager.Guardar(nube);
        ticksNubeConocida = nube.ultimaFechaGuardadoUtcTicks;

        // Refrescar toda la UI del juego.
        ActualizarTodasLasFilasHeroes();
        ActualizarInterfaz();
    }

    // ANTES: RegistrarClick (Daba oro). AHORA: Golpea al Punk con tu daño por click
    public void RegistrarClick()
    {
        ProcesarClick();
    }

    private void RegistrarClickAutomatico()
    {
        ProcesarClick();
    }

    private void ProcesarClick()
    {
        if (enemigoVidaActual <= 0)
            return;

        // Detiene el tembleque anterior (por referencia, sin reflexión por string).
        if (corrutinaTembleque != null) StopCoroutine(corrutinaTembleque);

        // Inicia el efecto de sacudida
        corrutinaTembleque = StartCoroutine(CorrutinaTembleque());

        double dañoClickBase = CalcularDañoClickManual(out bool esCritico);

        double dañoClickFinal = AtacarEnemigo(dañoClickBase);

        CrearTextoDaño(dañoClickFinal, esCritico);

        BuscarActiveSkillManagerSiHaceFalta();

        if (activeSkillManager != null)
        {
            activeSkillManager.RegistrarClickParaSobrecarga();
            activeSkillManager.RegistrarGolpeParaHackeo();
        }
    }
    private double CalcularDañoClickManual(out bool esCritico)
    {
        esCritico = false;

        double dañoFinal = ObtenerDañoClickConBuffTemporal();

        BuscarActiveSkillManagerSiHaceFalta();

        if (activeSkillManager != null && activeSkillManager.DebeForzarCriticoClick())
        {
            esCritico = true;

            // Filo Amplificado: durante Golpe Crítico el multiplicador de crítico sube.
            double multCriticoEfecto = multiplicadorCriticoClickActual + activeSkillManager.ObtenerBonusDanoCriticoGolpeCritico();
            dañoFinal *= multCriticoEfecto;

            // Doble Filo: un único re-crit (sin encadenar) con probabilidad de Investigación.
            double probReCritico = activeSkillManager.ObtenerProbReCriticoGolpeCritico();
            if (probReCritico > 0 && UnityEngine.Random.value < probReCritico)
                dañoFinal *= multCriticoEfecto;

            return dañoFinal;
        }

        float probabilidadCritico = Mathf.Clamp01((float)probabilidadCriticoClickActual);

        if (probabilidadCritico > 0 && UnityEngine.Random.value < probabilidadCritico)
        {
            esCritico = true;
            dañoFinal *= multiplicadorCriticoClickActual;
        }

        return dañoFinal;
    }
    // Lanza N golpes de CLIC reales de una vez (Descarga Real de la Lluvia): cada uno tira su
    // crítico y usa el daño por clic; se BATCHEAN en un solo impacto/número para no petar la UI.
    // SÍ cuentan como N clics para Sobrecarga (cargas) y Hackeo (vulnerabilidad).
    public void LanzarGolpesDeClicReales(int cantidad)
    {
        if (cantidad <= 0 || enemigoVidaActual <= 0)
            return;

        // El daño base por golpe es el mismo para todo el lote: lo calculamos UNA sola vez
        // (evita recorrer los nodos de Investigación por golpe) y solo variamos la tirada de
        // crítico. Coste O(N) trivial aunque N sea enorme; un único impacto y un único número.
        double baseDaño = ObtenerDañoClickConBuffTemporal();

        BuscarActiveSkillManagerSiHaceFalta();
        bool forzarCritico = activeSkillManager != null && activeSkillManager.DebeForzarCriticoClick();

        double total = 0.0;
        bool algunCritico = false;

        if (forzarCritico)
        {
            // Durante Golpe Crítico: todos critean; cada uno puede re-critear una vez (Doble Filo).
            double multCritico = multiplicadorCriticoClickActual + activeSkillManager.ObtenerBonusDanoCriticoGolpeCritico();
            double probReCritico = activeSkillManager.ObtenerProbReCriticoGolpeCritico();
            algunCritico = true;

            for (int i = 0; i < cantidad; i++)
            {
                double d = baseDaño * multCritico;
                if (probReCritico > 0 && UnityEngine.Random.value < probReCritico)
                    d *= multCritico;
                total += d;
            }
        }
        else
        {
            float probCritico = Mathf.Clamp01((float)probabilidadCriticoClickActual);

            for (int i = 0; i < cantidad; i++)
            {
                if (probCritico > 0 && UnityEngine.Random.value < probCritico)
                {
                    total += baseDaño * multiplicadorCriticoClickActual;
                    algunCritico = true;
                }
                else
                {
                    total += baseDaño;
                }
            }
        }

        double dañoFinal = AtacarEnemigo(total);

        if (dañoFinal > 0)
            CrearTextoDaño(dañoFinal, algunCritico);

        // Los golpes cuentan como N clics para Sobrecarga (cargas) y Hackeo (vulnerabilidad).
        if (activeSkillManager != null)
        {
            activeSkillManager.RegistrarClicksParaSobrecarga(cantidad);
            activeSkillManager.RegistrarGolpesParaHackeo(cantidad);
        }
    }

    private void ActualizarAutoclicker()
    {
        if (autoClicksPorSegundo <= 0)
            return;

        acumuladorAutoClicks += autoClicksPorSegundo * Time.deltaTime;

        int clicksAEjecutar = Mathf.FloorToInt((float)acumuladorAutoClicks);

        if (clicksAEjecutar <= 0)
            return;

        acumuladorAutoClicks -= clicksAEjecutar;

        for (int i = 0; i < clicksAEjecutar; i++)
        {
            RegistrarClickAutomatico();
        }
    }

    private double AtacarEnemigo(double daño)
    {
        if (enemigoVidaActual <= 0)
            return 0;

        if (double.IsNaN(daño) || daño <= 0)
            return 0;

        BuscarActiveSkillManagerSiHaceFalta();

        double dañoFinal = daño;

        if (activeSkillManager != null)
        {
            dañoFinal *= activeSkillManager.ObtenerMultiplicadorDañoRecibidoEnemigo();
        }

        // Buff temporal de daño (recompensas de atención): ×todo el daño (auto + clic).
        dañoFinal *= MultiplicadorBuff(TipoBuff.Dano);

        enemigoVidaActual -= dañoFinal;

        if (enemigoVidaActual <= 0)
        {
            enemigoVidaActual = 0;
            EnemigoMuere();
        }

        // Cada frame solo movemos el SLIDER (fluido y barato); el TEXTO de vida se
        // refresca con el resto de la UI a 10/seg (throttled), evitando reconstruir
        // strings cada frame.
        ActualizarSliderVida();
        interfazPendiente = true;

        return dañoFinal;
    }
    public bool HayEnemigoVivo()
    {
        return enemigoVidaActual > 0;
    }

    public void InfligirDañoDesdeHabilidad(double daño, bool mostrarTexto = true)
    {
        if (enemigoVidaActual <= 0)
            return;

        if (double.IsNaN(daño))
            return;

        if (daño <= 0)
            return;

        double dañoSeguro = double.IsInfinity(daño) ? enemigoVidaActual : daño;

        double dañoFinal = AtacarEnemigo(dañoSeguro);

        if (mostrarTexto)
        {
            CrearTextoDaño(dañoFinal, false);
        }
    }

    public bool HabilidadActivaDesbloqueada(TipoHabilidadActiva habilidad)
    {
        if (listaHeroes == null)
            return false;

        for (int i = 0; i < listaHeroes.Count; i++)
        {
            Heroe heroe = listaHeroes[i];

            if (heroe == null || heroe.listaMejoras == null)
                continue;

            for (int j = 0; j < heroe.listaMejoras.Count; j++)
            {
                Mejora mejora = heroe.listaMejoras[j];

                if (mejora == null)
                    continue;

                if (!mejora.comprada)
                    continue;

                if (mejora.tipoMejora != TipoMejora.DesbloquearHabilidadActiva)
                    continue;

                if (mejora.habilidadActivaADesbloquear == habilidad)
                    return true;
            }
        }

        return false;
    }


    private void EnemigoMuere()
    {
        double oroGanado = CalcularOroFinalEnemigoActual(true);

        // Fase 4 (Marca): botín crítico (probabilístico) y enemigo de oro (flag) multiplican el botín.
        BuscarActiveSkillManagerSiHaceFalta();
        if (activeSkillManager != null)
        {
            oroGanado *= activeSkillManager.IntentarBotinCriticoMarca();
            if (enemigoEsDeOro)
                oroGanado *= activeSkillManager.ObtenerFactorEnemigoOro();
        }

        // Buff temporal de oro (recompensas de atención).
        oroGanado *= MultiplicadorBuff(TipoBuff.Oro);

        oroActual += oroGanado;

        // Si era jefe
        if (esNivelDeJefe)
        {
            ProcesarDropJefe(nivelActual);
            int siguienteNivel = nivelActual + 1;

            DesbloquearNivel(siguienteNivel);

            Debug.Log($"¡JEFE DERROTADO! Piso {siguienteNivel} desbloqueado.");

            CambiarNivelManual(siguienteNivel, false);

            GuardarPartida();
            return;
        }

        // Si estás en un piso ya completado, solo farmeas.
        // No seguimos contando 0/10, 1/10, 2/10...
        // Si estás en un piso ya completado
        if (EstaFarmeandoPisoCompletado())
        {
            if (avanceAutomatico)
            {
                Debug.Log($"AUTO ON: volviendo al piso máximo desbloqueado {nivelMaximoDesbloqueado}.");

                CambiarNivelManual(nivelMaximoDesbloqueado, false);

                GuardarPartida();
                return;
            }
            else
            {
                // AUTO OFF: te quedas farmeando este piso
                GenerarEnemigo();
                ActualizarInterfaz();
                MarcarGuardadoPendiente();
                return;
            }
        }

        // Si estás en el piso máximo, sí estás progresando
        punksDerrotados++;

        if (punksDerrotados >= punksParaJefeActual)
        {
            punksDerrotados = 0;

            int siguienteNivel = nivelActual + 1;

            DesbloquearNivel(siguienteNivel);

            if (avanceAutomatico)
            {
                Debug.Log($"Piso completado. Avanzando al piso {siguienteNivel}.");
                CambiarNivelManual(siguienteNivel, false);
                GuardarPartida();
                return;
            }
            else
            {
                Debug.Log($"Piso {nivelActual} completado, pero el auto-avance está desactivado. Te quedas farmeando.");
            }
        }

        GenerarEnemigo();
        ActualizarInterfaz();

        MarcarGuardadoPendiente();
    }
   private void FalloJefe()
    {
        int nivelAnterior = Mathf.Max(1, nivelActual - 1);

        Debug.Log($"¡El jefe te ha pateado! Volviendo al piso {nivelAnterior}.");

        // Desactivar AUTO para que el jugador farmee en paz antes de reintentar.
        avanceAutomatico = false;
        ActualizarAspectoBotonAuto();

        CambiarNivelManual(nivelAnterior, false);

        GuardarPartida();
    }
    private void DesbloquearNivel(int nuevoNivel)
    {
        if (nuevoNivel > nivelMaximoDesbloqueado)
        {
            nivelMaximoDesbloqueado = nuevoNivel;
            if (nivelMaximoDesbloqueado > pisoMaximoHistorico) pisoMaximoHistorico = nivelMaximoDesbloqueado;
            if (GestorRanking.Instance != null) _ = GestorRanking.Instance.SubirPiso(nivelMaximoDesbloqueado);
            Debug.Log($"Nuevo piso desbloqueado: {nivelMaximoDesbloqueado}");
        }
    }

    private void CambiarNivelManual(int nuevoNivel, bool guardar = true)
    {
        nivelActual = Mathf.Clamp(nuevoNivel, 1, nivelMaximoDesbloqueado);

        punksDerrotados = 0;
        esNivelDeJefe = nivelActual % 10 == 0;
        tiempoJefeRestante = 30f;

        GenerarEnemigo();
        ActualizarInterfaz();
        ThemeManager.Instance.ApplyThemeForZone(nivelActual); 

        if (guardar)
        {
            GuardarPartida();
        }
    }

    public void IrPisoAnterior()
    {
        if (nivelActual <= 1)
            return;

        CambiarNivelManual(nivelActual - 1);
    }

    public void IrPisoSiguiente()
    {
        if (nivelActual >= nivelMaximoDesbloqueado)
            return;

        CambiarNivelManual(nivelActual + 1);
    }
    private bool EstaFarmeandoPisoCompletado()
    {
        return !esNivelDeJefe && nivelActual < nivelMaximoDesbloqueado;
    }

    public void AlternarAvanceAutomatico()
    {
        avanceAutomatico = !avanceAutomatico;

        ActualizarInterfaz();
        GuardarPartida();
        ActualizarAspectoBotonAuto(); 
    }

    private void ActualizarAspectoBotonAuto()
{
    if (botonAutoAvance != null && spriteAutoOn != null && spriteAutoOff != null)
    {
        Image img = botonAutoAvance.GetComponent<Image>();
        if (img != null)
            img.sprite = avanceAutomatico ? spriteAutoOn : spriteAutoOff;
    }
}
    private double CalcularVidaMaximaEnemigo(int nivel, bool esJefe)
    {
        int nivelSeguro = Mathf.Max(1, nivel);

        double vida = vidaBaseEnemigo * System.Math.Pow(factorVidaPorNivel, nivelSeguro);

        if (esJefe)
        {
            vida *= multiplicadorVidaBoss;
            vida *= ObtenerFactorVidaJefe();                // amuleto (cap -90%)
            vida *= ObtenerFactorVidaJefeInvestigacion();   // investigación (factor propio, cap -50%)
        }

        if (double.IsNaN(vida) || double.IsInfinity(vida) || vida < 1)
        {
            return 1;
        }

        return System.Math.Max(1, System.Math.Floor(vida));
    }

    private double CalcularOroBaseEnemigo(int nivel, bool esJefe)
    {
        int nivelSeguro = Mathf.Max(1, nivel);

        double oro = oroBase * System.Math.Pow(factorOroPorNivel, nivelSeguro - 1);

        if (esJefe)
        {
            oro *= multiplicadorOroBoss;
        }

        if (double.IsNaN(oro) || double.IsInfinity(oro) || oro < 1)
        {
            return 1;
        }

        return System.Math.Max(1, System.Math.Floor(oro));
    }

    private double CalcularOroFinalEnemigo(int nivel, bool esJefe, bool aplicarMarcaRecompensa)
    {
        double oroGanado = CalcularOroBaseEnemigo(nivel, esJefe);

        // Mejoras globales de oro.
        oroGanado *= multiplicadorOroGlobal;
        // Bonus permanente de Amuletos de Prestigio.
        oroGanado *= ObtenerMultiplicadorOroAmuletosPrestigio();
        // Bonus permanente del árbol de Investigación (Global).
        oroGanado *= ObtenerMultiplicadorOroInvestigacion();


        // Botín de Sangre.
        // En muerte real sí se aplica.
        // En offline recomiendo NO aplicarla.
        if (aplicarMarcaRecompensa)
        {
            BuscarActiveSkillManagerSiHaceFalta();

            if (activeSkillManager != null)
            {
                oroGanado *= activeSkillManager.ObtenerMultiplicadorOroPorMuerte(esJefe);
            }
        }

        if (double.IsNaN(oroGanado) || double.IsInfinity(oroGanado) || oroGanado < 1)
        {
            return 1;
        }

        return System.Math.Max(1, System.Math.Floor(oroGanado));
    }

    private double CalcularOroFinalEnemigoActual(bool aplicarMarcaRecompensa)
    {
        return CalcularOroFinalEnemigo(nivelActual, esNivelDeJefe, aplicarMarcaRecompensa);
    }

    private void GenerarEnemigo()
    {
        ComprobarTipoDePiso(nivelActual);

        // Objetivo de Valor: durante la Marca, un enemigo NORMAL puede ser "de oro" (×oro al morir).
        enemigoEsDeOro = false;
        if (!esNivelDeJefe)
        {
            BuscarActiveSkillManagerSiHaceFalta();
            if (activeSkillManager != null)
                enemigoEsDeOro = activeSkillManager.IntentarGenerarEnemigoOro();
        }

        enemigoVidaMaxima = CalcularVidaMaximaEnemigo(nivelActual, esNivelDeJefe);
        enemigoVidaActual = enemigoVidaMaxima;

        if (sliderVidaEnemigo != null)
        {
            // Slider normalizado 0..1: evita el desbordamiento de float con vidas enormes.
            sliderVidaEnemigo.minValue = 0f;
            sliderVidaEnemigo.maxValue = 1f;
            sliderVidaEnemigo.value = 1f; // vida llena
        }

        if (imagenEnemigo != null && spritesPunksNormales != null && spritesPunksNormales.Count > 0)
        {
            int indiceAleatorio = UnityEngine.Random.Range(0, spritesPunksNormales.Count);
            imagenEnemigo.sprite = spritesPunksNormales[indiceAleatorio];
        }

        // Tinte dorado si es enemigo "de oro"; blanco (normal) en caso contrario.
        if (imagenEnemigo != null)
            imagenEnemigo.color = enemigoEsDeOro ? new Color(1f, 0.84f, 0.1f, 1f) : Color.white;
    }

    public void RecalcularTodo() 
    {
        CalcularDañoBanda();
        ActualizarInterfaz();
    }

    public bool TieneOroSuficiente(double cantidad)
    {
        return oroActual >= cantidad;
    }

    public bool DebeMostrarMejoraEnUI(int indiceHeroe, int indiceMejora)
    {
        if (indiceHeroe < 0 || indiceHeroe >= listaHeroes.Count)
            return false;

        Heroe heroe = listaHeroes[indiceHeroe];

        if (indiceMejora < 0 || indiceMejora >= heroe.listaMejoras.Count)
            return false;

        Mejora mejora = heroe.listaMejoras[indiceMejora];
        int mejorasCompradas = heroe.ObtenerMejorasCompradas();

        return heroe.nivel > 0 && (mejora.comprada || indiceMejora == mejorasCompradas);
    }

    public bool PuedeComprarMejora(int indiceHeroe, int indiceMejora)
    {
        if (indiceHeroe < 0 || indiceHeroe >= listaHeroes.Count)
            return false;

        Heroe heroe = listaHeroes[indiceHeroe];

        if (indiceMejora < 0 || indiceMejora >= heroe.listaMejoras.Count)
            return false;

        Mejora mejora = heroe.listaMejoras[indiceMejora];

        if (heroe.nivel <= 0)
            return false;

        if (mejora.comprada)
            return false;

        // Mantiene el sistema en cadena:
        // solo puedes comprar la siguiente mejora pendiente.
        if (indiceMejora != heroe.ObtenerMejorasCompradas())
            return false;

        if (heroe.nivel < mejora.nivelNecesario)
            return false;

        if (oroActual < mejora.coste)
            return false;

    return true;
}
    public double ObtenerDañoPorClickActual()
    {
        return dañoPorClick;
    }

    public double ObtenerDpsPasivoHeroesActual()
    {
        return dpsPasivoHeroes;
    }

    public double ObtenerDpsAutomaticoTotalBase()
    {
        return dañoPorSegundoTotal;
    }

    public double ObtenerDpsAutomaticoTotalActual()
    {
        double dpsBase = ObtenerDpsAutomaticoTotalBase();

        BuscarActiveSkillManagerSiHaceFalta();

        if (activeSkillManager != null)
            dpsBase *= activeSkillManager.ObtenerMultiplicadorDpsTemporal();

        return dpsBase;
    }

    // DPC "en vivo": parte del clic + el trozo proporcional al DPS pasivo, que
    // escala con los buffs temporales de DPS (Sobrecarga Heroica). El trozo fijo
    // del clic no se toca. Se calcula al vuelo para no recachear dañoPorClick
    // cada frame mientras el buff está activo.
    private double ObtenerDañoClickConBuffTemporal()
    {
        double dpc = dañoPorClick;

        if (dañoClickSliceDps > 0)
        {
            BuscarActiveSkillManagerSiHaceFalta();

            if (activeSkillManager != null)
            {
                double multTemporal = activeSkillManager.ObtenerMultiplicadorDpsTemporal();

                if (multTemporal > 1.0)
                    dpc += dañoClickSliceDps * (multTemporal - 1.0);
            }
        }

        return dpc;
    }

    public double ObtenerDpcRealActual()
    {
        // Daño efectivo del próximo click contra el enemigo.
        // No registra clicks.
        // No ataca al enemigo.
        // No genera texto flotante.
        // No tira crítico aleatorio.
        // Sí incluye crítico garantizado si la habilidad está activa.
        // Sí incluye efectos de daño recibido como Hackeo de Sistemas.
        // Sí incluye el buff temporal de DPS (Sobrecarga) sobre el trozo de DPS del clic.

        double dpc = ObtenerDañoClickConBuffTemporal();

        BuscarActiveSkillManagerSiHaceFalta();

        if (activeSkillManager != null)
        {
            if (activeSkillManager.DebeForzarCriticoClick())
            {
                dpc *= multiplicadorCriticoClickActual + activeSkillManager.ObtenerBonusDanoCriticoGolpeCritico();
            }

            dpc *= activeSkillManager.ObtenerMultiplicadorDañoRecibidoEnemigo();
        }

        return dpc;
    }

    public double ObtenerDpsRealActual()
    {
        // DPS efectivo que el enemigo está recibiendo ahora mismo por héroes.
        // Incluye DPS pasivo de héroes.
        // Incluye mejoras globales de DPS.
        // Incluye Sobrecarga Heroica.
        // Incluye efectos de daño recibido como Hackeo de Sistemas.
        // No incluye autoclicker.
        // No incluye Lluvia de Hostias porque es daño instantáneo.
        // No incluye Botín de Sangre porque afecta al oro.

        double dps = ObtenerDpsAutomaticoTotalActual();

        BuscarActiveSkillManagerSiHaceFalta();

        if (activeSkillManager != null)
        {
            dps *= activeSkillManager.ObtenerMultiplicadorDañoRecibidoEnemigo();
        }

        return dps;
    }

    /// <summary>
    /// DPS real de un héroe individual, con todos los multiplicadores globales aplicados.
    /// Es lo que se muestra en la tarjeta de cada héroe.
    /// </summary>
    public double ObtenerDpsIndividualReal(int idHeroe)
    {
        if (idHeroe < 0 || idHeroe >= listaHeroes.Count) return 0;

        Heroe heroe = listaHeroes[idHeroe];
        if (heroe.nivel <= 0) return 0;

        double dañoBase = heroe.ObtenerDañoActual();

        if (idHeroe == 0)
        {
            // Héroe de clicks: no lleva multiplicadores de DPS pasivo
            return dañoBase;
        }

        double multiplicadorPrestigio = ObtenerMultiplicadorDpsAmuletosPrestigio();
        return dañoBase * multiplicadorDpsGlobal * multiplicadorPrestigio
               * ObtenerMultiplicadorDpsInvestigacion();
    }
    
    public long ObtenerEsquirlasSagradas()
    {
        return esquirlasSagradas;
    }
    
    public long CalcularEsquirlasGanadasPorPurga()
    {
        return CalcularEsquirlasGanadasPorPiso(nivelMaximoDesbloqueado);
    }

    // Récord de piso de CUALQUIER run (sobrevive a la Purga). Lo usan las recompensas
    // de atención (popup fugaz, cofres por tiempo) para no depender del piso volátil
    // de la run actual: justo tras ascender, nivelMaximoDesbloqueado vuelve a 1.
    public int ObtenerPisoMaximoHistorico()
    {
        return Mathf.Max(pisoMaximoHistorico, nivelMaximoDesbloqueado);
    }

    public long CalcularEsquirlasGanadasPorPisoMaximoHistorico()
    {
        return CalcularEsquirlasGanadasPorPiso(ObtenerPisoMaximoHistorico());
    }

    public int ObtenerPisoMinimoEsquirlasSagradas()
    {
        return pisoMinimoEsquirlasSagradas;
    }

    public long CalcularEsquirlasGanadasPorPiso(int pisoMaximo)
    {
        if (pisoMaximo < pisoMinimoEsquirlasSagradas)
            return 0;

        double proporcion = (double)pisoMaximo / pisoMinimoEsquirlasSagradas;

        double esquirlasCalculadas = esquirlasBasePurga *
                                    Math.Pow(proporcion, exponenteEsquirlasPurga);
        
        esquirlasCalculadas *= ObtenerFactorEquipoGlobal(TipoBonusEquipo.GlobalEsquirlas);

        // Bonus del árbol de Investigación (Cosecha Sagrada, aditivo per-anillo: tope ×4
        // con los 8 anillos maxeados). ObtenerFactor vale para aditivo (1 + Σ) y multiplicativo.
        if (GestorInvestigacion.Instance != null)
            esquirlasCalculadas *= GestorInvestigacion.Instance.ObtenerFactor(TipoEfectoInvestigacion.MultEsquirlasPurga);

        if (double.IsNaN(esquirlasCalculadas) || esquirlasCalculadas <= 0)
            return 0;

        if (double.IsInfinity(esquirlasCalculadas))
            return long.MaxValue;

        return Math.Max(0, (long)Math.Floor(esquirlasCalculadas));
    }
    public void EjecutarPurgaSagrada()
    {
        long esquirlasGanadas = CalcularEsquirlasGanadasPorPurga();

        if (esquirlasGanadas <= 0)
        {
            Debug.LogWarning(
                $"Purga Sagrada cancelada. Piso máximo actual: {nivelMaximoDesbloqueado}. " +
                $"Necesitas llegar al piso {pisoMinimoEsquirlasSagradas} para obtener Esquirlas Sagradas."
            );

            return;
        }

        long esquirlasAntes = esquirlasSagradas;

        if (long.MaxValue - esquirlasSagradas < esquirlasGanadas)
            esquirlasSagradas = long.MaxValue;
        else
            esquirlasSagradas += esquirlasGanadas;

        totalPurgasRealizadas++;
        primeraPurgaRealizada = true;

        Debug.Log(
            $"PURGA SAGRADA EJECUTADA | Piso máximo: {nivelMaximoDesbloqueado} | " +
            $"Esquirlas ganadas: {esquirlasGanadas} | " +
            $"Esquirlas antes: {esquirlasAntes} | " +
            $"Esquirlas ahora: {esquirlasSagradas} | " +
            $"Total purgas: {totalPurgasRealizadas}"
        );

        ResetearRunPorPurga();

        GuardarPartida();
    }

    private void ResetearRunPorPurga()
    {
        // Progreso de la run actual.
        oroActual = 0;
        nivelActual = 1;
        nivelMaximoDesbloqueado = 1;
        punksDerrotados = 0;

        esNivelDeJefe = false;
        tiempoJefeRestante = 30f;

        // El autoavance lo dejamos como preferencia del jugador.

        ResetearHeroesPorPurga();

        BuscarActiveSkillManagerSiHaceFalta();

        if (activeSkillManager != null)
        {
            activeSkillManager.ResetearEstadoPorPurga();
        }

        acumuladorAutoClicks = 0;

        CalcularDañoBanda();
        ComprobarDesbloqueos();

        GenerarEnemigo();

        ActualizarTodasLasFilasHeroes();
        ActualizarInterfaz();

        guardadoPendiente = false;
        tiempoDesdeUltimoGuardado = 0f;

        Debug.Log("Run reseteada por Purga Sagrada.");
    }

    private void ResetearHeroesPorPurga()
    {
        if (listaHeroes == null)
            return;

        for (int i = 0; i < listaHeroes.Count; i++)
        {
            Heroe heroe = listaHeroes[i];

            if (heroe == null)
                continue;

            heroe.nivel = 0;
            heroe.desbloqueado = i == 0;

            if (heroe.listaMejoras == null)
                continue;

            for (int j = 0; j < heroe.listaMejoras.Count; j++)
            {
                if (heroe.listaMejoras[j] != null)
                    heroe.listaMejoras[j].comprada = false;
            }
        }
    }

    public int ObtenerTotalPurgasRealizadas()
    {
        return totalPurgasRealizadas;
    }

    public bool PrimeraPurgaRealizada()
    {
        return primeraPurgaRealizada;
    }

    public List<AmuletoPrestigioSaveData> ObtenerCopiaAmuletosPrestigioGuardados()
    {
        List<AmuletoPrestigioSaveData> copia = new List<AmuletoPrestigioSaveData>();

        for (int i = 0; i < amuletosPrestigioGuardados.Count; i++)
        {
            AmuletoPrestigioSaveData amuleto = amuletosPrestigioGuardados[i];

            if (amuleto == null)
                continue;

            copia.Add(new AmuletoPrestigioSaveData
            {
                idAmuleto = amuleto.idAmuleto,
                nivel = amuleto.nivel
            });
        }

        return copia;
    }

    public List<AmuletoPrestigio> ObtenerAmuletosPrestigioDisponibles()
    {
        return amuletosPrestigioDisponibles;
    }

    public AmuletoPrestigio ObtenerAmuletoPrestigioPorId(string idAmuleto)
    {
        if (string.IsNullOrWhiteSpace(idAmuleto))
            return null;

        for (int i = 0; i < amuletosPrestigioDisponibles.Count; i++)
        {
            AmuletoPrestigio amuleto = amuletosPrestigioDisponibles[i];

            if (amuleto == null)
                continue;

            if (amuleto.id == idAmuleto)
                return amuleto;
        }

        return null;
    }

    private AmuletoPrestigioSaveData ObtenerAmuletoPrestigioGuardadoPorId(string idAmuleto)
    {
        if (string.IsNullOrWhiteSpace(idAmuleto))
            return null;

        for (int i = 0; i < amuletosPrestigioGuardados.Count; i++)
        {
            AmuletoPrestigioSaveData amuletoGuardado = amuletosPrestigioGuardados[i];

            if (amuletoGuardado == null)
                continue;

            if (amuletoGuardado.idAmuleto == idAmuleto)
                return amuletoGuardado;
        }

        return null;
    }

    private AmuletoPrestigioSaveData ObtenerOCrearAmuletoPrestigioGuardado(string idAmuleto)
    {
        AmuletoPrestigioSaveData existente = ObtenerAmuletoPrestigioGuardadoPorId(idAmuleto);

        if (existente != null)
            return existente;

        AmuletoPrestigioSaveData nuevo = new AmuletoPrestigioSaveData
        {
            idAmuleto = idAmuleto,
            nivel = 0
        };

        amuletosPrestigioGuardados.Add(nuevo);

        return nuevo;
    }

    public int ObtenerNivelAmuletoPrestigio(string idAmuleto)
    {
        AmuletoPrestigioSaveData amuletoGuardado = ObtenerAmuletoPrestigioGuardadoPorId(idAmuleto);

        if (amuletoGuardado == null)
            return 0;

        return Mathf.Max(0, amuletoGuardado.nivel);
    }

    private double ObtenerMultiplicadorAmuletosPrestigio(TipoEfectoAmuletoPrestigio tipoEfecto)
    {
        double bonusAditivo = 0.0;          // suma de (nivel * valorPorNivel) de los amuletos aditivos
        double factorMultiplicativo = 1.0;  // producto de (valorPorNivel ^ nivel) de los multiplicativos

        if (amuletosPrestigioDisponibles == null)
            return 1.0;

        for (int i = 0; i < amuletosPrestigioDisponibles.Count; i++)
        {
            AmuletoPrestigio amuleto = amuletosPrestigioDisponibles[i];

            if (amuleto == null)
                continue;

            if (amuleto.tipoEfecto != tipoEfecto)
                continue;

            int nivel = ObtenerNivelAmuletoPrestigio(amuleto.id);

            if (nivel <= 0)
                continue;

            if (amuleto.modoEfecto == ModoEfectoAmuleto.Multiplicativo)
                factorMultiplicativo *= Math.Pow(amuleto.valorPorNivel, nivel);
            else
                bonusAditivo += nivel * amuleto.valorPorNivel;
        }

        return Math.Max(1.0, (1.0 + bonusAditivo) * factorMultiplicativo);
    }

        // Factor multiplicador (≥1) de un bonus global del EQUIPO (del equipo del Dios).
    public double ObtenerFactorEquipoGlobal(TipoBonusEquipo tipo)
    {
        if (GestorEquipoDios.Instance == null) return 1.0;
        return 1.0 + GestorEquipoDios.Instance.ObtenerBonusGlobal(tipo);
    }

    // Drop de equipo al derrotar un jefe (cada 10) o superjefe (cada 100).
    private void ProcesarDropJefe(int piso)
    {
        if (!dropsEquipoActivados || GestorEquipoDios.Instance == null) return;

        bool esSuperjefe = piso % 100 == 0;

        if (!esSuperjefe && UnityEngine.Random.value > probDropJefe) return;

        TierEquipo tier = TablaDropsEquipo.RodarTier(piso, esSuperjefe);
        int numSlots = System.Enum.GetValues(typeof(SlotEquipo)).Length;
        SlotEquipo slot = (SlotEquipo)UnityEngine.Random.Range(0, numSlots);

        ItemEquipo item = GeneradorEquipo.GenerarItem(slot, tier, piso);
        GestorEquipoDios.Instance.AnadirAlInventario(item);
        GestorEquipoDios.Instance.NotificarDrop(item);

        Debug.Log($"DROP de equipo: {item.tier} {item.slot} (p.{item.nivelItem})");
    }

    // Suma esquirlas con saturación (lo usa la venta de equipo).
    public void AnadirEsquirlasSagradas(long cantidad)
    {
        if (cantidad <= 0) return;
        if (long.MaxValue - esquirlasSagradas < cantidad) esquirlasSagradas = long.MaxValue;
        else esquirlasSagradas += cantidad;
    }
    public long ObtenerChatarra()
    {
        return chatarra;
    }

    // Suma Chatarra con saturación. La Chatarra se gastará en re-rolear SOLO los bonus del equipo (futuro).
    public void AnadirChatarra(long cantidad)
    {
        if (cantidad <= 0) return;
        if (long.MaxValue - chatarra < cantidad) chatarra = long.MaxValue;
        else chatarra += cantidad;
        RefrescarTextoChatarra();
    }

    // Gasta Chatarra si hay suficiente. Devuelve true si se pudo cobrar.
    public bool GastarChatarra(long cantidad)
    {
        if (cantidad <= 0) return true;
        if (chatarra < cantidad) return false;
        chatarra -= cantidad;
        RefrescarTextoChatarra();
        return true;
    }

    // Refresca el texto de chatarra del panel (si está asignado).
    public void RefrescarTextoChatarra()
    {
        if (textoChatarra != null)
            textoChatarra.text = FormatearNumero(chatarra) + " " + IconosMoneda.Chatarra;
    }

    // ─── Núcleos de Datos (moneda de Investigación) ───────────────────────────
    public long ObtenerNucleos()
    {
        return nucleosDatos;
    }

    // Suma Núcleos con saturación (lo usa la recompensa de la mazmorra de Núcleos).
    public void AnadirNucleos(long cantidad)
    {
        if (cantidad <= 0) return;
        if (long.MaxValue - nucleosDatos < cantidad) nucleosDatos = long.MaxValue;
        else nucleosDatos += cantidad;
        RefrescarTextoNucleos();
    }

    // DEBUG: regala Núcleos para probar el árbol de Investigación sin farmear la mazmorra.
    [ContextMenu("Debug · +1.000.000 Núcleos")]
    public void DebugAnadirNucleos()
    {
        AnadirNucleos(1_000_000);
        GuardarPartida();
        Debug.Log($"[DEBUG] Núcleos de Datos: {nucleosDatos}");
    }

    // Gasta Núcleos si hay suficientes. Devuelve true si se pudo cobrar.
    public bool GastarNucleos(long cantidad)
    {
        if (cantidad <= 0) return true;
        if (nucleosDatos < cantidad) return false;
        nucleosDatos -= cantidad;
        RefrescarTextoNucleos();
        return true;
    }

    // Refresca el texto de Núcleos del panel (si está asignado).
    public void RefrescarTextoNucleos()
    {
        if (textoNucleos != null)
            textoNucleos.text = FormatearNumero(nucleosDatos) + " " + IconosMoneda.Nucleos;
    }

    // ─── Oro (moneda principal) ───────────────────────────────────────────────
    // Suma oro desde fuentes externas (recompensas de atención: popup fugaz, cofres).
    // Refresca el texto de oro y marca guardado pendiente.
    public void AnadirOro(double cantidad)
    {
        if (cantidad <= 0) return;
        oroActual += cantidad;
        if (textoOroComponente != null)
            textoOroComponente.text = FormatearNumero(oroActual) + " " + IconosMoneda.Oro;
        MarcarGuardadoPendiente();
    }

    // Oro que soltaría UN enemigo del piso MÁXIMO desbloqueado (sin Marca ni jefe).
    // Base para escalar recompensas "vale N enemigos" con el progreso del jugador.
    public double OroDeUnEnemigoPisoActual()
    {
        return CalcularOroFinalEnemigo(nivelMaximoDesbloqueado, false, false);
    }

    // ─── Llaves de mazmorra (moneda permanente, POR mazmorra) ─────────────────
    public long ObtenerLlaves(string idMazmorra)
    {
        if (string.IsNullOrEmpty(idMazmorra)) return 0;
        return llavesPorMazmorra.TryGetValue(idMazmorra, out long n) ? n : 0;
    }

    public void AnadirLlaves(string idMazmorra, long cantidad)
    {
        if (cantidad <= 0 || string.IsNullOrEmpty(idMazmorra)) return;
        long actual = ObtenerLlaves(idMazmorra);
        llavesPorMazmorra[idMazmorra] = (long.MaxValue - actual < cantidad)
            ? long.MaxValue
            : actual + cantidad;
        OnLlavesCambiadas?.Invoke();
        MarcarGuardadoPendiente();
    }

    // Gasta llaves de UNA mazmorra si hay suficientes. Devuelve true si se pudo cobrar.
    public bool GastarLlaves(string idMazmorra, long cantidad)
    {
        if (cantidad <= 0) return true;
        long actual = ObtenerLlaves(idMazmorra);
        if (actual < cantidad) return false;
        llavesPorMazmorra[idMazmorra] = actual - cantidad;
        OnLlavesCambiadas?.Invoke();
        MarcarGuardadoPendiente();
        return true;
    }

    // Diccionario runtime ⇄ lista serializable del save.
    private List<LlaveSaveData> ExportarLlaves()
    {
        var lista = new List<LlaveSaveData>();
        foreach (var kv in llavesPorMazmorra)
            if (kv.Value > 0)
                lista.Add(new LlaveSaveData { idMazmorra = kv.Key, cantidad = kv.Value });
        return lista;
    }

    private void ImportarLlaves(List<LlaveSaveData> datos)
    {
        llavesPorMazmorra.Clear();
        if (datos != null)
            foreach (var ll in datos)
                if (ll != null && !string.IsNullOrEmpty(ll.idMazmorra) && ll.cantidad > 0)
                    llavesPorMazmorra[ll.idMazmorra] = ll.cantidad;
        OnLlavesCambiadas?.Invoke();
    }

    // ─── Tickets de Arena (moneda permanente; espejo de las llaves) ───────────
    // Viven dentro de EstadoArena para viajar con su bloque del save (el reset
    // diario de combates NO los toca). Los dan las recompensas de atención; se
    // cobra 1 al Pelear sin combates diarios.
    public long ObtenerTicketsArena()
    {
        return arena != null ? arena.tickets : 0;
    }

    public void AnadirTicketsArena(long cantidad)
    {
        if (cantidad <= 0 || arena == null) return;
        arena.tickets = (long.MaxValue - arena.tickets < cantidad)
            ? long.MaxValue
            : arena.tickets + cantidad;
        OnTicketsArenaCambiados?.Invoke();
        MarcarGuardadoPendiente();
    }

    // Gasta tickets si hay suficientes. Devuelve true si se pudo cobrar.
    public bool GastarTicketsArena(long cantidad)
    {
        if (cantidad <= 0) return true;
        if (arena == null || arena.tickets < cantidad) return false;
        arena.tickets -= cantidad;
        OnTicketsArenaCambiados?.Invoke();
        MarcarGuardadoPendiente();
        return true;
    }

    // ─── Buffs temporales ─────────────────────────────────────────────────────
    // Multiplicador activo de un buff (1.0 si no hay gestor o no está activo).
    public double MultiplicadorBuff(TipoBuff tipo)
    {
        return GestorBuffs.Instance != null ? GestorBuffs.Instance.ObtenerMultiplicador(tipo) : 1.0;
    }

    // Vende un item del equipo por esquirlas.
    // Vende un item del equipo por Chatarra.
    public long VenderItemEquipo(ItemEquipo item)
    {
        if (item == null || GestorEquipoDios.Instance == null) return 0;
        if (GestorEquipoDios.Instance.EstaEquipado(item)) return 0;   // ← no se vende equipado (cubre Anillo1 y Anillo2)
        long precio = TablaDropsEquipo.PrecioVenta(item);
        GestorEquipoDios.Instance.EliminarDeColeccion(item);
        AnadirChatarra(precio);
        GuardarPartida();
        return precio;
    }

    // Venta en lote: suma el precio de todas las piezas, las borra de una sola vez
    // (un único recálculo) y guarda una vez. Ignora nulos y equipadas. Devuelve la
    // chatarra total ganada.
    public long VenderItemsEquipo(IEnumerable<ItemEquipo> items)
    {
        if (items == null || GestorEquipoDios.Instance == null) return 0;

        var aVender = new List<ItemEquipo>();
        long total = 0;
        foreach (ItemEquipo item in items)
        {
            if (item == null) continue;
            if (GestorEquipoDios.Instance.EstaEquipado(item)) continue;
            total += TablaDropsEquipo.PrecioVenta(item);
            aVender.Add(item);
        }

        if (aVender.Count == 0) return 0;

        GestorEquipoDios.Instance.EliminarVariasDeColeccion(aVender);
        AnadirChatarra(total);
        GuardarPartida();
        return total;
    }

    // El equipo cambió: recalcular para que los bonus globales apliquen al momento.
    private void OnEquipoDiosCambiado()
    {
        RecalcularTodo();
        ActualizarInterfaz();
        if (GestorRanking.Instance != null) _ = GestorRanking.Instance.SubirPoder(GestorEquipoDios.Instance.CalcularPoderEquipo());
    }

    // ─── Ranking ───
    public long ObtenerPoderEquipoRanking()
    {
        return GestorEquipoDios.Instance != null ? GestorEquipoDios.Instance.CalcularPoderEquipo() : 0;
    }

    public int ObtenerPisoMaximoRanking()
    {
        return nivelMaximoDesbloqueado;
    }

    public string ObtenerNick()
    {
        return nick;
    }

    // ─── Avatar/personaje elegido por el jugador ─────────────────────────────
    public event System.Action OnAvatarCambiado;

    public string ObtenerAvatarId()
    {
        return avatarSeleccionado;
    }

    // Fija el avatar elegido (lo persiste y avisa a quien escuche).
    public void EstablecerAvatar(string id)
    {
        avatarSeleccionado = id ?? "";
        GuardarPartida();
        OnAvatarCambiado?.Invoke();
    }

    // Fija el nick (lo persiste y lo manda al ranking).
    public async System.Threading.Tasks.Task<bool> EstablecerNick(string nuevoNick)
{
    string limpio = (nuevoNick ?? "").Trim();

    // Validación local (misma regla que UGS: 3-20 caracteres).
    if (limpio.Length < 3 || limpio.Length > 20)
    {
        Debug.LogWarning("[Nick] Debe tener entre 3 y 20 caracteres.");
        return false;
    }

    // Guardamos el nick en local SIEMPRE (no depende de la conexión).
    nick = limpio;
    GuardarPartida();
    OnNickCambiado?.Invoke();

    // Intentamos sincronizar con UGS; si falla, el nick local ya quedó guardado
    // y se reintenta en la próxima subida de score.
    if (GestorRanking.Instance != null)
        await GestorRanking.Instance.EstablecerNick(limpio);

    return true;
}
    // Factor de cooldown (0.5..1.0) para una habilidad concreta, según sus amuletos
    // de reducción de CD. 1.0 = sin reducción; 0.5 = -50% (máximo con tope de 50 niveles).
    public float ObtenerFactorCooldownHabilidad(TipoHabilidadActiva habilidad)
    {
        double reduccion = 0.0;

        if (amuletosPrestigioDisponibles != null)
        {
            for (int i = 0; i < amuletosPrestigioDisponibles.Count; i++)
            {
                AmuletoPrestigio amuleto = amuletosPrestigioDisponibles[i];
                if (amuleto == null) continue;
                if (amuleto.tipoEfecto != TipoEfectoAmuletoPrestigio.ReduccionCooldownHabilidades) continue;
                if (amuleto.habilidadObjetivo != habilidad) continue;

                int nivel = ObtenerNivelAmuletoPrestigio(amuleto.id);
                if (nivel <= 0) continue;

                reduccion += nivel * amuleto.valorPorNivel; // aditivo: 0.01 = 1% por nivel
            }
        }

        // Suma la reducción de CD del árbol de Investigación (Habilidades), filtrada
        // por la habilidad concreta.
        if (GestorInvestigacion.Instance != null)
        {
            reduccion += GestorInvestigacion.Instance.ObtenerReduccion(
                TipoEfectoInvestigacion.ReduccionCooldownHabilidades, habilidad, filtrarHabilidad: true);
        }

        reduccion = Math.Min(reduccion, 0.9); // seguridad: nunca reducir más del 90%
        return (float)(1.0 - reduccion);
    }

    // Suma de reducción aditiva (nivel * valorPorNivel) de los amuletos de un tipo reductor.
    private double ObtenerReduccionAmuletos(TipoEfectoAmuletoPrestigio tipo)
    {
        double reduccion = 0.0;

        if (amuletosPrestigioDisponibles != null)
        {
            for (int i = 0; i < amuletosPrestigioDisponibles.Count; i++)
            {
                AmuletoPrestigio amuleto = amuletosPrestigioDisponibles[i];
                if (amuleto == null) continue;
                if (amuleto.tipoEfecto != tipo) continue;

                int nivel = ObtenerNivelAmuletoPrestigio(amuleto.id);
                if (nivel <= 0) continue;

                reduccion += nivel * amuleto.valorPorNivel;
            }
        }

        return reduccion;
    }

    // Reducción aditiva acumulada de un efecto del árbol de Investigación (0 si no hay gestor).
    private double ObtenerReduccionInvestigacion(TipoEfectoInvestigacion tipo)
    {
        return GestorInvestigacion.Instance != null
            ? GestorInvestigacion.Instance.ObtenerReduccion(tipo)
            : 0.0;
    }

    // Factor de vida máxima de jefes por AMULETOS (cap -90%). La Investigación va aparte.
    public double ObtenerFactorVidaJefe()
    {
        double reduccion = Math.Min(
            ObtenerReduccionAmuletos(TipoEfectoAmuletoPrestigio.ReduccionVidaMaximaJefe), 0.9);
        return 1.0 - reduccion;
    }

    // Factor multiplicativo SEPARADO de la Investigación (1.0..0.5). Se aplica ENCIMA
    // del amuleto: vida = base * factorAmuleto * factorInvestigacion. Cap propio -50%.
    public double ObtenerFactorVidaJefeInvestigacion()
    {
        double reduccion = Math.Min(
            ObtenerReduccionInvestigacion(TipoEfectoInvestigacion.ReduccionVidaJefe), 0.5);
        return 1.0 - reduccion;
    }

    // Factor de coste de héroes (0.01..1.0). Máx -99% con tope de 99 niveles.
    public double ObtenerFactorCosteHeroes()
    {
        double reduccion = Math.Min(
            ObtenerReduccionAmuletos(TipoEfectoAmuletoPrestigio.ReduccionCosteHeroes)
            + ObtenerReduccionInvestigacion(TipoEfectoInvestigacion.ReduccionCosteHeroes), 0.99);
        return 1.0 - reduccion;
    }
    public double ObtenerMultiplicadorDpcAmuletosPrestigio()
    {
        return ObtenerMultiplicadorAmuletosPrestigio(TipoEfectoAmuletoPrestigio.MultiplicadorDPC);
    }

    public double ObtenerMultiplicadorDpsAmuletosPrestigio()
    {
        return ObtenerMultiplicadorAmuletosPrestigio(TipoEfectoAmuletoPrestigio.MultiplicadorDPS);
    }

    public double ObtenerMultiplicadorOroAmuletosPrestigio()
    {
        return ObtenerMultiplicadorAmuletosPrestigio(TipoEfectoAmuletoPrestigio.MultiplicadorOro);
    }

    // ─── Efectos de Investigación (factores que aplican a la run) ──────────────
    // Combina el árbol Global (DPS) y el de Héroe (DPS de héroes) sobre el DPS pasivo.
    public double ObtenerMultiplicadorDpsInvestigacion()
    {
        if (GestorInvestigacion.Instance == null) return 1.0;
        return GestorInvestigacion.Instance.ObtenerFactor(TipoEfectoInvestigacion.MultiplicadorDpsGlobal)
             * GestorInvestigacion.Instance.ObtenerFactor(TipoEfectoInvestigacion.MultiplicadorDpsHeroes);
    }

    public double ObtenerMultiplicadorDpcInvestigacion()
    {
        if (GestorInvestigacion.Instance == null) return 1.0;
        return GestorInvestigacion.Instance.ObtenerFactor(TipoEfectoInvestigacion.MultiplicadorDpcGlobal);
    }

    public double ObtenerMultiplicadorOroInvestigacion()
    {
        if (GestorInvestigacion.Instance == null) return 1.0;
        return GestorInvestigacion.Instance.ObtenerFactor(TipoEfectoInvestigacion.MultiplicadorOroGlobal);
    }

    public bool AmuletoPrestigioEstaAlMaximo(string idAmuleto)
    {
        AmuletoPrestigio definicion = ObtenerAmuletoPrestigioPorId(idAmuleto);

        if (definicion == null)
            return true;

        if (definicion.sinTope)
            return false;

        int nivelActual = ObtenerNivelAmuletoPrestigio(idAmuleto);

        return nivelActual >= definicion.nivelMaximo;
    }

    public long CalcularCosteSiguienteNivelAmuletoPrestigio(string idAmuleto)
    {
        AmuletoPrestigio definicion = ObtenerAmuletoPrestigioPorId(idAmuleto);

        if (definicion == null)
            return long.MaxValue;

        int nivelActual = ObtenerNivelAmuletoPrestigio(idAmuleto);

        if (!definicion.sinTope && nivelActual >= definicion.nivelMaximo)
            return long.MaxValue;

        long costeBaseSeguro = Math.Max(1, definicion.costeBase);

        double costeCalculado;

        if (definicion.modoCoste == ModoCosteAmuleto.Polinomico)
        {
            double exponenteSeguro = Math.Max(0.1, definicion.exponenteCoste);
            // Coste del siguiente nivel = costeBase * (nivelActual + 1) ^ exponente
            costeCalculado = costeBaseSeguro * Math.Pow(nivelActual + 1, exponenteSeguro);
        }
        else
        {
            double factorSeguro = Math.Max(1.01, definicion.factorCoste);
            costeCalculado = costeBaseSeguro * Math.Pow(factorSeguro, nivelActual);
        }

        if (double.IsNaN(costeCalculado) || costeCalculado <= 0)
            return costeBaseSeguro;

        if (double.IsInfinity(costeCalculado) || costeCalculado >= long.MaxValue)
            return long.MaxValue;

        return Math.Max(1, (long)Math.Ceiling(costeCalculado));
    }

    public bool PuedeComprarNivelAmuletoPrestigio(string idAmuleto)
    {
        AmuletoPrestigio definicion = ObtenerAmuletoPrestigioPorId(idAmuleto);

        if (definicion == null)
            return false;

        if (AmuletoPrestigioEstaAlMaximo(idAmuleto))
            return false;

        long coste = CalcularCosteSiguienteNivelAmuletoPrestigio(idAmuleto);

        if (coste <= 0 || coste == long.MaxValue)
            return false;

        return esquirlasSagradas >= coste;
    }

    public bool ComprarNivelAmuletoPrestigio(string idAmuleto)
    {
        AmuletoPrestigio definicion = ObtenerAmuletoPrestigioPorId(idAmuleto);

        if (definicion == null)
        {
            Debug.LogWarning($"No existe ningún Amuleto de Prestigio con id '{idAmuleto}'.");
            return false;
        }

        if (AmuletoPrestigioEstaAlMaximo(idAmuleto))
        {
            Debug.LogWarning($"El amuleto '{definicion.nombre}' ya está al nivel máximo.");
            return false;
        }

        long coste = CalcularCosteSiguienteNivelAmuletoPrestigio(idAmuleto);

        if (esquirlasSagradas < coste)
        {
            Debug.LogWarning(
                $"No tienes suficientes Esquirlas Sagradas para comprar '{definicion.nombre}'. " +
                $"Coste: {coste}, disponibles: {esquirlasSagradas}."
            );

            return false;
        }

        AmuletoPrestigioSaveData amuletoGuardado = ObtenerOCrearAmuletoPrestigioGuardado(idAmuleto);

        esquirlasSagradas -= coste;
        amuletoGuardado.nivel++;

        CalcularDañoBanda();
        ActualizarInterfaz();

        GuardarPartida();

        Debug.Log(
            $"Amuleto comprado: {definicion.nombre} | " +
            $"Nuevo nivel: {amuletoGuardado.nivel}/{definicion.nivelMaximo} | " +
            $"Coste pagado: {coste} | " +
            $"Esquirlas restantes: {esquirlasSagradas}"
        );

        return true;
    }

    public bool PuedeEjecutarPurgaSagrada()
    {
        return CalcularEsquirlasGanadasPorPurga() > 0;
    }


    private void ReiniciarMultiplicadoresMejoras()
    {
        multiplicadorClickGlobal = 1;
        multiplicadorDpsGlobal = 1;
        multiplicadorOroGlobal = 1;
        multiplicadorGananciasOfflineMejoras = 1;

        bonusHorasMaximasOffline = 0;

        probabilidadCriticoClickActual = probabilidadCriticoClickBase;
        multiplicadorCriticoClickActual = multiplicadorCriticoClickBase;

        autoClicksPorSegundo = 0;
        porcentajeDpsGlobalAlClick = 0;
    }

    private void AplicarMejorasGlobalesCompradas()
    {
        for (int i = 0; i < listaHeroes.Count; i++)
        {
            Heroe heroe = listaHeroes[i];

            for (int j = 0; j < heroe.listaMejoras.Count; j++)
            {
                Mejora mejora = heroe.listaMejoras[j];

                if (!mejora.comprada)
                    continue;

                double valor = mejora.valorEfecto;

                switch (mejora.tipoMejora)
                {
                    case TipoMejora.MultiplicadorDañoPropio:
                        // Este tipo ya lo aplica cada héroe en ObtenerDañoActual().
                        break;

                    case TipoMejora.MultiplicadorClickGlobal:
                        multiplicadorClickGlobal *= valor;
                        break;

                    case TipoMejora.MultiplicadorDpsGlobal:
                        multiplicadorDpsGlobal *= valor;
                        break;

                    case TipoMejora.MultiplicadorOroGlobal:
                        multiplicadorOroGlobal *= valor;
                        break;

                    case TipoMejora.MultiplicadorGananciasOffline:
                        multiplicadorGananciasOfflineMejoras *= valor;
                        break;

                    case TipoMejora.AumentoTiempoMaximoOffline:
                        // Valor en horas. Ejemplo: 4 = +4 horas.
                        bonusHorasMaximasOffline += valor;
                        break;

                    case TipoMejora.BonusProbabilidadCriticoClick:
                        // Valor decimal. Ejemplo: 0.05 = +5%.
                        probabilidadCriticoClickActual += valor;
                        break;

                    case TipoMejora.BonusDañoCriticoClick:
                        // Valor aditivo. Ejemplo: 0.5 convierte x2 en x2.5.
                        multiplicadorCriticoClickActual += valor;
                        break;

                    case TipoMejora.AutoClickPasivo:
                        // Valor en clics por segundo. Ejemplo: 1 = 1 autoclick/s.
                        autoClicksPorSegundo += valor;
                        break;

                    case TipoMejora.BonusClickPorcentajeDpsGlobal:
                        // Valor decimal. Ejemplo: 0.05 = el clic gana 5% del DPS global.
                        porcentajeDpsGlobalAlClick += valor;
                        break;
                        case TipoMejora.DesbloquearHabilidadActiva:
                        // No modifica estadísticas directamente.
                        // El desbloqueo lo consulta ActiveSkillManager mediante HabilidadActivaDesbloqueada().
                        break;
                }
            }
        }

        // ── Aportación del árbol de Investigación "La Red" (campaña/clic) ──
        // Suman a los acumuladores; los clamps de abajo acotan los rangos.
        punksParaJefeActual = PUNKS_PARA_JEFE;
        if (GestorInvestigacion.Instance != null)
        {
            probabilidadCriticoClickActual += GestorInvestigacion.Instance.ObtenerReduccion(TipoEfectoInvestigacion.ProbCriticoClic);
            multiplicadorCriticoClickActual += GestorInvestigacion.Instance.ObtenerReduccion(TipoEfectoInvestigacion.DanoCriticoClic);
            autoClicksPorSegundo += GestorInvestigacion.Instance.ObtenerReduccion(TipoEfectoInvestigacion.AutoClickPasivo);
            porcentajeDpsGlobalAlClick += GestorInvestigacion.Instance.ObtenerReduccion(TipoEfectoInvestigacion.ClicPorcentajeDpsPasivo);
            bonusHorasMaximasOffline += GestorInvestigacion.Instance.ObtenerReduccion(TipoEfectoInvestigacion.HorasOfflineExtra);

            // Ganancia offline: factor multiplicativo del árbol (1 + Σ niveles·valor).
            multiplicadorGananciasOfflineMejoras *= GestorInvestigacion.Instance.ObtenerFactor(TipoEfectoInvestigacion.MultiplicadorGananciaOffline);

            // Enemigos por oleada: baja desde PUNKS_PARA_JEFE, con suelo en 2.
            int reduccionPunks = (int)System.Math.Round(GestorInvestigacion.Instance.ObtenerReduccion(TipoEfectoInvestigacion.ReduccionPunksParaJefe));
            punksParaJefeActual = Mathf.Max(2, PUNKS_PARA_JEFE - reduccionPunks);
        }

        probabilidadCriticoClickActual = Mathf.Clamp01((float)probabilidadCriticoClickActual);
        multiplicadorCriticoClickActual = System.Math.Max(1.0, multiplicadorCriticoClickActual);
        autoClicksPorSegundo = System.Math.Max(0.0, autoClicksPorSegundo);
        porcentajeDpsGlobalAlClick = System.Math.Max(0.0, porcentajeDpsGlobalAlClick);
        bonusHorasMaximasOffline = System.Math.Max(0.0, bonusHorasMaximasOffline);
    }

    private void CalcularDañoBanda()
    {
        ReiniciarMultiplicadoresMejoras();
        AplicarMejorasGlobalesCompradas();

        // Héroe 0: daño de clic.
        double dañoHeroeClick = 0;

        if (listaHeroes.Count > 0 && listaHeroes[0].nivel > 0)
        {
            dañoHeroeClick = listaHeroes[0].ObtenerDañoActual();
        }

        // Héroes 1 en adelante: DPS pasivo real.
        double dañoPasivoSuma = 0;

        for (int i = 1; i < listaHeroes.Count; i++)
        {
            dañoPasivoSuma += listaHeroes[i].ObtenerDañoActual();
        }

        double multiplicadorDpsPrestigio = ObtenerMultiplicadorDpsAmuletosPrestigio();

        dpsPasivoHeroes = dañoPasivoSuma * multiplicadorDpsGlobal * multiplicadorDpsPrestigio
                          * ObtenerMultiplicadorDpsInvestigacion();

        // El clic gana una parte del DPS pasivo.
        // Importante: usamos dpsPasivoHeroes, no dañoPorSegundoTotal, para evitar bucles con autoclick.
        double bonusClickPorDps = dpsPasivoHeroes * porcentajeDpsGlobalAlClick;

        // Daño final del clic.
        double multiplicadorDpcPrestigio = ObtenerMultiplicadorDpcAmuletosPrestigio();

        double multiplicadoresClic = multiplicadorClickGlobal *
                    multiplicadorDpcPrestigio *
                    ObtenerMultiplicadorDpcInvestigacion();

        // Partimos el clic en dos trozos: la parte fija y la parte proporcional al
        // DPS pasivo. Así los buffs temporales de DPS (Sobrecarga Heroica) pueden
        // afectar SOLO al trozo que viene del DPS, sin recachear cada frame.
        double dañoClickSliceBase = (1 + dañoHeroeClick) * multiplicadoresClic;
        dañoClickSliceDps = bonusClickPorDps * multiplicadoresClic;

        dañoPorClick = dañoClickSliceBase + dañoClickSliceDps;

        // El autoclick ya no se convierte en DPS.
        // Ahora ejecuta clicks reales desde ActualizarAutoclicker().
        dañoPorSegundoTotal = dpsPasivoHeroes;
    }

    public void ComprarHeroe(int indiceHeroe)
    {
        if (indiceHeroe < 0 || indiceHeroe >= listaHeroes.Count) return;

        Heroe heroeAComprar = listaHeroes[indiceHeroe];

        int cantidad = ResolverCantidadCompra(indiceHeroe);
        if (cantidad <= 0) return;

        double coste = heroeAComprar.ObtenerCosteParaNiveles(cantidad) * ObtenerFactorCosteHeroes();

        // En cantidades fijas (x10/x25/x100) exigimos poder pagar el lote completo;
        // si no llega, no se compra nada. El modo MAX ya viene acotado por el oro.
        if (coste > oroActual) return;

        oroActual -= coste;
        heroeAComprar.nivel += cantidad;

        ComprobarDesbloqueos();
        RecalcularTodo();
        ActualizarTodasLasFilasHeroes();

        GuardarPartida();
    }

    // Resuelve el modo actual a un número concreto de niveles para ESTE héroe.
    // En MAX devuelve cuántos puede pagar ahora mismo; en fijo devuelve la cantidad.
    public int ResolverCantidadCompra(int indiceHeroe)
    {
        if (indiceHeroe < 0 || indiceHeroe >= listaHeroes.Count) return 0;

        if (cantidadCompraSeleccionada == MODO_COMPRA_MAX)
    return listaHeroes[indiceHeroe].ObtenerMaxNivelesComprables(oroActual / ObtenerFactorCosteHeroes());

        return cantidadCompraSeleccionada;
    }

    public double ObtenerCosteCompra(int indiceHeroe, int cantidad)
    {
        if (indiceHeroe < 0 || indiceHeroe >= listaHeroes.Count) return 0;
        return listaHeroes[indiceHeroe].ObtenerCosteParaNiveles(cantidad) * ObtenerFactorCosteHeroes();
    }

    public bool PuedeComprarHeroe(int indiceHeroe)
    {
        int cantidad = ResolverCantidadCompra(indiceHeroe);
        if (cantidad <= 0) return false;
        return ObtenerCosteCompra(indiceHeroe, cantidad) <= oroActual;
    }

    public void EstablecerCantidadCompra(int cantidad)
    {
        cantidadCompraSeleccionada = cantidad;
        ActualizarTodasLasFilasHeroes();
    }

    public void ComprarMejora(int indiceHeroe, int indiceMejora)
    {
        if (!PuedeComprarMejora(indiceHeroe, indiceMejora))
            return;

        Heroe heroe = listaHeroes[indiceHeroe];
        Mejora mejora = heroe.listaMejoras[indiceMejora];

        oroActual -= mejora.coste;
        mejora.comprada = true;

        RecalcularTodo();
        ActualizarTodasLasFilasHeroes();
        BuscarActiveSkillManagerSiHaceFalta();
        if (activeSkillManager != null)
            activeSkillManager.RefrescarUI();

        GuardarPartida();
    }
    // Compra de un toque todas las mejoras disponibles de todos los héroes
    // (respeta cadena, nivel requerido y oro). Recalcula y guarda una sola vez.
    public void ComprarTodasLasMejorasDisponibles()
    {
        if (listaHeroes == null) return;

        bool algunaComprada = false;

        for (int h = 0; h < listaHeroes.Count; h++)
        {
            Heroe heroe = listaHeroes[h];
            if (heroe == null) continue;

            // Compra la cadena de mejoras pendientes de este héroe mientras pueda.
            while (true)
            {
                int siguiente = heroe.ObtenerMejorasCompradas(); // índice de la próxima pendiente

                if (!PuedeComprarMejora(h, siguiente))
                    break;

                Mejora mejora = heroe.listaMejoras[siguiente];
                oroActual -= mejora.coste;
                mejora.comprada = true;
                algunaComprada = true;
            }
        }

        if (algunaComprada)
        {
            RecalcularTodo();
            ActualizarTodasLasFilasHeroes();
            BuscarActiveSkillManagerSiHaceFalta();
            if (activeSkillManager != null)
                activeSkillManager.RefrescarUI();
            ActualizarInterfaz();
            GuardarPartida();
        }
    }
    // True si hay al menos una mejora comprable ahora mismo: es justo lo que
    // compraría el botón "Comprar Habilidades" (ComprarTodasLasMejorasDisponibles).
    // Sirve para activar/desactivar ese botón.
    public bool HayHabilidadesParaComprar()
    {
        if (listaHeroes == null) return false;

        for (int h = 0; h < listaHeroes.Count; h++)
        {
            Heroe heroe = listaHeroes[h];
            if (heroe == null) continue;

            // La siguiente mejora pendiente de este héroe (la que compraría el botón).
            int siguiente = heroe.ObtenerMejorasCompradas();

            if (PuedeComprarMejora(h, siguiente))
                return true;
        }

        return false;
    }
    private void ActualizarInterfaz()
    {
        // El fondo solo se reaplica cuando cambia el piso (no cada frame).
        if (ThemeManager.Instance != null && nivelActual != ultimoNivelTemaAplicado)
        {
            ThemeManager.Instance.ApplyThemeForZone(nivelActual);
            ultimoNivelTemaAplicado = nivelActual;
        }
        // 1. Formateamos el oro actual
        if (textoOroComponente != null) 
            textoOroComponente.text = FormatearNumero(oroActual) + " " + IconosMoneda.Oro;

        // 2. Vida del punk (delegado en el método ligero, fuente única).
        ActualizarBarraVida();

        // Texto del PISO (izquierda) - siempre el mismo formato
        if (textoNivelProgreso != null)
        {
            if (esNivelDeJefe || EstaFarmeandoPisoCompletado())
            {
                textoNivelProgreso.text = $"Piso {nivelActual}/{nivelMaximoDesbloqueado}";
            }
            else
            {
                textoNivelProgreso.text =
                    $"Piso {nivelActual}/{nivelMaximoDesbloqueado} ({punksDerrotados}/{punksParaJefeActual})";
            }
        }

        // Texto del ESTADO (derecha) - cambia según la situación
        // Texto del ESTADO (derecha)
        if (textoEstadoPiso != null)
        {
            if (esNivelDeJefe)
            {
                textoEstadoPiso.text = "<color=#FF6B6B>¡CIBER-JEFE!</color>";
            }
            else if (EstaFarmeandoPisoCompletado())
            {
                // Estás en un piso anterior al máximo
                if (avanceAutomatico)
                    textoEstadoPiso.text = "<color=#00FFAA>AUTO AVANCE</color>";
                else
                    textoEstadoPiso.text = "<color=#FFD700>FARMEANDO</color>";
            }
            else
            {
                // Estás en el último piso desbloqueado (avanzando)
                if (avanceAutomatico)
                    textoEstadoPiso.text = "<color=#00FFAA>AVANZANDO</color>";
                else
                    textoEstadoPiso.text = "<color=#FFD700>FARMEANDO</color>";
            }
        }

        // Mostrar/ocultar el panel del temporizador según sea jefe
        if (panelTemporizador != null)
        {
            panelTemporizador.SetActive(esNivelDeJefe);
        }

        if (textoChatarra != null)
            textoChatarra.text = FormatearNumero(chatarra) + " " + IconosMoneda.Chatarra;

        RefrescarTextoNucleos();

        ActualizarUIControlPisos();
    }

    // Refresco ligero: solo barra + texto de vida. Se llama cada frame en combate.
    private void ActualizarBarraVida()
    {
        if (textoVidaEnemigo != null)
            textoVidaEnemigo.text = $"{FormatearNumero(enemigoVidaActual)} / {FormatearNumero(enemigoVidaMaxima)}";

        ActualizarSliderVida();
    }

    // Solo el slider (sin reconstruir cadenas): se llama cada frame en combate.
    private void ActualizarSliderVida()
    {
        if (sliderVidaEnemigo != null)
        {
            double ratio = enemigoVidaMaxima > 0 ? enemigoVidaActual / enemigoVidaMaxima : 0.0;
            sliderVidaEnemigo.value = (float)System.Math.Clamp(ratio, 0.0, 1.0);
        }
    }

    private void RefrescarColoresMejoras()
    {
        for (int i = 0; i < listaUIHeroes.Count; i++)
        {
            if (listaUIHeroes[i] != null && listaUIHeroes[i].gameObject.activeInHierarchy)
            {
                listaUIHeroes[i].ActualizarUICompleta();
            }
        }
    }

    private int ultimaDecimaJefeMostrada = int.MinValue;

    private void ActualizarTextoTemporizador()
    {
        if (textoTemporizador == null) return;

        // El texto solo muestra una décima (F1): reconstruimos la cadena únicamente
        // cuando cambia ese valor, no en cada frame del combate de jefe.
        int decima = Mathf.RoundToInt(tiempoJefeRestante * 10f);
        if (decima == ultimaDecimaJefeMostrada) return;
        ultimaDecimaJefeMostrada = decima;

        textoTemporizador.text = $"Tiempo: <color=#FF3333>{tiempoJefeRestante:F1}s</color>";
    }

    private void ComprobarDesbloqueos()
    {
        for (int i = 0; i < listaHeroes.Count - 1; i++)
        {
            if (listaHeroes[i].nivel >= 1)
            {
                int siguienteHeroe = i + 1;
                if (listaHeroes[siguienteHeroe].desbloqueado == false)
                {
                    listaHeroes[siguienteHeroe].desbloqueado = true;
                    listaUIHeroes[siguienteHeroe].ActualizarVisibilidad();
                }
            }
        }
    }
    // Esta función recibe cualquier número (double) y decide cómo pintarlo
    public string FormatearNumero(double numero)
    {
        if (double.IsNaN(numero))
            return "0";

        if (double.IsInfinity(numero))
            return "∞";

        bool esNegativo = numero < 0;
        double valor = Math.Abs(numero);

        // Números muy pequeños
        if (valor < 1)
        {
            if (valor == 0)
                return "0";

            return (esNegativo ? "-" : "") + valor.ToString("0.##");
        }

        // Números pequeños: sin sufijo
        if (valor < 1000)
        {
            string formatoPequeño;

            if (valor < 10)
                formatoPequeño = "0.##";
            else if (valor < 100)
                formatoPequeño = "0.#";
            else
                formatoPequeño = "0";

            return (esNegativo ? "-" : "") + valor.ToString(formatoPequeño);
        }

        /*
        * Sufijos:
        * K  = miles
        * M  = millones
        * B  = billones estilo anglosajón
        * T  = trillones estilo anglosajón
        * Qa = quadrillion
        * Qi = quintillion
        * Sx = sextillion
        * Sp = septillion
        * Oc = octillion
        * No = nonillion
        * Dc = decillion
        *
        * A partir de 1e36 pasamos a notación científica.
        */
        if (valor >= 1e36)
        {
            return (esNegativo ? "-" : "") + valor.ToString("0.##E+0");
        }

        string[] sufijos =
        {
            "",   // 10^0
            "K",  // 10^3
            "M",  // 10^6
            "B",  // 10^9
            "T",  // 10^12
            "Qa", // 10^15
            "Qi", // 10^18
            "Sx", // 10^21
            "Sp", // 10^24
            "Oc", // 10^27
            "No", // 10^30
            "Dc"  // 10^33
        };

        int indiceSufijo = 0;

        while (valor >= 1000 && indiceSufijo < sufijos.Length - 1)
        {
            valor /= 1000;
            indiceSufijo++;
        }

        string formato;

        if (valor < 10)
            formato = "0.##";
        else if (valor < 100)
            formato = "0.#";
        else
            formato = "0";

        return (esNegativo ? "-" : "") + valor.ToString(formato) + sufijos[indiceSufijo];
    }
    private System.Collections.IEnumerator CorrutinaTembleque()
    {
    if (imagenEnemigo != null)
    {
        // Guardamos la posición original en el primer clic para que no se desfase si spameas rápido
        if (!posicionGuardada)
        {
            posicionOriginalBicho = imagenEnemigo.transform.localPosition;
            posicionGuardada = true;
        }

        float duracion = 0.1f;   // Lo que dura el meneo (una décima de segundo)
        float fuerza = 20f;      // Intensidad del tembleque en píxeles
        float tiempoPasado = 0f;

        while (tiempoPasado < duracion)
        {
            // Generamos un desvío aleatorio en X e Y
            float offsetX = UnityEngine.Random.Range(-fuerza, fuerza);
            float offsetY = UnityEngine.Random.Range(-fuerza, fuerza);

            imagenEnemigo.transform.localPosition = new Vector3(
                posicionOriginalBicho.x + offsetX, 
                posicionOriginalBicho.y + offsetY, 
                posicionOriginalBicho.z
            );

            tiempoPasado += Time.deltaTime;
            yield return null; // Espera al siguiente frame
        }

        // Nos aseguramos de dejarlo clavado en su centro original al terminar
        imagenEnemigo.transform.localPosition = posicionOriginalBicho;
        }
    }
    private void ComprobarTipoDePiso(int pisoActual)
{
    // 1. ¿Es un piso de Súper Boss de fin de centuria? (100, 200, 300...)
    if (pisoActual % 100 == 0)
    {
        CambiarFaccionDeEnemigos("SuperBosses/SuperBoss_" + pisoActual);
        Debug.Log($"¡ALERTA MÁXIMA! Súper Jefe en el piso {pisoActual}");
    }
    else
    {
        // 2. Calculamos la Zona actual con el truco matemático
        int zonaActual = ((pisoActual - 1) / 100) + 1;

        // 3. ¿Es un piso de Boss de zona intermedio? (10, 20... 110, 120...)
        if (pisoActual % 10 == 0)
        {
            CambiarFaccionDeEnemigos("Zona_" + zonaActual + "/Bosses");
            Debug.Log($"Jefe de sector en el piso {pisoActual} (Zona {zonaActual})");
        }
        // 4. Si no, es un masilla común y corriente de esa zona
        else
        {
            CambiarFaccionDeEnemigos("Zona_" + zonaActual + "/Normales");
        }
    }
}

    private void CambiarFaccionDeEnemigos(string nombreCarpeta)
    {
        // Vaciamos los enemigos de la zona anterior
        if (spritesPunksNormales != null)
        {
            spritesPunksNormales.Clear();
        }

        // Cargamos los nuevos Sprites desde Assets/Resources/Enemigos/[nombreCarpeta]
        Sprite[] spritesCargados = Resources.LoadAll<Sprite>("Enemigos/" + nombreCarpeta);
        
        // Los metemos en la lista que usa tu función GenerarEnemigo()
        spritesPunksNormales = new List<Sprite>(spritesCargados);
    }
    public void CrearTextoDaño(double cantidadDaño, bool esCritico = false)
    {
        if (prefabTextoDaño == null || contenedorTextoDaño == null) return;

        // 1. Obtenemos un texto flotante del pool (reutilizado o nuevo).
        TextoFlotante scriptTexto = ObtenerTextoFlotante();
        if (scriptTexto == null) return;

        Transform t = scriptTexto.transform;

        // 🔥 FIJAR ESCALA: evita que Unity lo haga invisible o gigante.
        t.localScale = Vector3.one;

        // 2. Posición ligeramente aleatoria.
        float offsetX = UnityEngine.Random.Range(-80f, 80f);
        float offsetY = UnityEngine.Random.Range(-80f, 80f);
        t.localPosition = new Vector3(offsetX, offsetY, 0);

        // 3. Lo activamos (si venía reciclado/inactivo) antes de inicializar.
        if (!scriptTexto.gameObject.activeSelf)
            scriptTexto.gameObject.SetActive(true);

        // 4. Número y color.
        string textoFinal = "-" + FormatearNumero(cantidadDaño);
        Color colorElegido = esCritico ? Color.yellow : new Color(1f, 0.4f, 0f);
        scriptTexto.Inicializar(textoFinal, colorElegido);
    }

    // Devuelve un texto flotante libre del pool, o crea uno nuevo hasta el tope;
    // si se alcanza el tope, recicla el más antiguo (round-robin).
    private TextoFlotante ObtenerTextoFlotante()
    {
        // 1. Reutilizar uno inactivo.
        for (int i = 0; i < poolTextosFlotantes.Count; i++)
        {
            TextoFlotante t = poolTextosFlotantes[i];
            if (t != null && !t.gameObject.activeSelf)
                return t;
        }

        // 2. Crear uno nuevo si no llegamos al tope.
        if (poolTextosFlotantes.Count < MAX_TEXTOS_FLOTANTES)
        {
            GameObject go = Instantiate(prefabTextoDaño, contenedorTextoDaño);
            TextoFlotante nuevo = go.GetComponent<TextoFlotante>();
            if (nuevo != null) poolTextosFlotantes.Add(nuevo);
            return nuevo;
        }

        // 3. Tope alcanzado: reciclar el más antiguo.
        if (poolTextosFlotantes.Count == 0) return null;
        indiceReciclajeTexto %= poolTextosFlotantes.Count;
        TextoFlotante reciclado = poolTextosFlotantes[indiceReciclajeTexto];
        indiceReciclajeTexto = (indiceReciclajeTexto + 1) % poolTextosFlotantes.Count;
        return reciclado;
    }
    private void PrepararEstadoInicialHeroes()
    {
        if (listaHeroes == null || listaHeroes.Count == 0) return;

        listaHeroes[0].desbloqueado = true;

        for (int i = 1; i < listaHeroes.Count; i++)
        {
            listaHeroes[i].desbloqueado = false;
        }
    }

    private void AplicarSaveData(SaveData data)
    {
       

        if (data == null) return;

        playerId = string.IsNullOrEmpty(data.playerId)
            ? Guid.NewGuid().ToString()
            : data.playerId;

        nick = data.nick ?? "";
        avatarSeleccionado = data.avatarSeleccionado ?? "";
        // Datos permanentes de prestigio.
        // Estos datos sobreviven a la futura Purga Sagrada.
        esquirlasSagradas = Math.Max(0, data.esquirlasSagradas);
        totalPurgasRealizadas = Mathf.Max(0, data.totalPurgasRealizadas);
        primeraPurgaRealizada = data.primeraPurgaRealizada;
        
        chatarra = Math.Max(0, data.chatarra);

        // Núcleos de Datos (sobreviven a la Purga). Retrocompatible: save antiguo = 0.
        nucleosDatos = Math.Max(0, data.nucleosDatos);

        // Investigación: niveles por nodo (sobrevive a la Purga). Vía estática que
        // ALMACENA el estado si el singleton aún no existe al cargar (igual que el
        // equipo) → no se descarta en silencio por timing de arranque y queda
        // marcado como autoritativo (EstadoCargado). Retrocompatible: save antiguo
        // trae la lista vacía → todos los nodos a nivel 0.
        GestorInvestigacion.AplicarEstadoCargado(data.investigacion);

        // Cofres de sesión activa: vía estática que ALMACENA el estado si el singleton
        // aún no existe al cargar (se genera después en Start) → así no se pierde el
        // progreso del día. Retrocompatible: save antiguo trae la etapa 0.
        GestorCofresActivos.AplicarEstadoCargado(data.cofres);

        // Llaves de mazmorra (moneda permanente, por mazmorra) y buffs activos.
        ImportarLlaves(data.llavesMazmorra);
        GestorBuffs.AplicarEstadoCargado(data.buffs);

        // Progreso de Mazmorras. Retrocompatible: un save antiguo trae la lista
        // vacía y los estados se crean al vuelo al entrar (nivel 0 / 3 intentos).
        mazmorras = data.mazmorras != null
            ? new List<EstadoMazmorra>(data.mazmorras)
            : new List<EstadoMazmorra>();

        // Estado de Arena (retrocompatible: save antiguo → 5 combates por defecto).
        arena = data.arena ?? new EstadoArena();
        OnTicketsArenaCambiados?.Invoke(); // por si la Arena está abierta al cargar

        amuletosPrestigioGuardados.Clear();

        if (data.amuletosPrestigio != null)
        {
            for (int i = 0; i < data.amuletosPrestigio.Count; i++)
            {
                AmuletoPrestigioSaveData amuletoGuardado = data.amuletosPrestigio[i];

                if (amuletoGuardado == null)
                    continue;

                if (string.IsNullOrWhiteSpace(amuletoGuardado.idAmuleto))
                    continue;

                amuletosPrestigioGuardados.Add(new AmuletoPrestigioSaveData
                {
                    idAmuleto = amuletoGuardado.idAmuleto,
                    nivel = Mathf.Max(0, amuletoGuardado.nivel)
                });
            }
        }
        // Equipamiento del héroe-dios (un solo loadout).
        // Vía estática que ALMACENA el estado si el singleton aún no existe (timing
        // de arranque) en lugar de descartarlo en silencio → garantiza que el equipo
        // SÍ acaba cargado en memoria y marcado como autoritativo (EstadoCargado).
        if (LogEquipo)
            Debug.Log($"[EquipoDebug] AplicarSaveData  invEntrante={(data.equipoInventario?.Count ?? 0)}  eqEntrante={(data.equipoEquipado?.Count ?? 0)}  Instance={(GestorEquipoDios.Instance != null)}");
        GestorEquipoDios.AplicarEstadoCargado(data.equipoInventario, data.equipoEquipado, data.equipoPosiciones);
        oroActual = data.oroActual;
        nivelActual = Mathf.Max(1, data.nivelActual);
        punksDerrotados = Mathf.Clamp(data.punksDerrotados, 0, PUNKS_PARA_JEFE - 1);

        nivelMaximoDesbloqueado = Mathf.Max(1, data.nivelMaximoDesbloqueado);

        // Seguridad por si una partida antigua no tenía este dato bien guardado.
        if (nivelMaximoDesbloqueado < nivelActual)
        {
            nivelMaximoDesbloqueado = nivelActual;
        }

        // Partidas antiguas (guardadas antes de este campo) traen pisoMaximoHistorico=0:
        // se semilla con lo mejor que ya conste (no hay forma de recuperar récords de
        // runs ya purgadas de antes de este cambio, pero nunca puede bajar de aquí).
        pisoMaximoHistorico = Mathf.Max(data.pisoMaximoHistorico, nivelMaximoDesbloqueado);

        avanceAutomatico = data.avanceAutomatico;
        // En tu juego, todo nivel múltiplo de 10 es jefe.
        esNivelDeJefe = nivelActual % 10 == 0;

        if (esNivelDeJefe)
        {
            tiempoJefeRestante = data.tiempoJefeRestante > 0 ? data.tiempoJefeRestante : 30f;
        }
        else
        {
            tiempoJefeRestante = 30f;
        }

        if (data.heroes != null)
        {
            foreach (HeroeSaveData heroeGuardado in data.heroes)
            {
                if (heroeGuardado.idHeroe < 0 || heroeGuardado.idHeroe >= listaHeroes.Count)
                    continue;

                Heroe heroe = listaHeroes[heroeGuardado.idHeroe];

                heroe.nivel = Mathf.Max(0, heroeGuardado.nivel);
                heroe.desbloqueado = heroeGuardado.desbloqueado;

                if (heroeGuardado.mejorasCompradas != null)
                {
                    for (int i = 0; i < heroeGuardado.mejorasCompradas.Count; i++)
                    {
                        if (i < heroe.listaMejoras.Count)
                        {
                            heroe.listaMejoras[i].comprada = heroeGuardado.mejorasCompradas[i];
                        }
                    }
                }
            }
        }
        CalcularDañoBanda();
        AplicarGananciasOffline(data);

        BuscarActiveSkillManagerSiHaceFalta();

        if (activeSkillManager != null)
        {
            activeSkillManager.CargarDesdeSaveData(data);
        }

        Debug.Log("Partida aplicada correctamente.");
    }

   private async Task CargarPartida()
    {
        puedeGuardar = false;

        SaveData local = SaveManager.Cargar();

        // Esperamos a la nube con margen amplio (arranque en frío, wifi reconectando).
        bool nubeDisponible = await EsperarNube(15f);

        SaveData nube = null;
        if (nubeDisponible)
            nube = await GestorNube.Instancia.DescargarDeNube();

        // Registramos la fecha de la nube que conocemos. Si la nube NO estaba
        // disponible (timeout), queda en 0 → cualquier subida posterior detectará el
        // guardado real de la nube como "más nuevo" y lo adoptará en vez de pisarlo.
        ticksNubeConocida = (nubeDisponible && nube != null) ? nube.ultimaFechaGuardadoUtcTicks : 0;

        // Elegimos la fuente con el guardado MÁS RECIENTE.
        SaveData elegido = ElegirMasReciente(local, nube);

        if (elegido != null)
        {
            AplicarSaveData(elegido);
            SaveManager.Guardar(elegido); // sincroniza la copia local
            puedeGuardar = true;
            Debug.Log("[GameManager] Partida verificada. Guardado ACTIVADO.");
            return;
        }

        // No hay datos en ninguna fuente.
        if (nubeDisponible)
        {
            // La nube respondió y está vacía => jugador nuevo de verdad.
            playerId = Guid.NewGuid().ToString();
            // Estado vacío de un jugador nuevo: es el REAL → autoritativo.
            ConfirmarEstadoSistemasDeEscena();
            puedeGuardar = true;
            Debug.Log("[GameManager] Jugador nuevo confirmado. Guardado ACTIVADO.");
        }
        else
        {
            // INCIERTO: ni local ni pudimos verificar la nube.
            // NO guardamos, para no machacar una posible partida en la nube.
            puedeGuardar = false;
            Debug.LogWarning("[GameManager] Nube no verificable. Guardado DESACTIVADO " +
                            "hasta que la nube conecte.");

            // Reintentamos en cuanto la nube esté lista.
            if (GestorNube.Instancia != null)
                GestorNube.Instancia.AlConectar += OnNubeConectada;
        }
    }

    private async Task<bool> EsperarNube(float segundos)
    {
        if (GestorNube.Instancia == null) return false;

        float t = 0f;
        while (!GestorNube.Instancia.EstaListo && t < segundos)
        {
            await Task.Delay(100);
            t += 0.1f;
        }
        return GestorNube.Instancia.EstaListo;
    }

    private SaveData ElegirMasReciente(SaveData a, SaveData b)
    {
        if (a == null) return b;
        if (b == null) return a;
        return a.ultimaFechaGuardadoUtcTicks >= b.ultimaFechaGuardadoUtcTicks ? a : b;
    }

    // Se ejecuta si la nube conecta DESPUÉS del arranque (caso incierto).
    private async void OnNubeConectada()
    {
        GestorNube.Instancia.AlConectar -= OnNubeConectada; // solo una vez
        if (puedeGuardar) return;

        Debug.Log("[GameManager] Nube conectada tarde. Reverificando...");

        SaveData nube = await GestorNube.Instancia.DescargarDeNube();
        SaveData local = SaveManager.Cargar();
        SaveData elegido = ElegirMasReciente(local, nube);

        if (elegido != null)
        {
            AplicarSaveData(elegido);
            SaveManager.Guardar(elegido);
            ticksNubeConocida = nube != null ? nube.ultimaFechaGuardadoUtcTicks : 0;
            ActualizarTodasLasFilasHeroes();
            ActualizarInterfaz();
            GenerarEnemigo();
            CalcularDañoBanda();
            puedeGuardar = true;
            Debug.Log("[GameManager] Reverificación: partida restaurada. Guardado ACTIVADO.");
        }
        else if (!GestorNube.Instancia.UltimaDescargaFallo)
        {
            // Nube accesible y vacía: jugador nuevo confirmado.
            if (string.IsNullOrEmpty(playerId))
                playerId = Guid.NewGuid().ToString();
            // Estado actual (vacío) es el real → autoritativo.
            ConfirmarEstadoSistemasDeEscena();
            puedeGuardar = true;
            Debug.Log("[GameManager] Reverificación: jugador nuevo. Guardado ACTIVADO.");
        }
        else
        {
            // Siguió fallando: no activamos el guardado.
            puedeGuardar = false;
            Debug.LogWarning("[GameManager] Reverificación fallida. Guardado sigue DESACTIVADO.");
        }
    }
    private void AplicarGananciasOffline(SaveData data)
    {
        if (!activarGananciasOffline)
            return;

        if (data == null)
            return;

        if (data.ultimaFechaGuardadoUtcTicks <= 0)
            return;

        DateTime ultimaFechaGuardado = new DateTime(data.ultimaFechaGuardadoUtcTicks, DateTimeKind.Utc);
        TimeSpan tiempoFuera = DateTime.UtcNow - ultimaFechaGuardado;

        double segundosFuera = tiempoFuera.TotalSeconds;

        // Si el reloj del móvil/PC está raro o ha pasado muy poco tiempo, no damos nada.
        if (segundosFuera < segundosMinimosParaOffline)
        {
            Debug.Log("Tiempo offline demasiado corto. No se aplican ganancias.");
            return;
        }

        if (segundosFuera < 0)
        {
            Debug.LogWarning("La fecha del sistema parece anterior al último guardado. No se aplican ganancias offline.");
            return;
        }

        double horasMaximasCalculables = Math.Max(0.0, horasMaximasOffline + bonusHorasMaximasOffline);
        double segundosMaximos = horasMaximasCalculables * 3600.0;
        double segundosCalculados = Math.Min(segundosFuera, segundosMaximos);

        // Importante: solo cuenta el DPS pasivo real de héroes.
        // No contamos autoclicks para evitar que el offline se dispare demasiado.
        double dpsPasivo = dpsPasivoHeroes;

        if (dpsPasivo <= 0)
        {
            Debug.Log("No hay DPS pasivo. No se generan ganancias offline.");
            return;
        }

        /*
        * El offline ya no convierte daño directamente en oro con /5.
        * Ahora estima cuántos enemigos normales habría derrotado el DPS pasivo
        * y multiplica esas muertes por la nueva curva de oro.
        *
        * Si el jugador estaba en un jefe, usamos el piso anterior como referencia
        * para evitar que el offline farmee jefes repetidamente.
        */
        int nivelOffline = esNivelDeJefe ? Mathf.Max(1, nivelActual - 1) : nivelActual;
        bool esJefeOffline = false;

        double vidaEnemigoOffline = CalcularVidaMaximaEnemigo(nivelOffline, esJefeOffline);

        double muertesEstimadas = System.Math.Floor(
            (dpsPasivo * segundosCalculados) / vidaEnemigoOffline
        );

        if (muertesEstimadas < 1)
        {
            Debug.Log("Daño offline insuficiente para derrotar enemigos completos.");
            return;
        }

        double oroPorMuerteOffline = CalcularOroFinalEnemigo(
            nivelOffline,
            esJefeOffline,
            false
        );

        double oroOffline =
            muertesEstimadas
            * oroPorMuerteOffline
            * multiplicadorGananciaOffline
            * multiplicadorGananciasOfflineMejoras;

        oroOffline = Math.Floor(oroOffline);

        if (oroOffline < 1)
            return;

        oroActual += oroOffline;
        Debug.Log($"Ganancias offline: {FormatearNumero(oroOffline)} ₵");
        Debug.Log($"Tiempo fuera real: {tiempoFuera.TotalMinutes:F1} minutos");
        Debug.Log($"Tiempo contado: {segundosCalculados / 60.0:F1} minutos");

        MostrarPanelGananciasOffline(oroOffline, segundosCalculados / 60.0);
    }
    public void GuardarPartida()
    {
        if (listaHeroes == null) return;
        if (!puedeGuardar) return;   // ← NUEVO: no machacar datos sin verificar

        SaveData data = ConstruirSaveData();
        SaveManager.Guardar(data);

        guardadoPendiente = false;
        tiempoDesdeUltimoGuardado = 0f;
    }

    // ── ANTI-WIPE: confirmación de "jugador nuevo / cuenta sin partida" ─────────
    // Marca como AUTORITATIVO el estado en memoria de todos los sistemas que viven
    // en singletons de escena (no en campos de este GameManager). Se llama cuando
    // se confirma que NO hay partida que cargar: el estado actual (vacío o no) es
    // el real y ya puede persistirse. Sin esto, ConstruirSaveData los trataría
    // como "no fiables" para siempre y nunca guardaría sus cambios.
    //
    // ⚠ REGLA PARA SISTEMAS FUTUROS: cualquier progreso persistente que viva en un
    // singleton de escena necesita el patrón anti-wipe completo desde el día 1:
    //   1. Flag EstadoCargado + estáticas AplicarEstadoCargado/ConfirmarEstadoCargado
    //      (con carga diferida si el singleton aún no existe) + OnDestroy que limpia
    //      Instance. Espejo: GestorInvestigacion.
    //   2. AplicarSaveData carga por la vía estática (nunca `if (Instance != null)`
    //      a secas: descartaría el estado en silencio).
    //   3. ConstruirSaveData: si no es fiable, PRESERVAR su bloque de PrevioLocal()
    //      en vez de escribir el default vacío.
    //   4. Añadir su ConfirmarEstadoCargado() AQUÍ.
    private void ConfirmarEstadoSistemasDeEscena()
    {
        GestorEquipoDios.ConfirmarEstadoCargado();
        GestorInvestigacion.ConfirmarEstadoCargado();
        GestorCofresActivos.ConfirmarEstadoCargado();
        GestorBuffs.ConfirmarEstadoCargado();
    }

    public SaveData ConstruirSaveData()
    {
        if (string.IsNullOrEmpty(playerId))
        {
            playerId = Guid.NewGuid().ToString();
        }

        SaveData data = new SaveData();

        // ── SALVAGUARDA ANTI-WIPE (compartida) ────────────────────────────────
        // Varios sistemas (equipo, investigación, cofres, buffs, habilidades)
        // viven en singletons/objetos de escena, NO en campos de este GameManager.
        // Si alguno no es fiable al guardar (destruido en el teardown de salir de
        // Play / OnApplicationQuit-Pause, o aún sin cargar su estado), volcarlo
        // escribiría su DEFAULT (vacío) y machacaría el progreso bueno (local y,
        // peor, nube → permanente). En ese caso cada bloque PRESERVA su parte del
        // guardado local previo. Este Cargar() es PEREZOSO y compartido: una sola
        // lectura de disco aunque fallen varios sistemas a la vez.
        SaveData previoLocal = null;
        bool previoLocalLeido = false;
        SaveData PrevioLocal()
        {
            if (!previoLocalLeido) { previoLocalLeido = true; previoLocal = SaveManager.Cargar(); }
            return previoLocal;
        }

        data.playerId = playerId;
        data.nick = nick;
        data.avatarSeleccionado = avatarSeleccionado;

        // Datos permanentes de prestigio.
        data.esquirlasSagradas = Math.Max(0, esquirlasSagradas);
        data.totalPurgasRealizadas = Mathf.Max(0, totalPurgasRealizadas);
        data.primeraPurgaRealizada = primeraPurgaRealizada;

        data.chatarra = Math.Max(0, chatarra);

        // Núcleos de Datos (sobreviven a la Purga).
        data.nucleosDatos = Math.Max(0, nucleosDatos);

        // Investigación: niveles por nodo (sobrevive a la Purga). ANTI-WIPE: si el
        // gestor no es fiable, preservamos la del guardado previo (ver arriba).
        GestorInvestigacion gi = GestorInvestigacion.Instance;
        if (gi != null && gi.EstadoCargado)
        {
            data.investigacion = gi.ExportarEstado();
        }
        else
        {
            SaveData previoInv = PrevioLocal();
            data.investigacion = previoInv != null && previoInv.investigacion != null
                ? previoInv.investigacion
                : new List<InvestigacionSaveData>();
            Debug.LogWarning($"[Anti-wipe] Investigación NO fiable al guardar (Instance={(gi != null)}, " +
                             $"EstadoCargado={(gi != null && gi.EstadoCargado)}). " +
                             $"Preservados {data.investigacion.Count} nodos del guardado previo en vez de escribir vacío.");
        }

        // Cofres de sesión activa (progreso diario). ANTI-WIPE: si el gestor no es
        // fiable, preservamos el estado del guardado previo (no resetear la cadena).
        GestorCofresActivos gc = GestorCofresActivos.Instance;
        if (gc != null && gc.EstadoCargado)
        {
            data.cofres = gc.ExportarEstado();
        }
        else
        {
            SaveData previoCofres = PrevioLocal();
            data.cofres = previoCofres != null && previoCofres.cofres != null
                ? previoCofres.cofres
                : new CofresActivosSaveData();
            Debug.LogWarning($"[Anti-wipe] Cofres NO fiables al guardar (Instance={(gc != null)}, " +
                             $"EstadoCargado={(gc != null && gc.EstadoCargado)}). " +
                             "Preservado el estado del guardado previo en vez de escribir el default.");
        }

        // Llaves (moneda permanente, por mazmorra): viven en campos de este
        // GameManager, así que no necesitan salvaguarda.
        data.llavesMazmorra = ExportarLlaves();

        // Buffs temporales activos. ANTI-WIPE: si el gestor no es fiable,
        // preservamos los del guardado previo (caducan solos por marca UTC).
        GestorBuffs gb = GestorBuffs.Instance;
        if (gb != null && gb.EstadoCargado)
        {
            data.buffs = gb.Exportar();
        }
        else
        {
            SaveData previoBuffs = PrevioLocal();
            data.buffs = previoBuffs != null && previoBuffs.buffs != null
                ? previoBuffs.buffs
                : new List<BuffSaveData>();
            Debug.LogWarning($"[Anti-wipe] Buffs NO fiables al guardar (Instance={(gb != null)}, " +
                             $"EstadoCargado={(gb != null && gb.EstadoCargado)}). " +
                             $"Preservados {data.buffs.Count} buffs del guardado previo en vez de escribir vacío.");
        }

        // Progreso de Mazmorras (sobrevive a la Purga). Copia de la lista de estados.
        data.mazmorras = mazmorras != null
            ? new List<EstadoMazmorra>(mazmorras)
            : new List<EstadoMazmorra>();

        // Estado de Arena (combates diarios; la puntuación está en UGS).
        data.arena = arena ?? new EstadoArena();

        data.amuletosPrestigio.Clear();

        for (int i = 0; i < amuletosPrestigioGuardados.Count; i++)
        {
            AmuletoPrestigioSaveData amuleto = amuletosPrestigioGuardados[i];

            if (amuleto == null)
                continue;

            if (string.IsNullOrWhiteSpace(amuleto.idAmuleto))
                continue;

            data.amuletosPrestigio.Add(new AmuletoPrestigioSaveData
            {
                idAmuleto = amuleto.idAmuleto,
                nivel = Mathf.Max(0, amuleto.nivel)
            });
        }
        // Equipamiento del héroe-dios (un solo loadout).
        // ── SALVAGUARDA ANTI-WIPE ─────────────────────────────────────────────
        // El equipo vive en un singleton de escena APARTE (GestorEquipoDios), no en
        // campos de este GameManager. Si ese singleton no está presente (destruido en
        // el teardown de salir de Play / OnApplicationQuit/Pause; en Unity, para un
        // objeto destruido `Instance != null` es false) o todavía no ha cargado su
        // estado (EstadoCargado==false), volcar aquí sus listas escribiría VACÍO y
        // machacaría el equipo bueno ya guardado (local y, peor, nube → permanente).
        // En ese caso PRESERVAMOS el equipo del guardado local previo en lugar de
        // borrarlo. Este es el único chokepoint de escritura (lo usan el guardado
        // local y la subida a nube), así que arreglarlo aquí cubre ambas vías.
        GestorEquipoDios ge = GestorEquipoDios.Instance;
        bool equipoFiable = ge != null && ge.EstadoCargado;
        if (equipoFiable)
        {
            // El estado en memoria es la verdad, incluido un "vacío" legítimo (vender
            // todo). Tripwire: avisamos si vamos a guardar vacío sobre algo no vacío.
            data.equipoInventario = new List<ItemEquipo>(ge.inventario);
            data.equipoEquipado = ge.ExportarEquipado();
            data.equipoPosiciones = ge.ExportarPosiciones();

            if (LogEquipo && data.equipoInventario.Count == 0)
            {
                SaveData prevTrip = PrevioLocal();
                if (prevTrip != null && prevTrip.equipoInventario != null && prevTrip.equipoInventario.Count > 0)
                    Debug.LogWarning($"[Anti-wipe] Guardando equipo VACÍO (fiable) sobre {prevTrip.equipoInventario.Count} piezas previas. " +
                                     "Si NO vendiste todo, hay un vaciado en memoria que investigar.");
            }
        }
        else
        {
            // Estado de equipo NO fiable: conservamos lo último guardado para no borrarlo.
            SaveData previo = PrevioLocal();
            if (previo != null)
            {
                data.equipoInventario = previo.equipoInventario ?? new List<ItemEquipo>();
                data.equipoEquipado = previo.equipoEquipado ?? new List<ItemEquipo>();
                data.equipoPosiciones = previo.equipoPosiciones ?? new List<int>();
            }
            Debug.LogWarning($"[Anti-wipe] Equipo NO fiable al guardar (Instance={(ge != null)}, " +
                             $"EstadoCargado={(ge != null && ge.EstadoCargado)}). " +
                             $"Preservadas {data.equipoInventario.Count} piezas del guardado previo en vez de escribir vacío.");
        }

        if (LogEquipo)
            Debug.Log($"[EquipoDebug] ConstruirSaveData  escribe inv={data.equipoInventario.Count} eq={data.equipoEquipado.Count}  fiable={equipoFiable}  puedeGuardar={puedeGuardar}");

        data.oroActual = oroActual;
        data.nivelActual = nivelActual;
        data.punksDerrotados = punksDerrotados;
        data.nivelMaximoDesbloqueado = nivelMaximoDesbloqueado;
        data.pisoMaximoHistorico = ObtenerPisoMaximoHistorico();
        data.avanceAutomatico = avanceAutomatico;
        data.esNivelDeJefe = esNivelDeJefe;
        data.tiempoJefeRestante = tiempoJefeRestante;
        data.ultimaFechaGuardadoUtcTicks = DateTime.UtcNow.Ticks;

        data.heroes.Clear();

        for (int i = 0; i < listaHeroes.Count; i++)
        {
            Heroe heroe = listaHeroes[i];

            HeroeSaveData heroeData = new HeroeSaveData();
            heroeData.idHeroe = i;
            heroeData.nivel = heroe.nivel;
            heroeData.desbloqueado = heroe.desbloqueado;

            heroeData.mejorasCompradas.Clear();

            for (int j = 0; j < heroe.listaMejoras.Count; j++)
            {
                heroeData.mejorasCompradas.Add(heroe.listaMejoras[j].comprada);
            }

            data.heroes.Add(heroeData);
        }

        BuscarActiveSkillManagerSiHaceFalta();

        if (activeSkillManager != null)
        {
            activeSkillManager.EscribirEnSaveData(data);
        }
        else
        {
            // ANTI-WIPE: sin el manager (teardown), escribir el default resetearía
            // los cooldowns de habilidades (explotable reiniciando el juego).
            // Preservamos los del guardado previo (caducan solos por marca UTC).
            SaveData previoHab = PrevioLocal();
            if (previoHab != null && previoHab.habilidadesActivas != null)
                data.habilidadesActivas = previoHab.habilidadesActivas;
            Debug.LogWarning("[Anti-wipe] ActiveSkillManager ausente al guardar. " +
                             "Preservados los cooldowns del guardado previo en vez de resetearlos.");
        }

        SaveManager.Guardar(data);

        guardadoPendiente = false;
        tiempoDesdeUltimoGuardado = 0f;
        return data;
    }
    // Sube la partida actual a la nube sin bloquear el juego (fire-and-forget).
    private void SubirGuardadoANube()
    {
        if (listaHeroes == null) return;
        if (!puedeGuardar) return;   // ← NUEVO
        if (GestorNube.Instancia == null || !GestorNube.Instancia.EstaListo) return;

        // Subida SEGURA: relee la nube y solo escribe si no es más nueva de lo que
        // conocemos. Evita que un dispositivo obsoleto pise el progreso de otro.
        _ = GestorNube.Instancia.SubirANubeSeguro(
            ConstruirSaveData(),
            ticksNubeConocida,
            AdoptarNubeMasNueva,                 // onConflicto: la nube ganó
            ticks => ticksNubeConocida = ticks); // onSubido: actualiza lo conocido
    }

    // La nube traía un guardado MÁS NUEVO (otro dispositivo/sesión). Lo ADOPTAMOS
    // en vez de pisarlo, para no perder el progreso ajeno.
    private void AdoptarNubeMasNueva(SaveData nube)
    {
        if (nube == null) return;
        Debug.LogWarning("[GameManager] La nube traía un guardado más nuevo de otro dispositivo. " +
                         "Adoptándolo (no se pisa).");
        AplicarSaveData(nube);
        SaveManager.Guardar(nube);
        ticksNubeConocida = nube.ultimaFechaGuardadoUtcTicks;
        ActualizarTodasLasFilasHeroes();
        ActualizarInterfaz();
    }

    private void OnApplicationPause(bool pausado)
    {
        if (pausado)
        {
            GuardarPartida();
            SubirGuardadoANube();
        }
    }

    private void OnApplicationQuit()
    {
        GuardarPartida();
        SubirGuardadoANube();
    }

    // GestorNube sobrevive a la recarga de escena (DontDestroyOnLoad): hay que
    // soltar sus eventos o quedarían apuntando a este GameManager destruido.
    private void OnDestroy()
    {
        if (GestorNube.Instancia != null)
        {
            GestorNube.Instancia.AlVincularCuenta -= OnCuentaRecuperada;
            GestorNube.Instancia.AlCerrarSesion -= OnSesionCerrada;
            GestorNube.Instancia.AlConectar -= OnNubeConectada;
        }
    }

    private void MarcarGuardadoPendiente()
    {
        guardadoPendiente = true;
    }

    private void GestionarAutoguardado()
    {
        if (!guardadoPendiente) return;

        tiempoDesdeUltimoGuardado += Time.deltaTime;

        if (tiempoDesdeUltimoGuardado >= intervaloAutoguardado)
        {
            GuardarPartida();
        }
    }

    private void ActualizarTodasLasFilasHeroes()
    {
        for (int i = 0; i < listaUIHeroes.Count; i++)
        {
            if (listaUIHeroes[i] != null)
            {
                listaUIHeroes[i].ActualizarUICompleta();
                listaUIHeroes[i].ActualizarVisibilidad();
            }
        }
    }

    [ContextMenu("Nube - Subir ahora")]
    private void DebugSubirNube() { SubirGuardadoANube(); }

    [ContextMenu("Debug - Resetear partida COMPLETA")]
    public void DebugResetearPartidaCompleta()
    {
        // 1. Borrar archivo anterior.
        SaveManager.BorrarGuardado();

        // 2. Nuevo ID de jugador.
        playerId = Guid.NewGuid().ToString();

        // 3. Resetear progreso normal de run.
        oroActual = 0;
        nivelActual = 1;
        nivelMaximoDesbloqueado = 1;
        pisoMaximoHistorico = 1;
        punksDerrotados = 0;

        esNivelDeJefe = false;
        tiempoJefeRestante = 30f;

        avanceAutomatico = true;

        // 4. Resetear prestigio.
        esquirlasSagradas = 0;
        totalPurgasRealizadas = 0;
        primeraPurgaRealizada = false;

        // 5. Resetear amuletos.
        amuletosPrestigioGuardados.Clear();

        // 5b. Resetear progreso de Mazmorras (esto SÍ es un wipe total; la Purga
        //     normal NO lo toca, por eso no está en ResetearRunPorPurga).
        mazmorras.Clear();
        arena = new EstadoArena();

        // 6. Resetear héroes y mejoras.
        ResetearHeroesPorPurga();

        // 7. Resetear habilidades activas.
        BuscarActiveSkillManagerSiHaceFalta();

        if (activeSkillManager != null)
            activeSkillManager.ResetearEstadoPorPurga();

        // 8. Resetear autoclicker/acumuladores.
        acumuladorAutoClicks = 0;

        // 9. Recalcular todo.
        CalcularDañoBanda();
        ComprobarDesbloqueos();

        // 10. Generar enemigo inicial.
        GenerarEnemigo();

        // 11. Actualizar UI.
        ActualizarTodasLasFilasHeroes();
        ActualizarInterfaz();

        if (panelGananciasOffline != null)
            panelGananciasOffline.SetActive(false);

        // 12. Resetear control de guardado.
        guardadoPendiente = false;
        tiempoDesdeUltimoGuardado = 0f;

        // 13. Guardar una partida limpia nueva.
        GuardarPartida();

        Debug.Log("DEBUG RESET COMPLETO: partida, Esquirlas, Purgas y Amuletos reseteados a cero.");
    }

    [ContextMenu("Debug Prestigio - Añadir 10 Esquirlas")]
    public void DebugAñadirDiezEsquirlas()
    {
        esquirlasSagradas += 10;
        GuardarPartida();

        Debug.Log($"Debug Prestigio: ahora tienes {esquirlasSagradas} Esquirlas Sagradas.");
    }

    [ContextMenu("Debug Prestigio - Simular primera Purga realizada")]
    public void DebugSimularPrimeraPurgaRealizada()
    {
        primeraPurgaRealizada = true;
        totalPurgasRealizadas = Mathf.Max(1, totalPurgasRealizadas);

        GuardarPartida();

        Debug.Log(
            $"Debug Prestigio: primeraPurgaRealizada = {primeraPurgaRealizada}, " +
            $"totalPurgasRealizadas = {totalPurgasRealizadas}"
        );
    }

    [ContextMenu("Debug Prestigio - Añadir Amuleto de prueba")]
    public void DebugAñadirAmuletoPrestigioPrueba()
    {
        string idPrueba = "debug_amuleto_dpc";

        AmuletoPrestigioSaveData existente = null;

        for (int i = 0; i < amuletosPrestigioGuardados.Count; i++)
        {
            if (amuletosPrestigioGuardados[i] != null &&
                amuletosPrestigioGuardados[i].idAmuleto == idPrueba)
            {
                existente = amuletosPrestigioGuardados[i];
                break;
            }
        }

        if (existente == null)
        {
            amuletosPrestigioGuardados.Add(new AmuletoPrestigioSaveData
            {
                idAmuleto = idPrueba,
                nivel = 1
            });
        }
        else
        {
            existente.nivel++;
        }

        GuardarPartida();

        Debug.Log("Debug Prestigio: amuleto de prueba guardado/subido.");
    }

    [ContextMenu("Debug Prestigio - Mostrar datos")]
    public void DebugMostrarDatosPrestigio()
    {
        Debug.Log(
            $"Prestigio Debug | Esquirlas: {esquirlasSagradas} | " +
            $"Purgas: {totalPurgasRealizadas} | " +
            $"Primera Purga: {primeraPurgaRealizada} | " +
            $"Amuletos guardados: {amuletosPrestigioGuardados.Count}"
        );

        for (int i = 0; i < amuletosPrestigioGuardados.Count; i++)
        {
            AmuletoPrestigioSaveData amuleto = amuletosPrestigioGuardados[i];

            if (amuleto == null)
                continue;

            Debug.Log($"Amuleto {i}: {amuleto.idAmuleto} | Nivel {amuleto.nivel}");
        }
    }

    [ContextMenu("Debug Purga - Mostrar Esquirlas que ganaría ahora")]
    public void DebugMostrarEsquirlasPurgaActual()
    {
        long esquirlasGanadas = CalcularEsquirlasGanadasPorPurga();

        Debug.Log(
            $"Purga Debug | Piso máximo: {nivelMaximoDesbloqueado} | " +
            $"Esquirlas que ganaría: {esquirlasGanadas}"
        );
    }

    [ContextMenu("Debug Purga - Probar tabla de Esquirlas")]
    public void DebugProbarTablaEsquirlasPurga()
    {
        int[] pisosPrueba =
        {
            1,
            100,
            149,
            150,
            175,
            200,
            250,
            300,
            400,
            500,
            750,
            1000
        };

        Debug.Log("===== TABLA ESQUIRLAS SAGRADAS =====");

        for (int i = 0; i < pisosPrueba.Length; i++)
        {
            int piso = pisosPrueba[i];
            long esquirlas = CalcularEsquirlasGanadasPorPiso(piso);

            Debug.Log($"Piso {piso} → {esquirlas} Esquirlas Sagradas");
        }
    }

    [ContextMenu("Debug Purga - Ejecutar Purga si es posible")]
    public void DebugEjecutarPurgaSagrada()
    {
        EjecutarPurgaSagrada();
    }

    [Header("Debug Purga Sagrada")]
    [SerializeField] private int debugPisoPruebaEsquirlas = 150;

    [ContextMenu("Debug Purga - Simular piso máximo y ejecutar")]
    public void DebugSimularPisoMaximoYEjecutarPurga()
    {
        int pisoSeguro = Mathf.Max(1, debugPisoPruebaEsquirlas);

        nivelMaximoDesbloqueado = pisoSeguro;
        nivelActual = Mathf.Clamp(nivelActual, 1, nivelMaximoDesbloqueado);

        Debug.Log($"Debug Purga: nivelMaximoDesbloqueado simulado a {nivelMaximoDesbloqueado}.");

        EjecutarPurgaSagrada();
    }

    [ContextMenu("Debug Amuletos - Mostrar Amuletos")]
    public void DebugMostrarAmuletosPrestigio()
    {
        Debug.Log($"===== AMULETOS DE PRESTIGIO | Esquirlas: {esquirlasSagradas} =====");

        if (amuletosPrestigioDisponibles == null || amuletosPrestigioDisponibles.Count == 0)
        {
            Debug.LogWarning("No hay amuletos de prestigio disponibles.");
            return;
        }

        for (int i = 0; i < amuletosPrestigioDisponibles.Count; i++)
        {
            AmuletoPrestigio amuleto = amuletosPrestigioDisponibles[i];

            if (amuleto == null)
                continue;

            int nivel = ObtenerNivelAmuletoPrestigio(amuleto.id);
            long coste = CalcularCosteSiguienteNivelAmuletoPrestigio(amuleto.id);
            string costeTexto = coste == long.MaxValue ? "MAX" : coste.ToString();

            Debug.Log(
                $"{amuleto.nombre} | ID: {amuleto.id} | " +
                $"Tipo: {amuleto.tipoEfecto} | Nivel: {nivel}/{amuleto.nivelMaximo} | " +
                $"Coste siguiente: {costeTexto} | Valor/nivel: {amuleto.valorPorNivel}"
            );
        }
    }

    [ContextMenu("Debug Amuletos - Comprar DPC")]
    public void DebugComprarAmuletoDPC()
    {
        ComprarNivelAmuletoPrestigio("amuleto_dpc_sagrado");
    }

    [ContextMenu("Debug Amuletos - Comprar DPS")]
    public void DebugComprarAmuletoDPS()
    {
        ComprarNivelAmuletoPrestigio("amuleto_dps_sagrado");
    }

    [ContextMenu("Debug Amuletos - Comprar Oro")]
    public void DebugComprarAmuletoOro()
    {
        ComprarNivelAmuletoPrestigio("amuleto_oro_sagrado");
    }

    [ContextMenu("Debug Amuletos - Mostrar Multiplicadores Activos")]
    public void DebugMostrarMultiplicadoresAmuletos()
    {
        Debug.Log(
            $"Multiplicadores Amuletos | " +
            $"DPC x{ObtenerMultiplicadorDpcAmuletosPrestigio():0.###} | " +
            $"DPS x{ObtenerMultiplicadorDpsAmuletosPrestigio():0.###} | " +
            $"Oro x{ObtenerMultiplicadorOroAmuletosPrestigio():0.###}"
        );
    }


    private void MostrarPanelGananciasOffline(double oroGanado, double minutosFuera)
    {
        if (panelGananciasOffline == null || textoGananciasOffline == null)
            return;

        panelGananciasOffline.SetActive(true);

        textoGananciasOffline.text =
            $"Mientras estabas fuera, tu banda ha conseguido:\n" +
            $"<color=#00FFFF>{FormatearNumero(oroGanado)}</color> {IconosMoneda.Oro}\n\n" +
            $"Tiempo offline: {minutosFuera:F0} min";

        Canvas.ForceUpdateCanvases();

        if (cajaPopupGananciasOffline != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(cajaPopupGananciasOffline);
        }
    }

    public void CerrarPanelGananciasOffline()
    {
        if (panelGananciasOffline != null)
        {
            panelGananciasOffline.SetActive(false);
        }
    }
    [ContextMenu("Debug - Simular 1 hora offline")]
    public void DebugSimularUnaHoraOffline()
    {
        SaveData data = SaveManager.Cargar();

        if (data == null)
        {
            Debug.LogWarning("No hay guardado para modificar.");
            return;
        }

        data.ultimaFechaGuardadoUtcTicks = DateTime.UtcNow.AddHours(-1).Ticks;
        SaveManager.Guardar(data);

        Debug.Log("Guardado modificado: ahora parece que llevas 1 hora offline. Reinicia Play para probar.");
    }
    private void ActualizarUIControlPisos()
    {
        if (botonPisoAnterior != null)
        {
            botonPisoAnterior.interactable = nivelActual > 1;
        }

        if (botonPisoSiguiente != null)
        {
            botonPisoSiguiente.interactable = nivelActual < nivelMaximoDesbloqueado;
        }

        if (textoBotonAutoAvance != null)
        {
            textoBotonAutoAvance.text = avanceAutomatico ? "AVANCE: ON" : "AVANCE: OFF";
        }

        if (botonAutoAvance != null)
        {
            ColorBlock colores = botonAutoAvance.colors;

            if (avanceAutomatico)
            {
                colores.normalColor = new Color(0.2f, 0.8f, 0.3f);
                colores.selectedColor = new Color(0.2f, 0.8f, 0.3f);
            }
            else
            {
                colores.normalColor = new Color(0.8f, 0.25f, 0.25f);
                colores.selectedColor = new Color(0.8f, 0.25f, 0.25f);
            }

            botonAutoAvance.colors = colores;
        }
    }
    public void AbrirPopupMejorasHeroe(int indiceHeroe)
    {
        if (popupMejorasHeroe == null)
        {
            Debug.LogWarning("No hay PopupMejorasHeroe asignado en el GameManager.");
            return;
        }

        popupMejorasHeroe.Mostrar(this, indiceHeroe);
    }
    private void BuscarActiveSkillManagerSiHaceFalta()
    {
        if (activeSkillManager == null)
            activeSkillManager = FindAnyObjectByType<ActiveSkillManager>();
    }
}