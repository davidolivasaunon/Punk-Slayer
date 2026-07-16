using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Mecánica de ATENCIÓN #1: "recompensa fugaz".
// Cada cierto tiempo aparece un burbuja/botón en la ZONA DEL MONSTRUO durante unos
// segundos. Si el jugador lo pulsa a tiempo, recibe una recompensa aleatoria (oro,
// chatarra, núcleos o la activación gratis de una habilidad). Si no lo pulsa, desaparece.
//
// El popup NO enseña el premio: es SIEMPRE la misma baliza de misterio (así todos los
// popups valen la pena pulsarse y la silueta se reconoce al instante). El icono del
// premio se revela al reclamar, durante la animación de salida.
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
    // Calibrada MUY por debajo de la cadena de cofres (que da 1 run / 0.5 runs / 1 Purga,
    // pero solo una vez al día): el popup sale cada pocos minutos. Chatarra/Núcleos/
    // Esquirlas van ligadas a su fuente (mejor nivel de mazmorra o Purga del piso máx).
    // En Esquirlas, cantidadBase solo alimenta el fallback a Oro pre-piso-100
    // (80 × 0.25 = oro de 20 enemigos, el mismo premio que la entrada de Oro).
    // Las tres RARAS del final (llaves y ticket, decisión 2026-07-16) salen 1/50
    // cada una: peso 0.36 ≈ 17/47 sobre la suma 17 del resto. El menú "Añadir
    // loot raro" recalcula el peso exacto contra la tabla REAL de la escena.
    [SerializeField]
    private List<EntradaRecompensa> tabla = new List<EntradaRecompensa>
    {
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Oro,                peso = 5f, cantidadBase = 20 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Chatarra,           peso = 3f, ligarAFuente = true, multiplicador = 0.15 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Nucleos,            peso = 3f, ligarAFuente = true, multiplicador = 0.1 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.HabilidadAleatoria, peso = 3f },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Buff,               peso = 1f, buffTipo = TipoBuff.Oro,  buffMultiplicador = 2, buffSegundos = 600 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Buff,               peso = 1f, buffTipo = TipoBuff.Dano, buffMultiplicador = 2, buffSegundos = 600 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Esquirlas,          peso = 1f, cantidadBase = 80, ligarAFuente = true, multiplicador = 0.25 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Llave,              peso = 0.36f, cantidadBase = 1, idMazmorraLlave = ControladorMazmorra.ID_EQUIPO },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Llave,              peso = 0.36f, cantidadBase = 1, idMazmorraLlave = ControladorMazmorra.ID_NUCLEOS },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.TicketArena,        peso = 0.36f, cantidadBase = 1 },
    };

    [Header("Iconos de premio, solo para la revelación (menú 'Cablear iconos de loot')")]
    [SerializeField] private IconosRecompensaAtencion iconos = new IconosRecompensaAtencion();

    [Header("Aspecto (baliza de misterio)")]
    [Tooltip("Arte de la baliza (siempre la misma; el premio es sorpresa hasta reclamarlo). Sin arte: color plano + '?'.")]
    [SerializeField] private Sprite spriteBaliza;
    [Tooltip("Tinte del fondo cuando no hay arte de baliza.")]
    [SerializeField] private Color colorBaliza = new Color(0.96f, 0.76f, 0.16f);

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

    // 'forzada' (solo pruebas): fija el premio en vez de tirar la tabla.
    private void MostrarPopup(EntradaRecompensa forzada = null)
    {
        if (gameManager == null) { ProgramarProximo(false); return; }

        recompensaPendiente = forzada ?? RecompensasAtencion.TirarPonderada(tabla);
        if (recompensaPendiente == null) { ProgramarProximo(false); return; }

        AplicarAspectoBaliza();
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

    // Aspecto FIJO: baliza de misterio con '?'. Con arte, la baliza va al fondo y el
    // '?' se posa en su centro hueco; sin arte, color plano. El premio no se enseña
    // aquí a propósito: se revela en OnClickPopup.
    private void AplicarAspectoBaliza()
    {
        bool hayArte = spriteBaliza != null;
        if (fondo != null)
        {
            fondo.enabled = true;
            fondo.sprite = hayArte ? spriteBaliza : null;
            fondo.color = hayArte ? Color.white : colorBaliza;
            fondo.preserveAspect = true;
        }
        if (iconoImg != null) { iconoImg.enabled = false; iconoImg.sprite = null; }
        if (etiqueta != null)
        {
            etiqueta.enabled = true;
            etiqueta.text = "?";
            etiqueta.alignment = TextAlignmentOptions.Center;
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

        TipoRecompensaAtencion tipoReal;
        string etq = RecompensasAtencion.Otorgar(recompensaPendiente, gameManager, activeSkillManager,
                                                 out tipoReal);

        // Revelación: la baliza desaparece y se descubre el premio (icono + etiqueta)
        // mientras sube y se desvanece. El icono es el del premio REALMENTE entregado
        // (los fallbacks de Otorgar pueden convertir la tirada en Oro).
        Sprite arte = iconos != null ? iconos.SpriteDe(recompensaPendiente, tipoReal) : null;
        if (fondo != null) fondo.enabled = false;
        if (iconoImg != null)
        {
            iconoImg.sprite = arte;
            iconoImg.enabled = arte != null;
        }
        if (etiqueta != null)
        {
            etiqueta.enabled = true;
            etiqueta.text = etq;
            etiqueta.alignment = arte != null ? TextAlignmentOptions.Bottom : TextAlignmentOptions.Center;
            etiqueta.fontSize = Mathf.Max(16f, raiz.rect.height * (arte != null ? 0.20f : 0.28f));
            etiqueta.color = new Color(1f, 0.95f, 0.6f);
        }

        if (gameManager != null) gameManager.GuardarPartida();

        animacion = 0f;
        estado = Estado.Reclamado;
    }

#if UNITY_EDITOR
    // ── Solo pruebas (las usa la ventana Punk Slayer/Recompensas/Probador) ───
    public List<EntradaRecompensa> DebugTabla => tabla;

    // Hace aparecer el popup YA; con 'entrada' fija el premio (null = tirada normal).
    public void DebugForzarPopup(EntradaRecompensa entrada)
    {
        MostrarPopup(entrada);
    }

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
        etiqueta.text = "?";

        vis.SetActive(false);
    }
#endif
}
