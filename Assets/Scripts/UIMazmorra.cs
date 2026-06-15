using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// UI DE LA MAZMORRA PvE
// · Cablea los botones y textos a ControladorMazmorra (la lógica vive ahí).
// · Selector de nivel con botones −/+ acotado a [1, NivelABatir()].
// · Muestra el resultado de la pelea y, si hubo, la pieza de recompensa.
// Asigna en el inspector todas las referencias marcadas con [SerializeField].
// ─────────────────────────────────────────────────────────────────────────────
public class UIMazmorra : MonoBehaviour
{
    [Header("Lógica")]
    [SerializeField] private ControladorMazmorra controlador; // si null, se busca en escena

    [Header("Estado (textos)")]
    [SerializeField] private TextMeshProUGUI textoNivelABatir;    // "Nivel a batir: N"
    [SerializeField] private TextMeshProUGUI textoNivelSuperado;  // "Máx. superado: M"
    [SerializeField] private TextMeshProUGUI textoIntentos;       // "X / 3"

    [Header("Selector de nivel")]
    [SerializeField] private TextMeshProUGUI textoNivelSeleccionado; // muestra el nivel elegido
    [SerializeField] private Button botonMenos;
    [SerializeField] private Button botonMas;
    [SerializeField] private Button botonPelear;

    [Header("Panel de resultado")]
    [SerializeField] private GameObject panelResultado;          // se activa al pelear
    [SerializeField] private TextMeshProUGUI textoResultado;     // desenlace del combate
    [SerializeField] private TextMeshProUGUI textoRecompensa;    // pieza obtenida (con color de tier)
    [SerializeField] private Button botonCerrarResultado;

    // Nivel elegido en el selector (por defecto, el nivel a batir).
    private int nivelSeleccionado = 1;

    private GameManager gameManager;

    private void Awake()
    {
        if (controlador == null) controlador = FindAnyObjectByType<ControladorMazmorra>();

        // Cableado de botones por código.
        if (botonMenos != null) botonMenos.onClick.AddListener(() => CambiarNivel(-1));
        if (botonMas != null) botonMas.onClick.AddListener(() => CambiarNivel(+1));
        if (botonPelear != null) botonPelear.onClick.AddListener(Pelear);
        if (botonCerrarResultado != null) botonCerrarResultado.onClick.AddListener(CerrarResultado);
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
            controlador.OnEstadoCambiado += RefrescarEstado;
            controlador.OnSinIntentos += AvisarSinIntentos;

            // Al abrir el panel: refresca reset diario y estado.
            controlador.RefrescarEstado();
        }

        // Por defecto, el selector apunta al nivel a batir.
        nivelSeleccionado = NivelABatir();
        if (panelResultado != null) panelResultado.SetActive(false);
        RefrescarEstado();
    }

    private void OnDisable()
    {
        if (controlador != null)
        {
            controlador.OnResultado -= MostrarResultado;
            controlador.OnEstadoCambiado -= RefrescarEstado;
            controlador.OnSinIntentos -= AvisarSinIntentos;
        }
    }

    private int NivelABatir()
    {
        return controlador != null ? controlador.NivelABatir() : 1;
    }

    // ─── Selector de nivel ───────────────────────────────────────────────────
    private void CambiarNivel(int delta)
    {
        nivelSeleccionado = Mathf.Clamp(nivelSeleccionado + delta, 1, NivelABatir());
        RefrescarEstado();
    }

    private void Pelear()
    {
        if (controlador == null) return;
        controlador.IntentarNivel(nivelSeleccionado);
    }

    // ─── Refresco de textos de estado ────────────────────────────────────────
    private void RefrescarEstado()
    {
        int nivelABatir = NivelABatir();
        // El nivel seleccionado nunca debe pasarse del batible.
        nivelSeleccionado = Mathf.Clamp(nivelSeleccionado, 1, nivelABatir);

        if (textoNivelABatir != null)
            textoNivelABatir.text = $"Nivel a batir: {nivelABatir}";
        if (textoNivelSuperado != null)
        {
            int superado = controlador != null ? nivelABatir - 1 : 0;
            textoNivelSuperado.text = $"Máx. superado: {superado}";
        }
        if (textoIntentos != null)
        {
            int intentos = controlador != null ? controlador.IntentosRestantes() : 0;
            textoIntentos.text = $"{intentos} / {ControladorMazmorra.MAX_INTENTOS_MAZMORRA}";
        }
        if (textoNivelSeleccionado != null)
            textoNivelSeleccionado.text = nivelSeleccionado.ToString();

        // Botones del selector: deshabilitar en los topes.
        if (botonMenos != null) botonMenos.interactable = nivelSeleccionado > 1;
        if (botonMas != null) botonMas.interactable = nivelSeleccionado < nivelABatir;
        if (botonPelear != null) botonPelear.interactable = controlador != null && controlador.PuedePelear();
    }

    // ─── Panel de resultado ──────────────────────────────────────────────────
    private void MostrarResultado(ResultadoMazmorra rm)
    {
        if (panelResultado != null) panelResultado.SetActive(true);

        if (textoResultado != null && rm.resultado != null)
        {
            ResultadoCombate r = rm.resultado;
            string ganador = rm.victoria ? "¡VICTORIA!" : "Derrota";
            textoResultado.text =
                $"{ganador}  (nivel {rm.nivel})\n" +
                $"Vida Dios: {Fmt(r.vidaRestanteA)}  ({r.porcentajeVidaA * 100:0.#}%)\n" +
                $"Vida Jefe: {Fmt(r.vidaRestanteB)}  ({r.porcentajeVidaB * 100:0.#}%)\n" +
                $"Duración: {r.duracionSimulada:0.##}s" +
                (r.terminoPorTiempo ? " (por tiempo)" : "");
        }

        // Recompensa: nombre/descr. con color de tier (reutiliza EquipoTextos).
        if (textoRecompensa != null)
        {
            if (rm.recompensa != null)
                textoRecompensa.text = "Recompensa: " + EquipoTextos.Describir(rm.recompensa);
            else
                textoRecompensa.text = "";
        }
    }

    private void AvisarSinIntentos()
    {
        if (panelResultado != null) panelResultado.SetActive(true);
        if (textoResultado != null)
            textoResultado.text = "Sin intentos por hoy.\nVuelve mañana (reset diario).";
        if (textoRecompensa != null) textoRecompensa.text = "";
    }

    private void CerrarResultado()
    {
        if (panelResultado != null) panelResultado.SetActive(false);
    }

    // Usa GameManager.FormatearNumero si hay GameManager; si no, formato simple.
    private string Fmt(double v)
    {
        return gameManager != null ? gameManager.FormatearNumero(v) : v.ToString("0.##");
    }
}
