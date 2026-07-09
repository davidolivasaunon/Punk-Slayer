using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// ENTRADA DE LA LISTA DE MAZMORRAS  (mockup 1)
// · Un botón por mazmorra: arte del jefe, nivel a batir, tipo de recompensa y
//   pill de intentos "X/Y" de ESA mazmorra. Las no disponibles se atenúan y
//   muestran candado ("Próximamente"). El nombre visible es texto fijo de escena.
// · Al pulsar (si está disponible) abre la pantalla de esa mazmorra en el UIMazmorra.
// Asigna las referencias en el inspector. La lógica vive en ControladorMazmorra.
// ─────────────────────────────────────────────────────────────────────────────
public class UIBotonMazmorra : MonoBehaviour
{
    [Header("Datos")]
    [Tooltip("Id de la mazmorra (ej. \"equipo\"). Debe coincidir con el de la pantalla.")]
    [SerializeField] private string idMazmorra = ControladorMazmorra.ID_EQUIPO;
    [SerializeField] private bool disponible = true;

    [Header("Refs")]
    [SerializeField] private UIMazmorra pantallaMazmorra; // pantalla a abrir
    [SerializeField] private Button boton;
    [SerializeField] private TextMeshProUGUI textoPill;   // "Intentos: 3/3"
    [SerializeField] private GameObject objetoPill;       // pill (se oculta si no disponible)
    [SerializeField] private GameObject objetoCandado;    // candado (se muestra si no disponible)

    [Header("Llaves (saldo de ESTA mazmorra)")]
    [Tooltip("Pill del contador de llaves en la tarjeta. Opcional; se oculta si la mazmorra no está disponible.")]
    [SerializeField] private GameObject raizLlaves;
    [SerializeField] private TextMeshProUGUI textoLlaves;
    [Tooltip("Color del número con llaves disponibles (dorado).")]
    [SerializeField] private Color colorLlaves = new Color(1f, 0.85f, 0.3f);
    [Tooltip("Color del número a 0 llaves (pill apagada).")]
    [SerializeField] private Color colorLlavesCero = new Color(1f, 1f, 1f, 0.35f);

    [Header("Arte del jefe (visual, manual por mazmorra)")]
    [Tooltip("Banner superior con el arte del jefe/enemigo de esta mazmorra.")]
    [SerializeField] private Image imagenJefe;
    [Tooltip("Color del arte cuando la mazmorra está disponible.")]
    [SerializeField] private Color colorJefeDisponible = Color.white;
    [Tooltip("Color del arte cuando la mazmorra está sellada/bloqueada.")]
    [SerializeField] private Color colorJefeBloqueada = new Color(0.35f, 0.35f, 0.35f, 1f);

    [Header("Nivel y tipo de recompensa (derivados del controlador)")]
    [SerializeField] private TextMeshProUGUI textoNivel;           // "Nv. X"
    [SerializeField] private TextMeshProUGUI textoTipoRecompensa;  // "Equipamiento" / "Núcleos de datos"

    private ControladorMazmorra controlador;
    private GameManager gameManager;

    private void Awake()
    {
        if (boton != null) boton.onClick.AddListener(Pulsar);
    }

    private void Start()
    {
        controlador = ControladorMazmorra.Instance != null
            ? ControladorMazmorra.Instance
            : FindAnyObjectByType<ControladorMazmorra>();
    }

    private void OnEnable()
    {
        if (controlador == null)
            controlador = ControladorMazmorra.Instance;
        if (controlador != null)
            controlador.OnEstadoCambiado += Refrescar;

        // Las llaves pueden cambiar con la tarjeta a la vista (recompensas de atención).
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        if (gameManager != null) gameManager.OnLlavesCambiadas += Refrescar;

        Refrescar();
    }

    private void OnDisable()
    {
        if (controlador != null)
            controlador.OnEstadoCambiado -= Refrescar;
        if (gameManager != null)
            gameManager.OnLlavesCambiadas -= Refrescar;
    }

    private void Pulsar()
    {
        if (!disponible) return;
        if (pantallaMazmorra != null) pantallaMazmorra.Abrir(idMazmorra);
    }

    private void Refrescar()
    {
        if (boton != null) boton.interactable = disponible;
        if (objetoCandado != null) objetoCandado.SetActive(!disponible);
        if (objetoPill != null) objetoPill.SetActive(disponible);

        if (disponible && textoPill != null && controlador != null)
        {
            int intentos = controlador.IntentosRestantes(idMazmorra);
            textoPill.text = $"Intentos: {intentos}/{controlador.IntentosMaximos()}";
        }

        // Pill de llaves de ESTA mazmorra (dorada con saldo, apagada a 0).
        if (raizLlaves != null) raizLlaves.SetActive(disponible);
        if (disponible && textoLlaves != null && controlador != null)
        {
            long llaves = controlador.LlavesDisponibles(idMazmorra);
            textoLlaves.text = llaves.ToString();
            textoLlaves.color = llaves > 0 ? colorLlaves : colorLlavesCero;
        }

        if (imagenJefe != null)
            imagenJefe.color = disponible ? colorJefeDisponible : colorJefeBloqueada;

        if (controlador != null)
        {
            if (textoNivel != null)
                textoNivel.text = $"Nv. {controlador.NivelABatir(idMazmorra)}";
            if (textoTipoRecompensa != null)
                textoTipoRecompensa.text = controlador.TipoRecompensaDe(idMazmorra).NombreDisplay();
        }
    }
}
