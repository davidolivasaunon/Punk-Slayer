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
    [SerializeField] private GameObject panelMazmorra;          // la pantalla en sí
    [SerializeField] private TextMeshProUGUI textoNombre;       // "Cámara del Botín"
    [SerializeField] private TextMeshProUGUI textoIntentos;     // pill "3/3"

    [Header("Selector de nivel")]
    [SerializeField] private TextMeshProUGUI textoNivel;        // número grande
    [SerializeField] private TextMeshProUGUI textoEstadoNivel;  // "no superado"/"superado"
    [SerializeField] private Button botonMenos;
    [SerializeField] private Button botonMas;

    [Header("Botón principal")]
    [SerializeField] private Button botonPrincipal;             // Pelear / Barrido
    [SerializeField] private TextMeshProUGUI textoBotonPrincipal;

    [Header("Tabla de botín (mockup 3)")]
    [SerializeField] private Button botonVerBotin;
    [SerializeField] private GameObject panelBotin;
    [SerializeField] private TextMeshProUGUI textoNivelEquipo;  // "~600"
    [SerializeField] private Transform contenedorFilasBotin;    // padre de las filas
    [SerializeField] private UIFilaBotin prefabFilaBotin;       // prefab de fila
    [SerializeField] private Button botonCerrarBotin;

    [Header("Resultado")]
    [SerializeField] private GameObject panelResultado;
    [SerializeField] private TextMeshProUGUI textoResultado;
    [SerializeField] private TextMeshProUGUI textoRecompensa;
    [SerializeField] private Button botonCerrarResultado;

    private int nivelSeleccionado = 1;
    private readonly List<UIFilaBotin> filasBotin = new List<UIFilaBotin>();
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
    }

    // ─── Apertura de la pantalla (la llama el selector de mazmorras) ─────────
    public void Abrir(string id)
    {
        idMazmorra = id;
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
            textoIntentos.text = $"{intentos}/{ControladorMazmorra.MAX_INTENTOS_MAZMORRA}";
        }

        if (textoNivel != null) textoNivel.text = nivelSeleccionado.ToString();

        bool esNuevo = (nivelSeleccionado == nivelABatir);
        if (textoEstadoNivel != null)
            textoEstadoNivel.text = esNuevo ? "no superado" : "superado";

        // El botón principal cambia según el nivel.
        if (textoBotonPrincipal != null)
            textoBotonPrincipal.text = esNuevo ? "Pelear" : "Barrido";

        bool puede = controlador != null && controlador.IntentosRestantes(idMazmorra) > 0;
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
        if (textoNivelEquipo != null) textoNivelEquipo.text = "~" + nivelEquipo;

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

        if (panelResultado != null) panelResultado.SetActive(true);

        if (textoResultado != null)
        {
            switch (rm.tipo)
            {
                case TipoResultadoMazmorra.Victoria:
                    textoResultado.text = $"¡VICTORIA!  (nivel {rm.nivel})\n" + ResumenCombate(rm.resultado);
                    break;
                case TipoResultadoMazmorra.Derrota:
                    textoResultado.text = $"Derrota  (nivel {rm.nivel})\n" + ResumenCombate(rm.resultado);
                    break;
                case TipoResultadoMazmorra.Barrido:
                    textoResultado.text = $"Barrido  (nivel {rm.nivel})\nRecompensa directa, sin combate.";
                    break;
            }
        }

        if (textoRecompensa != null)
        {
            textoRecompensa.text = rm.recompensa != null
                ? "Recompensa: " + EquipoTextos.Describir(rm.recompensa)
                : "";
        }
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
        if (textoResultado != null)
            textoResultado.text = "Sin intentos por hoy.\nVuelve mañana (reset diario).";
        if (textoRecompensa != null) textoRecompensa.text = "";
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
