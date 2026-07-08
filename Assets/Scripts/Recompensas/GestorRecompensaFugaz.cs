using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Mecánica de ATENCIÓN #1: "recompensa fugaz".
// Cada cierto tiempo aparece un burbuja/botón en la ZONA DEL MONSTRUO durante unos
// segundos. Si el jugador lo pulsa a tiempo, recibe una recompensa aleatoria (oro,
// chatarra, núcleos o la activación gratis de una habilidad). Si no lo pulsa, desaparece.
//
// Este componente vive en un contenedor estirado sobre EnemyArea (SIEMPRE activo, para
// que el temporizador corra aunque el burbuja esté oculto). El burbuja es un objeto REAL
// de la escena (persistente, con arte) e hijo de este contenedor: lo crea la herramienta
// de editor "Punk Slayer/Recompensas/...". Al estar dentro de EnemyArea, cualquier panel
// que se abra lo TAPA (no queda por encima). No se persiste (mecánica de sesión).
public class GestorRecompensaFugaz : MonoBehaviour
{
    public static GestorRecompensaFugaz Instance { get; private set; }

    [Header("Referencias (auto en runtime)")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private ActiveSkillManager activeSkillManager;

    [Header("Frecuencia")]
    [SerializeField] private float intervaloMinSegundos = 90f;
    [SerializeField] private float intervaloMaxSegundos = 210f;
    [Tooltip("Cuánto permanece visible el popup antes de esfumarse (si no se pulsa).")]
    [SerializeField] private float duracionVisibleSegundos = 8f;
    [Tooltip("Si está activo, aparece el primer popup pronto (para probar/enganchar).")]
    [SerializeField] private bool primerPopupRapido = true;

    [Header("Aparición")]
    [Tooltip("Margen (0..0.45) respecto a los bordes de la zona (EnemyArea) donde puede salir.")]
    [SerializeField, Range(0f, 0.45f)] private float margenPantalla = 0.14f;

    [Header("Tabla de recompensas (ponderada)")]
    [SerializeField]
    private List<EntradaRecompensa> tabla = new List<EntradaRecompensa>
    {
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Oro,                peso = 5f, cantidadBase = 40 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Chatarra,           peso = 3f, cantidadBase = 20, cantidadPorPiso = 2 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Nucleos,            peso = 3f, cantidadBase = 5, cantidadPorPiso = 0.5 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.HabilidadAleatoria, peso = 3f },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Buff,               peso = 2f, buffTipo = TipoBuff.Oro, buffMultiplicador = 2, buffSegundos = 180 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Esquirlas,          peso = 1f, cantidadBase = 1, cantidadPorPiso = 0.2 },
    };

    [Header("UI (la cablea la herramienta de editor)")]
    [SerializeField] private RectTransform raiz;      // el burbuja (hijo de este contenedor)
    [SerializeField] private CanvasGroup grupo;
    [SerializeField] private Image fondo;
    [SerializeField] private Image iconoImg;          // opcional, para arte
    [SerializeField] private TextMeshProUGUI etiqueta;
    [SerializeField] private Button boton;

    // ── Estado runtime ────────────────────────────────────────────────────────
    private enum Estado { Oculto, Visible, Reclamado }
    private Estado estado = Estado.Oculto;

    private float tiempoHastaProximo;
    private float tiempoVisibleRestante;
    private float animacion;
    private EntradaRecompensa recompensaPendiente;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        if (activeSkillManager == null) activeSkillManager = FindAnyObjectByType<ActiveSkillManager>();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        if (raiz == null)
        {
            Debug.LogWarning("[RecompensaFugaz] Popup sin cablear. Usa el menú " +
                             "'Punk Slayer/Recompensas/Crear popup (en EnemyArea)'.");
            enabled = false;
            return;
        }
        if (boton != null)
        {
            boton.onClick.RemoveListener(OnClickPopup);
            boton.onClick.AddListener(OnClickPopup);
        }
        ProgramarProximo(primerPopupRapido);
    }

    private void ProgramarProximo(bool rapido)
    {
        estado = Estado.Oculto;
        if (raiz != null) raiz.gameObject.SetActive(false);

        tiempoHastaProximo = rapido
            ? Mathf.Min(15f, intervaloMinSegundos)
            : Random.Range(intervaloMinSegundos, Mathf.Max(intervaloMinSegundos, intervaloMaxSegundos));
    }

    private void Update()
    {
        switch (estado)
        {
            case Estado.Oculto:
                tiempoHastaProximo -= Time.deltaTime;
                if (tiempoHastaProximo <= 0f) MostrarPopup();
                break;

            case Estado.Visible:
                AnimarLatido();
                tiempoVisibleRestante -= Time.deltaTime;
                if (tiempoVisibleRestante <= 0f) ProgramarProximo(false);
                break;

            case Estado.Reclamado:
                AnimarReclamado();
                break;
        }
    }

    private void MostrarPopup()
    {
        if (gameManager == null) { ProgramarProximo(false); return; }

        recompensaPendiente = RecompensasAtencion.TirarPonderada(tabla);
        if (recompensaPendiente == null) { ProgramarProximo(false); return; }

        AplicarAspecto(recompensaPendiente.tipo);
        ColocarAleatorio();

        raiz.localScale = Vector3.one;
        if (grupo != null) grupo.alpha = 1f;
        raiz.gameObject.SetActive(true);

        animacion = 0f;
        tiempoVisibleRestante = duracionVisibleSegundos;
        estado = Estado.Visible;
    }

    // El burbuja se coloca aleatoriamente dentro del contenedor (= EnemyArea).
    private void ColocarAleatorio()
    {
        RectTransform cont = transform as RectTransform;
        if (cont == null) { raiz.anchoredPosition = Vector2.zero; return; }
        Rect r = cont.rect;
        float rangoX = r.width * (0.5f - margenPantalla);
        float rangoY = r.height * (0.5f - margenPantalla);
        raiz.anchoredPosition = new Vector2(Random.Range(-rangoX, rangoX), Random.Range(-rangoY, rangoY));
    }

    private void AplicarAspecto(TipoRecompensaAtencion tipo)
    {
        if (fondo != null) fondo.enabled = true;

        Color color; string simbolo;
        switch (tipo)
        {
            case TipoRecompensaAtencion.Chatarra:
                color = new Color(0.55f, 0.60f, 0.68f); simbolo = "CH"; break;
            case TipoRecompensaAtencion.Nucleos:
                color = new Color(0.20f, 0.80f, 0.90f); simbolo = "Nú"; break;
            case TipoRecompensaAtencion.HabilidadAleatoria:
                color = new Color(0.72f, 0.32f, 0.92f); simbolo = "★"; break;
            default:
                color = new Color(0.96f, 0.76f, 0.16f); simbolo = "₵"; break;
        }

        if (fondo != null) fondo.color = color;

        // Si hay arte en el icono se respeta; si no, se muestra el símbolo de texto.
        bool hayArte = iconoImg != null && iconoImg.sprite != null;
        if (iconoImg != null) iconoImg.enabled = hayArte;
        if (etiqueta != null)
        {
            etiqueta.enabled = true;
            etiqueta.text = hayArte ? "" : simbolo;
            etiqueta.color = Color.white;
            etiqueta.fontSize = Mathf.Max(20f, raiz.rect.height * 0.42f);
        }
    }

    private void AnimarLatido()
    {
        animacion += Time.deltaTime;
        float pulso = 1f + Mathf.Sin(animacion * 6f) * 0.06f;
        raiz.localScale = new Vector3(pulso, pulso, 1f);
        if (grupo != null)
        {
            float t = duracionVisibleSegundos - tiempoVisibleRestante;
            float aIn = Mathf.Clamp01(t / 0.25f);
            float aOut = Mathf.Clamp01(tiempoVisibleRestante / 0.4f);
            grupo.alpha = Mathf.Min(aIn, aOut);
        }
    }

    private void AnimarReclamado()
    {
        animacion += Time.deltaTime;
        raiz.anchoredPosition += new Vector2(0f, 90f * Time.deltaTime);
        if (grupo != null) grupo.alpha = Mathf.Clamp01(1f - animacion / 1.0f);
        float esc = 1f + animacion * 0.4f;
        raiz.localScale = new Vector3(esc, esc, 1f);
        if (animacion >= 1.0f) ProgramarProximo(false);
    }

    private void OnClickPopup()
    {
        if (estado != Estado.Visible) return;

        string etq = RecompensasAtencion.Otorgar(recompensaPendiente, gameManager, activeSkillManager);

        if (fondo != null) fondo.enabled = false;
        if (iconoImg != null) iconoImg.enabled = false;
        if (etiqueta != null)
        {
            etiqueta.enabled = true;
            etiqueta.text = etq;
            etiqueta.fontSize = Mathf.Max(16f, raiz.rect.height * 0.28f);
            etiqueta.color = new Color(1f, 0.95f, 0.6f);
        }

        if (gameManager != null) gameManager.GuardarPartida();

        animacion = 0f;
        estado = Estado.Reclamado;
    }

#if UNITY_EDITOR
    // Construye el burbuja como hijo de este contenedor y cablea las referencias.
    // La invoca la herramienta de editor. El componente vive en el contenedor (estirado
    // sobre EnemyArea), NO en el burbuja.
    public void ConstruirUI(float tamanoPx)
    {
        // Limpia burbuja previo.
        RectTransform cont = GetComponent<RectTransform>();
        if (cont == null) cont = gameObject.AddComponent<RectTransform>();
        for (int i = cont.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(cont.GetChild(i).gameObject);

        GameObject vis = new GameObject("PopupVisual",
            typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button));
        vis.layer = gameObject.layer;
        raiz = vis.GetComponent<RectTransform>();
        raiz.SetParent(cont, false);
        raiz.sizeDelta = new Vector2(tamanoPx, tamanoPx);
        raiz.anchorMin = raiz.anchorMax = new Vector2(0.5f, 0.5f);
        raiz.pivot = new Vector2(0.5f, 0.5f);
        raiz.anchoredPosition = Vector2.zero;

        grupo = vis.GetComponent<CanvasGroup>();
        fondo = vis.GetComponent<Image>();
        fondo.color = new Color(0.96f, 0.76f, 0.16f);
        fondo.raycastTarget = true;

        boton = vis.GetComponent<Button>();
        boton.transition = Selectable.Transition.None;

        // Icono (arte opcional).
        GameObject ic = new GameObject("Icono", typeof(RectTransform), typeof(Image));
        ic.layer = gameObject.layer;
        RectTransform icRt = ic.GetComponent<RectTransform>();
        icRt.SetParent(raiz, false);
        icRt.sizeDelta = new Vector2(tamanoPx * 0.55f, tamanoPx * 0.55f);
        icRt.anchorMin = icRt.anchorMax = new Vector2(0.5f, 0.5f);
        icRt.pivot = new Vector2(0.5f, 0.5f);
        icRt.anchoredPosition = Vector2.zero;
        iconoImg = ic.GetComponent<Image>();
        iconoImg.raycastTarget = false;
        iconoImg.preserveAspect = true;
        iconoImg.enabled = false;

        // Etiqueta (símbolo / recompensa).
        GameObject et = new GameObject("Etiqueta", typeof(RectTransform));
        et.layer = gameObject.layer;
        RectTransform etRt = et.GetComponent<RectTransform>();
        etRt.SetParent(raiz, false);
        etRt.anchorMin = Vector2.zero; etRt.anchorMax = Vector2.one;
        etRt.offsetMin = Vector2.zero; etRt.offsetMax = Vector2.zero;
        etiqueta = et.AddComponent<TextMeshProUGUI>();
        etiqueta.alignment = TextAlignmentOptions.Center;
        etiqueta.enableAutoSizing = false;
        etiqueta.fontSize = tamanoPx * 0.42f;
        etiqueta.fontStyle = FontStyles.Bold;
        etiqueta.raycastTarget = false;
        etiqueta.text = "₵";

        vis.SetActive(false);
    }
#endif
}
