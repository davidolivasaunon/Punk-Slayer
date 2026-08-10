using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// UI DE LA PANTALLA DE UNA MAZMORRA  (mockups 2 y 3)
// · Cabecera (nombre, "Recompensa: equipo", pill de intentos).
// · Selector de nivel a jugar (− valor +), con etiqueta "no superado"/"superado".
// · Botón principal que cambia de texto: "Pelear" (nivel nuevo) / "Barrido" (ya
//   superado). Llama a ControladorMazmorra.Jugar(id, nivel).
// · Panel de tabla de botín (se abre desde "Ver tabla de botín").
// · Panel de resultado tras jugar.
// Asigna en el inspector las referencias [SerializeField]. La lógica vive en
// ControladorMazmorra; aquí solo se pinta y se cablea.
// ─────────────────────────────────────────────────────────────────────────────
public class UIMazmorra : MonoBehaviour
{
    [Header("Lógica")]
    [SerializeField] private ControladorMazmorra controlador; // si null, se busca
    [Tooltip("Id de la mazmorra que muestra esta pantalla (ej. \"equipo\"). ÚNICO por mazmorra.")]
    [SerializeField] private string idMazmorra = ControladorMazmorra.ID_EQUIPO;
    [Tooltip("Nombre visible de esta mazmorra (cabecera).")]
    [SerializeField] private string nombreMazmorra = "Cámara del Botín";

    [Header("Cabecera")]
    [SerializeField] private GameObject panelMazmorra;          // la pantalla en sí (mockup 2)
    [SerializeField] private GameObject popupRaiz;              // todo el PopupMazmorra (para cerrar del todo)
    [SerializeField] private TextMeshProUGUI textoNombre;       // "Cámara del Botín"
    [SerializeField] private TextMeshProUGUI textoIntentos;     // pill "Intentos: 3/3"
    [Tooltip("Badge del tipo de recompensa en la cabecera (\"Equipamiento\" / \"Núcleos de datos\"). Opcional.")]
    [SerializeField] private TextMeshProUGUI textoTipoRecompensa;
    [Tooltip("Vuelve al selector de mazmorras (oculta esta pantalla).")]
    [SerializeField] private Button botonVolver;
    [Tooltip("Cierra el popup de mazmorras entero.")]
    [SerializeField] private Button botonCerrarPopup;
    [Tooltip("Raíz de la lista de mazmorras (SelectorMazmorras). Ahora que el fondo es compartido " +
             "y vive en PanelMazmorra (padre de selector y pantallas), hay que ocultarla a mano al " +
             "abrir una mazmorra concreta; antes quedaba tapada por el fondo propio de cada pantalla.")]
    [SerializeField] private GameObject raizSelector;

    [Header("Llaves (intento extra)")]
    [Tooltip("Pill del contador de llaves de ESTA mazmorra (junto a los intentos). El saldo SOLO se muestra aquí; el botón enseña el precio. Opcional.")]
    [SerializeField] private GameObject raizLlaves;
    [Tooltip("Número de llaves dentro de la pill.")]
    [SerializeField] private TextMeshProUGUI textoLlaves;
    [Tooltip("Color del número con llaves disponibles (dorado).")]
    [SerializeField] private Color colorLlaves = new Color(1f, 0.85f, 0.3f);
    [Tooltip("Color del número a 0 llaves (pill apagada).")]
    [SerializeField] private Color colorLlavesCero = new Color(1f, 1f, 1f, 0.35f);

    [Header("Selector de nivel")]
    [SerializeField] private TextMeshProUGUI textoNivel;        // número grande
    [SerializeField] private TextMeshProUGUI textoEstadoNivel;  // "no superado"/"superado"
    [Tooltip("Color del estado cuando el nivel NO está superado (rojo neón).")]
    [SerializeField] private Color colorNoSuperado = new Color(1f, 0.18f, 0.18f);
    [Tooltip("Color del estado cuando el nivel YA está superado (verde neón).")]
    [SerializeField] private Color colorSuperado = new Color(0.22f, 1f, 0.35f);
    [SerializeField] private Button botonMenos;
    [SerializeField] private Button botonMas;

    [Header("Botón principal")]
    [SerializeField] private Button botonPrincipal;             // Pelear / Barrido
    [SerializeField] private TextMeshProUGUI textoBotonPrincipal;
    [Tooltip("Icono dentro del botón; cambia junto con el texto Pelear/Barrido.")]
    [SerializeField] private Image iconoBotonPrincipal;
    [Tooltip("Icono del estado Pelear (nivel nuevo).")]
    [SerializeField] private Sprite spritePelear;
    [Tooltip("Icono del estado Barrido (nivel ya superado).")]
    [SerializeField] private Sprite spriteBarrido;

    [Header("Recompensa Núcleos (solo mazmorra de moneda)")]
    [Tooltip("Preview en la pantalla de detalle (ej. \"Recompensa: +500 Núcleos de Datos\"). Déjalo SIN asignar en mazmorras de equipo.")]
    [SerializeField] private TextMeshProUGUI textoRecompensaNucleos;

    [Header("Tabla de botín (mockup 3)")]
    [SerializeField] private Button botonVerBotin;
    [SerializeField] private GameObject panelBotin;
    [SerializeField] private TextMeshProUGUI textoNivelEquipo;  // "~600"
    [SerializeField] private Transform contenedorFilasBotin;    // padre de las filas
    [SerializeField] private UIFilaBotin prefabFilaBotin;       // prefab de fila
    [SerializeField] private Button botonCerrarBotin;

    [Header("Resultado")]
    [SerializeField] private GameObject panelResultado;
    [SerializeField] private TextMeshProUGUI textoTitulo;        // "¡VICTORIA!" / "Derrota" / "Barrido"
    [SerializeField] private TextMeshProUGUI textoResultado;     // detalle del combate
    [SerializeField] private GameObject tituloRecompensa;        // etiqueta "Recompensas" (solo si se gana)
    [SerializeField] private GameObject scrollRecompensas;       // scroll (solo si se gana)
    [SerializeField] private Transform contenidoRecompensas;     // Content del scroll
    [SerializeField] private UIItemRecompensa prefabItemRecompensa;
    [SerializeField] private Button botonCerrarResultado;

    [Header("Combate animado")]
    [Tooltip("Reproductor de combate (AnimadorCombate). Si está, los 'Pelear' se ven animados.")]
    [SerializeField] private AnimadorCombate reproductorCombate;
    [Tooltip("Panel del combate (escenario con cámaras/RawImages) que se muestra durante la pelea.")]
    [SerializeField] private GameObject panelCombate;
    [Tooltip("Botón para saltar la animación e ir directo al resultado.")]
    [SerializeField] private Button botonSaltarCombate;
    [Tooltip("Ficha del enemigo de esta mazmorra (su avatar visual). Si falta, el combate va instantáneo.")]
    [SerializeField] private FichaCombatiente fichaEnemigo;

    private int nivelSeleccionado = 1;
    private ResultadoMazmorra resultadoPendiente; // resultado a pintar tras la animación
    private readonly List<UIFilaBotin> filasBotin = new List<UIFilaBotin>();
    private readonly List<UIItemRecompensa> itemsRecompensa = new List<UIItemRecompensa>();
    private GameManager gameManager;

    private void Awake()
    {
        if (controlador == null) controlador = FindAnyObjectByType<ControladorMazmorra>();

        if (botonMenos != null) botonMenos.onClick.AddListener(() => CambiarNivel(-1));
        if (botonMas != null) botonMas.onClick.AddListener(() => CambiarNivel(+1));
        if (botonPrincipal != null) botonPrincipal.onClick.AddListener(Jugar);
        if (botonVerBotin != null) botonVerBotin.onClick.AddListener(AbrirBotin);
        if (botonCerrarBotin != null) botonCerrarBotin.onClick.AddListener(CerrarBotin);
        if (botonCerrarResultado != null) botonCerrarResultado.onClick.AddListener(CerrarResultado);
        if (botonVolver != null) botonVolver.onClick.AddListener(Volver);
        if (botonCerrarPopup != null) botonCerrarPopup.onClick.AddListener(CerrarPopup);
        if (botonSaltarCombate != null) botonSaltarCombate.onClick.AddListener(SaltarCombate);
    }

    private void Start()
    {
        gameManager = FindAnyObjectByType<GameManager>();
    }

    private void OnEnable()
    {
        if (controlador != null)
        {
            controlador.OnResultado += MostrarResultado;
            controlador.OnEstadoCambiado += Refrescar;
            controlador.OnSinIntentos += AvisarSinIntentos;
        }
        // Las llaves pueden cambiar desde fuera (recompensas de atención) con la
        // pantalla abierta; el GameManager avisa. (OnEnable corre antes que Start
        // la primera vez → lo buscamos aquí si aún no está.)
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        if (gameManager != null) gameManager.OnLlavesCambiadas += Refrescar;

        Refrescar(); // por si la pantalla se muestra sin pasar por Abrir()
    }

    private void OnDisable()
    {
        if (controlador != null)
        {
            controlador.OnResultado -= MostrarResultado;
            controlador.OnEstadoCambiado -= Refrescar;
            controlador.OnSinIntentos -= AvisarSinIntentos;
        }
        if (gameManager != null) gameManager.OnLlavesCambiadas -= Refrescar;
    }

    // ─── Apertura de la pantalla (la llama el selector de mazmorras) ─────────
    public void Abrir(string id)
    {
        idMazmorra = id;
        if (raizSelector != null) raizSelector.SetActive(false);
        if (panelMazmorra != null) panelMazmorra.SetActive(true);
        if (panelBotin != null) panelBotin.SetActive(false);
        if (panelResultado != null) panelResultado.SetActive(false);

        // Por defecto, el selector apunta al nivel a batir (el primero no superado).
        nivelSeleccionado = NivelABatir();
        Refrescar();
    }

    public void Cerrar()
    {
        if (panelMazmorra != null) panelMazmorra.SetActive(false);
    }

    // Botón "atrás": vuelve al selector de mazmorras (oculta esta pantalla y sus
    // subpaneles). El selector queda debajo, visible de nuevo.
    public void Volver()
    {
        if (panelBotin != null) panelBotin.SetActive(false);
        if (panelResultado != null) panelResultado.SetActive(false);
        Cerrar();
        if (raizSelector != null) raizSelector.SetActive(true);
    }

    // Botón "cerrar todo": oculta el popup de mazmorras entero.
    public void CerrarPopup()
    {
        if (popupRaiz != null) popupRaiz.SetActive(false);
        else if (panelMazmorra != null) panelMazmorra.SetActive(false); // fallback
        // Deja el selector listo para la próxima vez que se abra el popup.
        if (raizSelector != null) raizSelector.SetActive(true);
    }

    private int NivelABatir()
    {
        return controlador != null ? controlador.NivelABatir(idMazmorra) : 1;
    }

    // ─── Selector de nivel ───────────────────────────────────────────────────
    private void CambiarNivel(int delta)
    {
        nivelSeleccionado = Mathf.Clamp(nivelSeleccionado + delta, 1, NivelABatir());
        Refrescar();
    }

    private void Jugar()
    {
        if (controlador == null) return;
        controlador.Jugar(idMazmorra, nivelSeleccionado);
    }

    // ─── Refresco de la pantalla ─────────────────────────────────────────────
    private void Refrescar()
    {
        int nivelABatir = NivelABatir();
        nivelSeleccionado = Mathf.Clamp(nivelSeleccionado, 1, nivelABatir);

        if (textoNombre != null) textoNombre.text = nombreMazmorra;

        if (textoIntentos != null)
        {
            int intentos = controlador != null ? controlador.IntentosRestantes(idMazmorra) : 0;
            int maximo = controlador != null ? controlador.IntentosMaximos() : ControladorMazmorra.MAX_INTENTOS_MAZMORRA;
            textoIntentos.text = $"Intentos: {intentos}/{maximo}";
        }

        // Badge del tipo de recompensa de ESTA mazmorra (antes lo pintaba una tarjeta
        // UIBotonMazmorra duplicada dentro de la cabecera, con el id equivocado).
        if (textoTipoRecompensa != null && controlador != null)
            textoTipoRecompensa.text = controlador.TipoRecompensaDe(idMazmorra).NombreDisplay();

        // Llaves de ESTA mazmorra: la pill es el ÚNICO sitio donde se ve el saldo
        // (el botón principal solo muestra el precio cuando toca pagar con llave).
        long llaves = controlador != null ? controlador.LlavesDisponibles(idMazmorra) : 0;
        if (textoLlaves != null)
        {
            textoLlaves.text = llaves.ToString();
            textoLlaves.color = llaves > 0 ? colorLlaves : colorLlavesCero;
        }

        if (textoNivel != null) textoNivel.text = nivelSeleccionado.ToString();

        bool esNuevo = (nivelSeleccionado == nivelABatir);
        if (textoEstadoNivel != null)
        {
            textoEstadoNivel.text = esNuevo ? "no superado" : "superado";
            textoEstadoNivel.color = esNuevo ? colorNoSuperado : colorSuperado;
        }

        // El botón principal cambia de texto e icono según el nivel. Sin intentos
        // diarios pero con llaves, muestra el PRECIO ("Pelear · 1 Llave").
        bool conLlave = controlador != null && controlador.JugariaConLlave(idMazmorra);
        if (textoBotonPrincipal != null)
        {
            string accion = esNuevo ? "Pelear" : "Barrido";
            textoBotonPrincipal.text = conLlave ? accion + " · 1 Llave" : accion;
        }
        if (iconoBotonPrincipal != null)
        {
            Sprite sp = esNuevo ? spritePelear : spriteBarrido;
            iconoBotonPrincipal.sprite = sp;
            iconoBotonPrincipal.enabled = sp != null;
        }

        // Preview de recompensa en mazmorras de Núcleos: muestra los Núcleos que
        // soltaría el nivel seleccionado. En mazmorras de equipo el campo va sin
        // asignar y esto no se ejecuta.
        if (textoRecompensaNucleos != null && controlador != null
            && controlador.TipoRecompensaDe(idMazmorra) == TipoRecompensaMazmorra.Nucleos)
        {
            long nucleos = controlador.PreviewNucleos(idMazmorra, nivelSeleccionado);
            textoRecompensaNucleos.text = $"Recompensa: +{Fmt(nucleos)} {IconosMoneda.Nucleos}";
        }

        bool puede = controlador != null && controlador.PuedeJugar(idMazmorra);
        if (botonPrincipal != null) botonPrincipal.interactable = puede;
        if (botonMenos != null) botonMenos.interactable = nivelSeleccionado > 1;
        if (botonMas != null) botonMas.interactable = nivelSeleccionado < nivelABatir;

        // Si la tabla de botín está abierta, recalcúlala para el nivel actual.
        if (panelBotin != null && panelBotin.activeSelf)
            PintarBotin();
    }

    // ─── Tabla de botín ──────────────────────────────────────────────────────
    private void AbrirBotin()
    {
        if (panelBotin != null) panelBotin.SetActive(true);
        PintarBotin();
    }

    private void CerrarBotin()
    {
        if (panelBotin != null) panelBotin.SetActive(false);
    }

    private void PintarBotin()
    {
        if (controlador == null) return;

        int nivelEquipo = controlador.NivelEquipoBotin(idMazmorra, nivelSeleccionado);
        if (textoNivelEquipo != null) textoNivelEquipo.text = "Nivel del equipo: " + nivelEquipo;

        Dictionary<TierEquipo, float> probs = controlador.ProbabilidadesBotin(idMazmorra, nivelSeleccionado);

        // Reutilizamos/creamos filas para no instanciar de más cada refresco.
        int idx = 0;
        // Recorremos los tiers en orden para una lista consistente.
        for (int t = 0; t < System.Enum.GetValues(typeof(TierEquipo)).Length; t++)
        {
            TierEquipo tier = (TierEquipo)t;
            if (!probs.TryGetValue(tier, out float pct) || pct <= 0f) continue;

            UIFilaBotin fila = ObtenerFila(idx);
            if (fila != null) fila.Configurar(tier, pct);
            idx++;
        }

        // Oculta filas sobrantes de un nivel anterior con más tiers.
        for (int i = idx; i < filasBotin.Count; i++)
            if (filasBotin[i] != null) filasBotin[i].gameObject.SetActive(false);
    }

    private UIFilaBotin ObtenerFila(int idx)
    {
        if (prefabFilaBotin == null || contenedorFilasBotin == null) return null;

        if (idx < filasBotin.Count)
        {
            filasBotin[idx].gameObject.SetActive(true);
            return filasBotin[idx];
        }

        UIFilaBotin nueva = Instantiate(prefabFilaBotin, contenedorFilasBotin);
        nueva.gameObject.SetActive(true);
        filasBotin.Add(nueva);
        return nueva;
    }

    // ─── Panel de resultado ──────────────────────────────────────────────────
    private void MostrarResultado(ResultadoMazmorra rm)
    {
        // El evento es global: ignora resultados de OTRA mazmorra.
        if (rm == null || rm.id != idMazmorra) return;

        // ¿Se puede animar? Combate real (Barrido no trae combate) + reproductor +
        // ficha del bicho + avatar del jugador. Si falta algo, va directo.
        bool puedeAnimar = rm.resultado != null
                           && reproductorCombate != null
                           && fichaEnemigo != null
                           && PerfilJugador.Instance != null
                           && PerfilJugador.Instance.Avatar != null;

        if (puedeAnimar) ReproducirCombate(rm);
        else PintarResultado(rm);
    }

    // Abre el panel de combate y reproduce la animación (tu avatar vs el bicho).
    // Al terminar la animación —o al Saltar— se pinta el panel de resultado.
    private void ReproducirCombate(ResultadoMazmorra rm)
    {
        resultadoPendiente = rm;
        if (panelResultado != null) panelResultado.SetActive(false);
        if (panelCombate != null) panelCombate.SetActive(true);
        if (botonSaltarCombate != null) botonSaltarCombate.gameObject.SetActive(true);

        FichaCombatiente heroe = PerfilJugador.Instance.Avatar;
        reproductorCombate.Reproducir(rm.resultado, heroe, fichaEnemigo, AlTerminarCombate);
    }

    private void SaltarCombate()
    {
        // Saltar() del reproductor invoca el callback → AlTerminarCombate.
        if (reproductorCombate != null) reproductorCombate.Saltar();
    }

    private void AlTerminarCombate()
    {
        if (panelCombate != null) panelCombate.SetActive(false);
        if (botonSaltarCombate != null) botonSaltarCombate.gameObject.SetActive(false);
        if (resultadoPendiente != null)
        {
            PintarResultado(resultadoPendiente);
            resultadoPendiente = null;
        }
    }

    // Pinta el panel de resultado (título, resumen y recompensas).
    private void PintarResultado(ResultadoMazmorra rm)
    {
        if (panelResultado != null) panelResultado.SetActive(true);

        // Título según el desenlace.
        if (textoTitulo != null)
        {
            switch (rm.tipo)
            {
                case TipoResultadoMazmorra.Victoria: textoTitulo.text = $"¡VICTORIA!\nnivel {rm.nivel}"; break;
                case TipoResultadoMazmorra.Derrota:  textoTitulo.text = $"Derrota\nnivel {rm.nivel}"; break;
                case TipoResultadoMazmorra.Barrido:  textoTitulo.text = $"Barrido\nnivel {rm.nivel}"; break;
            }
        }

        // Recompensa de NÚCLEOS (mazmorra de moneda): SOLO el texto de la recompensa,
        // sin stats de combate ni scroll de piezas.
        if (rm.nucleosGanados > 0)
        {
            if (textoResultado != null)
                textoResultado.text = $"Recompensa: +{Fmt(rm.nucleosGanados)} {IconosMoneda.Nucleos}";
            if (tituloRecompensa != null) tituloRecompensa.SetActive(false);
            PintarRecompensas(null, false);
            return;
        }

        // Detalle del combate (vacío en Barrido, que no simula).
        if (textoResultado != null)
        {
            textoResultado.text = rm.resultado != null
                ? ResumenCombate(rm.resultado)
                : "Recompensa directa, sin combate.";
        }

        // Recompensas: el título y el scroll SOLO se muestran si se ganó (hay piezas).
        bool hayRecompensa = rm.recompensas != null && rm.recompensas.Count > 0;
        if (tituloRecompensa != null) tituloRecompensa.SetActive(hayRecompensa);
        PintarRecompensas(rm.recompensas, hayRecompensa);
    }

    private void PintarRecompensas(List<ItemEquipo> recompensas, bool visible)
    {
        if (scrollRecompensas != null) scrollRecompensas.SetActive(visible);

        // Si no hay que mostrar nada (derrota/aviso), oculta las filas y sal.
        if (!visible || recompensas == null || contenidoRecompensas == null || prefabItemRecompensa == null)
        {
            for (int i = 0; i < itemsRecompensa.Count; i++)
                if (itemsRecompensa[i] != null) itemsRecompensa[i].gameObject.SetActive(false);
            return;
        }

        int idx = 0;
        for (; idx < recompensas.Count; idx++)
        {
            UIItemRecompensa fila = ObtenerItemRecompensa(idx);
            if (fila != null) fila.Configurar(recompensas[idx]);
        }

        // Oculta filas sobrantes de un resultado anterior con más piezas.
        for (int i = idx; i < itemsRecompensa.Count; i++)
            if (itemsRecompensa[i] != null) itemsRecompensa[i].gameObject.SetActive(false);
    }

    private UIItemRecompensa ObtenerItemRecompensa(int idx)
    {
        if (prefabItemRecompensa == null || contenidoRecompensas == null) return null;

        if (idx < itemsRecompensa.Count)
        {
            itemsRecompensa[idx].gameObject.SetActive(true);
            return itemsRecompensa[idx];
        }

        UIItemRecompensa nueva = Instantiate(prefabItemRecompensa, contenidoRecompensas);
        nueva.gameObject.SetActive(true);
        itemsRecompensa.Add(nueva);
        return nueva;
    }

    private string ResumenCombate(ResultadoCombate r)
    {
        if (r == null) return "";
        return
            $"Vida Dios: {Fmt(r.vidaRestanteA)} ({r.porcentajeVidaA * 100:0.#}%)\n" +
            $"Vida Jefe: {Fmt(r.vidaRestanteB)} ({r.porcentajeVidaB * 100:0.#}%)\n" +
            $"Duración: {r.duracionSimulada:0.##}s" + (r.terminoPorTiempo ? " (por tiempo)" : "");
    }

    private void AvisarSinIntentos()
    {
        if (panelResultado != null) panelResultado.SetActive(true);
        if (textoTitulo != null) textoTitulo.text = "Sin intentos";
        if (textoResultado != null)
            textoResultado.text = "Sin intentos ni llaves por hoy.\nVuelve mañana (reset diario) o consigue llaves en las recompensas.";
        // Sin recompensas: ocultamos título y scroll.
        if (tituloRecompensa != null) tituloRecompensa.SetActive(false);
        PintarRecompensas(null, false);
    }

    private void CerrarResultado()
    {
        if (panelResultado != null) panelResultado.SetActive(false);
    }

    private string Fmt(double v)
    {
        return gameManager != null ? gameManager.FormatearNumero(v) : v.ToString("0.##");
    }
}
