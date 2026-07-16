using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Mecánica de ATENCIÓN #2: "recompensas por tiempo de sesión activa".
// Una cadena de N recompensas al día. Cada una se desbloquea tras acumular X segundos
// de juego ACTIVO (el temporizador solo corre con el juego abierto en primer plano; no
// avanza offline). Cuando está disponible, la IMAGEN DE RECOMPENSA late y el jugador la
// pulsa para recibir un premio CADA VEZ MAYOR. Las cuentas atrás crecen y suman ~70 min
// de juego activo. Al completar las N del día, muestra la cuenta atrás hasta el reset
// (medianoche UTC), como los intentos de mazmorra.
//
// El widget es un objeto REAL de la escena (persistente, editable, con arte): lo crea la
// herramienta "Punk Slayer/Recompensas/..." dentro de TopHUD (SafeArea) y cablea aquí las
// referencias. Este componente vive EN la raíz del widget. Persistencia: SaveData.cofres.
public class GestorCofresActivos : MonoBehaviour
{
    public static GestorCofresActivos Instance { get; private set; }

    [Header("Referencias (auto en runtime)")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private ActiveSkillManager activeSkillManager;

    [Header("Cadena de recompensas")]
    [Tooltip("Segundos de juego ACTIVO para desbloquear cada recompensa (crecientes, ~70 min en total).")]
    [SerializeField]
    private float[] duracionesSegundos = { 180f, 300f, 360f, 480f, 540f, 540f, 600f, 600f, 600f };

    [Tooltip("Recompensa de cada etapa (misma longitud que las duraciones; crece por etapa). " +
             "Si hay menos entradas que etapas, se usa la última.")]
    [SerializeField]
    private List<EntradaRecompensa> recompensasPorCofre = new List<EntradaRecompensa>
    {
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Nucleos,   cantidadBase = 8,  cantidadPorPiso = 0.5 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Nucleos,   cantidadBase = 14, cantidadPorPiso = 0.8 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Buff,      buffTipo = TipoBuff.Oro,  buffMultiplicador = 2, buffSegundos = 1800 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Equipo,    tierEquipo = TierEquipo.Tier2 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Nucleos,   cantidadBase = 30, cantidadPorPiso = 1.5 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Equipo,    tierEquipo = TierEquipo.Tier3 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Buff,      buffTipo = TipoBuff.Dano, buffMultiplicador = 2, buffSegundos = 1800 },
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.Llave,     cantidadBase = 1 },
        // 9ª y última (decisión 2026-07-16): el premio gordo del día es un Ticket de Arena.
        new EntradaRecompensa { tipo = TipoRecompensaAtencion.TicketArena, cantidadBase = 1 },
    };

    [Header("Iconos de premio (los cablea el menú 'Cablear iconos de loot')")]
    [SerializeField] private IconosRecompensaAtencion iconos = new IconosRecompensaAtencion();

    [Header("Colores de la imagen de recompensa por estado")]
    [SerializeField] private Color colorContando = new Color(1f, 1f, 1f, 0.45f);   // atenuada
    [SerializeField] private Color colorDisponible = Color.white;
    [SerializeField] private Color colorTerminado = new Color(1f, 1f, 1f, 0.22f);

    [Header("UI (la cablea la herramienta de editor)")]
    [SerializeField] private RectTransform raiz;
    [SerializeField] private Button boton;
    [SerializeField] private Image marco;                 // marco/frame estático
    [SerializeField] private Image imagenRecompensa;      // late solo cuando está disponible
    [SerializeField] private PulsadorUI pulsadorRecompensa;
    [SerializeField] private TextMeshProUGUI textoCuenta; // cuenta atrás / "¡Reclama!" / "Vuelve en ..."
    [SerializeField] private TextMeshProUGUI textoTitulo; // "Recompensa n/8"

    // ── Estado persistente ──────────────────────────────────────────────────────
    private CofresActivosSaveData datos = new CofresActivosSaveData();

    // ANTI-WIPE (patrón de GestorEquipoDios/GestorInvestigacion): true cuando el
    // estado en memoria es AUTORITATIVO (se cargó de un save o se confirmó jugador
    // nuevo). Mientras sea false, GameManager.ConstruirSaveData NO lo vuelca:
    // preserva el del guardado previo en vez de escribir el default (etapa 0).
    public bool EstadoCargado { get; private set; }

    private static CofresActivosSaveData estadoPendiente;   // store si el singleton aún no existe al cargar
    private static bool _hayConfirmacionPendiente;

    private float tempReset;

    private int NumCofres => duracionesSegundos != null ? duracionesSegundos.Length : 0;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        if (activeSkillManager == null) activeSkillManager = FindAnyObjectByType<ActiveSkillManager>();

        if (estadoPendiente != null)
        {
            datos = Clonar(estadoPendiente);
            estadoPendiente = null;
            EstadoCargado = true;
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
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        if (raiz == null)
        {
            Debug.LogWarning("[CofresActivos] Widget sin cablear. Usa el menú " +
                             "'Punk Slayer/Recompensas/Crear cofre (en TopHUD)'.");
            return;
        }
        if (boton != null)
        {
            boton.onClick.RemoveListener(IntentarReclamar);
            boton.onClick.AddListener(IntentarReclamar);
        }
        if (pulsadorRecompensa != null) pulsadorRecompensa.enabled = false;
        ComprobarResetDiario();
        RefrescarUI();
    }

    // ── Persistencia (coordinada por GameManager) ────────────────────────────────
    public static void AplicarEstadoCargado(CofresActivosSaveData data)
    {
        if (Instance != null) Instance.ImportarEstado(data);
        else { estadoPendiente = Clonar(data); _hayConfirmacionPendiente = false; }
    }

    // Confirma que el estado ACTUAL en memoria es autoritativo (jugador nuevo /
    // cuenta sin partida previa). Si el singleton aún no existe, se confirma en Awake.
    public static void ConfirmarEstadoCargado()
    {
        if (Instance != null) Instance.EstadoCargado = true;
        else if (estadoPendiente == null) _hayConfirmacionPendiente = true;
    }

    public void ImportarEstado(CofresActivosSaveData data)
    {
        datos = Clonar(data);
        // El estado en memoria pasa a ser AUTORITATIVO: ya se puede persistir.
        EstadoCargado = true;
        ComprobarResetDiario();
        RefrescarUI();
    }

    public CofresActivosSaveData ExportarEstado()
    {
        return Clonar(datos);
    }

    private static CofresActivosSaveData Clonar(CofresActivosSaveData d)
    {
        if (d == null) return new CofresActivosSaveData();
        return new CofresActivosSaveData
        {
            etapaActual = d.etapaActual,
            segundosActivosAcumulados = d.segundosActivosAcumulados,
            fechaReset = d.fechaReset
        };
    }

    // ── Lógica ────────────────────────────────────────────────────────────────────
    private void Update()
    {
        if (raiz == null) return;

        tempReset += Time.deltaTime;
        if (tempReset >= 1f)
        {
            tempReset = 0f;
            if (ComprobarResetDiario()) RefrescarUI();
        }

        // Acumular tiempo de juego ACTIVO hacia la recompensa en curso.
        if (datos.etapaActual < NumCofres && !CofreListo())
        {
            datos.segundosActivosAcumulados += Time.deltaTime;
            if (CofreListo()) RefrescarUI();   // acaba de ponerse disponible
        }

        ActualizarTextoDinamico();
    }

    private bool CofreListo()
    {
        return datos.etapaActual < NumCofres &&
               datos.segundosActivosAcumulados >= DuracionEtapa(datos.etapaActual);
    }

    private bool TodoReclamadoHoy() => datos.etapaActual >= NumCofres;

    private float DuracionEtapa(int etapa)
    {
        if (duracionesSegundos == null || duracionesSegundos.Length == 0) return 300f;
        etapa = Mathf.Clamp(etapa, 0, duracionesSegundos.Length - 1);
        return Mathf.Max(1f, duracionesSegundos[etapa]);
    }

    private EntradaRecompensa RecompensaEtapa(int etapa)
    {
        if (recompensasPorCofre == null || recompensasPorCofre.Count == 0) return null;
        int idx = Mathf.Clamp(etapa, 0, recompensasPorCofre.Count - 1);
        return recompensasPorCofre[idx];
    }

    // true si acaba de resetear.
    private bool ComprobarResetDiario()
    {
        string hoy = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (datos.fechaReset != hoy)
        {
            datos.fechaReset = hoy;
            datos.etapaActual = 0;
            datos.segundosActivosAcumulados = 0;
            if (gameManager != null) gameManager.GuardarPartida();
            return true;
        }
        return false;
    }

    private void IntentarReclamar()
    {
        if (!CofreListo()) return;

        EntradaRecompensa rec = RecompensaEtapa(datos.etapaActual);
        string etq = RecompensasAtencion.Otorgar(rec, gameManager, activeSkillManager);

        datos.etapaActual++;
        datos.segundosActivosAcumulados = 0;

        if (gameManager != null) gameManager.GuardarPartida();

        RefrescarUI();
        MostrarFlotante(etq);
    }

    // ── UI ──────────────────────────────────────────────────────────────────────
    private void RefrescarUI()
    {
        if (raiz == null) return;

        AplicarIconoEtapa();

        if (TodoReclamadoHoy())
        {
            if (pulsadorRecompensa != null) pulsadorRecompensa.enabled = false;
            if (imagenRecompensa != null) imagenRecompensa.color = colorTerminado;
            if (textoTitulo != null) textoTitulo.text = "Recompensas " + NumCofres + "/" + NumCofres;
            if (textoCuenta != null)
            {
                textoCuenta.color = new Color(0.75f, 0.85f, 1f);
                textoCuenta.text = MensajeProximoReset();
            }
            return;
        }

        if (textoTitulo != null) textoTitulo.text = "Recompensa " + (datos.etapaActual + 1) + "/" + NumCofres;

        if (CofreListo())
        {
            if (pulsadorRecompensa != null) pulsadorRecompensa.enabled = true;   // solo la imagen late
            if (imagenRecompensa != null) imagenRecompensa.color = colorDisponible;
            // Disponible: sin texto — el latido de la imagen ya lo comunica.
            if (textoCuenta != null) textoCuenta.text = "";
        }
        else
        {
            if (pulsadorRecompensa != null) pulsadorRecompensa.enabled = false;
            if (imagenRecompensa != null) imagenRecompensa.color = colorContando;
            if (textoCuenta != null)
            {
                textoCuenta.color = Color.white;
                textoCuenta.text = FormatearTiempo(DuracionEtapa(datos.etapaActual) - (float)datos.segundosActivosAcumulados);
            }
        }
    }

    // Pone en la imagen del marco el icono del premio de la etapa en curso (si hay
    // arte). Con todo reclamado se queda el de la última etapa, atenuado. El icono se
    // elige con el tipo PREVISTO (mismos fallbacks a Oro que Otorgar) para no anunciar
    // mecánicas aún bloqueadas cuando el cofre realmente dará oro.
    private void AplicarIconoEtapa()
    {
        if (imagenRecompensa == null || NumCofres == 0) return;

        int etapa = Mathf.Min(datos.etapaActual, NumCofres - 1);
        EntradaRecompensa rec = RecompensaEtapa(etapa);
        Sprite arte = iconos != null
            ? iconos.SpriteDe(rec, RecompensasAtencion.TipoPrevisto(rec, gameManager, activeSkillManager))
            : null;
        if (arte != null) imagenRecompensa.sprite = arte;
    }

    // Refresca el texto que corre cada frame (la cuenta atrás del cofre o la de mañana).
    private void ActualizarTextoDinamico()
    {
        if (textoCuenta == null) return;

        if (TodoReclamadoHoy())
            textoCuenta.text = MensajeProximoReset();
        else if (!CofreListo())
            textoCuenta.text = FormatearTiempo(DuracionEtapa(datos.etapaActual) - (float)datos.segundosActivosAcumulados);
    }

    private string FormatearTiempo(float segundos)
    {
        if (segundos < 0f) segundos = 0f;
        int total = Mathf.CeilToInt(segundos);
        return (total / 60) + ":" + (total % 60).ToString("00");
    }

    // Tiempo hasta el reset diario (próxima medianoche UTC).
    private string MensajeProximoReset()
    {
        DateTime ahora = DateTime.UtcNow;
        TimeSpan restante = ahora.Date.AddDays(1) - ahora;
        return "Vuelve en " + string.Format("{0}:{1:00}:{2:00}",
            (int)restante.TotalHours, restante.Minutes, restante.Seconds);
    }

    private void MostrarFlotante(string texto)
    {
        if (string.IsNullOrEmpty(texto) || raiz == null) return;

        GameObject go = new GameObject("CofreFlotante", typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(raiz, false);
        rt.anchoredPosition = new Vector2(0f, raiz.rect.height * 0.6f);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = texto;
        t.alignment = TextAlignmentOptions.Center;
        t.fontSize = Mathf.Max(18f, raiz.rect.height * 0.18f);
        t.fontStyle = FontStyles.Bold;
        t.color = new Color(1f, 0.95f, 0.6f);
        t.raycastTarget = false;
        StartCoroutine(AnimarFlotante(rt, t));
    }

    private System.Collections.IEnumerator AnimarFlotante(RectTransform rt, TextMeshProUGUI t)
    {
        float dur = 1.2f, e = 0f;
        Vector2 ini = rt.anchoredPosition;
        while (e < dur)
        {
            e += Time.deltaTime;
            float k = e / dur;
            rt.anchoredPosition = ini + new Vector2(0f, 70f * k);
            Color c = t.color; c.a = Mathf.Clamp01(1f - k); t.color = c;
            yield return null;
        }
        Destroy(rt.gameObject);
    }

#if UNITY_EDITOR
    // Construye el contenido del widget (marco + imagen de recompensa + textos) sobre la
    // raíz de este GameObject y cablea las referencias. La invoca la herramienta de
    // editor. El componente debe estar en la raíz del widget (con RectTransform).
    // Estructura: [Título arriba] · [Marco con Imagen de recompensa] · [Cuenta atrás debajo].
    public void ConstruirUI()
    {
        raiz = GetComponent<RectTransform>();
        if (raiz == null) raiz = gameObject.AddComponent<RectTransform>();

        // Image transparente en la raíz: zona de clic amplia (target del botón).
        Image fondoRaiz = GetComponent<Image>();
        if (fondoRaiz == null) fondoRaiz = gameObject.AddComponent<Image>();
        fondoRaiz.color = new Color(0f, 0f, 0f, 0f);
        fondoRaiz.raycastTarget = true;

        boton = GetComponent<Button>();
        if (boton == null) boton = gameObject.AddComponent<Button>();
        boton.transition = Selectable.Transition.None;
        boton.targetGraphic = fondoRaiz;

        for (int i = raiz.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(raiz.GetChild(i).gameObject);

        // Título arriba ("Recompensa n/8").
        textoTitulo = CrearTextoEditor("TextoTitulo", raiz, 0.12f);
        AnclarBanda(textoTitulo.rectTransform, 0.88f, 1f);
        textoTitulo.color = new Color(0.9f, 0.9f, 0.95f);
        textoTitulo.text = "Recompensa 1/" + Mathf.Max(1, NumCofres);

        // Marco (frame estático). Placeholder: rect oscuro; el usuario le pone arte.
        marco = CrearImagenEditor("Marco", raiz);
        AnclarCaja(marco.rectTransform, 0.06f, 0.30f, 0.94f, 0.86f);
        marco.color = new Color(0.12f, 0.12f, 0.16f, 0.85f);

        // Imagen de recompensa dentro del marco (la que LATE cuando está disponible).
        imagenRecompensa = CrearImagenEditor("ImagenRecompensa", marco.rectTransform);
        AnclarCaja(imagenRecompensa.rectTransform, 0.15f, 0.15f, 0.85f, 0.85f);
        imagenRecompensa.color = colorContando;
        pulsadorRecompensa = imagenRecompensa.gameObject.AddComponent<PulsadorUI>();
        pulsadorRecompensa.enabled = false;

        // Cuenta atrás debajo del marco.
        textoCuenta = CrearTextoEditor("TextoCuenta", raiz, 0.18f);
        AnclarBanda(textoCuenta.rectTransform, 0f, 0.26f);
        textoCuenta.text = "0:00";
    }

    private void AnclarBanda(RectTransform rt, float yMin, float yMax)
    {
        rt.anchorMin = new Vector2(0f, yMin);
        rt.anchorMax = new Vector2(1f, yMax);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private void AnclarCaja(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
    {
        rt.anchorMin = new Vector2(xMin, yMin);
        rt.anchorMax = new Vector2(xMax, yMax);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private Image CrearImagenEditor(string nombre, RectTransform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.layer = padre.gameObject.layer;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        rt.pivot = new Vector2(0.5f, 0.5f);
        Image img = go.GetComponent<Image>();
        img.raycastTarget = false;
        img.preserveAspect = true;
        return img;
    }

    private TextMeshProUGUI CrearTextoEditor(string nombre, RectTransform padre, float factor)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.layer = padre.gameObject.layer;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.alignment = TextAlignmentOptions.Center;
        t.enableAutoSizing = false;
        t.fontSize = Mathf.Max(14f, Mathf.Min(padre.rect.width, padre.rect.height) * factor);
        t.fontStyle = FontStyles.Bold;
        t.raycastTarget = false;
        return t;
    }
#endif
}
