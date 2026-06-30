using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// PANEL DE UN ÁRBOL DE INVESTIGACIÓN  (una CATEGORÍA, en forma de MAPA)
// · Coloca cada nodo según su 'posicion' de rejilla (columna = rama/tema, fila = anillo).
// · Dibujo limpio (sin diagonales): conectores VERTICALES dentro de cada columna y,
//   para las puertas Overclock (nodos con efecto Ninguno), una BARRA ancha que separa
//   los anillos. La barra es un botón: al pulsarla se investiga como cualquier nodo.
// · El lienzo se auto-dimensiona al contenido: mételo como Content de un ScrollRect
//   con horizontal=ON y vertical=ON para recorrerlo en cualquier dirección.
// · Conectores y barras cambian de color según el estado (desbloqueado/aplicado).
// La lógica (niveles, prerrequisitos, compra) vive en GestorInvestigacion.
// ─────────────────────────────────────────────────────────────────────────────
public class UIPanelInvestigacion : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameManager gameManager;
    [Tooltip("Categoría/árbol que muestra este panel.")]
    [SerializeField] private CategoriaInvestigacion categoria = CategoriaInvestigacion.Global;

    [Header("Cabecera")]
    [SerializeField] private TextMeshProUGUI textoNucleos;

    [Header("Lienzo (Content del ScrollRect)")]
    [Tooltip("RectTransform grande que contiene nodos y líneas; es el Content del ScrollRect. Se auto-dimensiona.")]
    [SerializeField] private RectTransform lienzo;
    [Tooltip("Padre de los nodos. Si se deja vacío, se usa el lienzo.")]
    [SerializeField] private Transform contenedorNodos;
    [Tooltip("Padre de las líneas (se ponen detrás de los nodos). Si se deja vacío, se usa el lienzo.")]
    [SerializeField] private Transform contenedorLineas;

    [Header("Prefabs")]
    [SerializeField] private UINodoInvestigacion prefabNodo;
    [Tooltip("Prefab de una línea: un RectTransform con Image (recto, pivote/anclas al centro).")]
    [SerializeField] private RectTransform prefabLinea;

    [Header("Popup de detalle")]
    [Tooltip("Popup que muestra info, coste y botones al pulsar un nodo. Puede ser compartido por todos los paneles.")]
    [SerializeField] private UIPopupDetalleInvestigacion popupDetalle;

    [Header("Distribución")]
    [Tooltip("Píxeles por unidad de rejilla (x = entre columnas, y = entre filas).")]
    [SerializeField] private Vector2 espaciado = new Vector2(200f, 170f);
    [Tooltip("Tamaño en píxeles que se fuerza a cada nodo.")]
    [SerializeField] private Vector2 tamanoNodo = new Vector2(150f, 150f);
    [Tooltip("Margen extra alrededor del árbol al dimensionar el lienzo.")]
    [SerializeField] private Vector2 margen = new Vector2(120f, 120f);
    [SerializeField] private float grosorLinea = 6f;

    [Header("Color de las líneas")]
    [SerializeField] private Color colorLineaDesbloqueada = new Color(0.31f, 0.78f, 1f, 1f);
    [SerializeField] private Color colorLineaBloqueada = new Color(1f, 1f, 1f, 0.18f);

    [Header("Vista (scroll y zoom)")]
    [Tooltip("ScrollRect que contiene el lienzo. Si se deja vacío, se busca en el padre del lienzo.")]
    [SerializeField] private ScrollRect scrollRect;
    [Tooltip("Al abrir, coloca la vista en la esquina SUPERIOR-IZQUIERDA (primer anillo).")]
    [SerializeField] private bool empezarArribaIzquierda = true;
    [Tooltip("Permite hacer zoom con la rueda del ratón (PC) y pellizco de dos dedos (móvil).")]
    [SerializeField] private bool permitirZoom = true;
    [SerializeField] private float zoomMin = 0.5f;
    [SerializeField] private float zoomMax = 1.5f;
    [SerializeField] private float zoomInicial = 1f;
    [Tooltip("Cuánto cambia el zoom por 'muesca' de rueda.")]
    [SerializeField] private float velocidadZoomRueda = 0.1f;
    [Tooltip("Cuánto cambia el zoom por píxel de pellizco.")]
    [SerializeField] private float velocidadZoomPellizco = 0.005f;

    private float zoomActual = 1f;
    private float distanciaPellizcoPrevia = -1f;

    [Header("Barras Overclock (puertas)")]
    [Tooltip("Alto en píxeles de la barra ancha que separa cada anillo.")]
    [SerializeField] private float alturaBarra = 54f;
    [SerializeField] private Color colorBarraBloqueada = new Color(0.12f, 0.14f, 0.20f, 0.96f);
    [SerializeField] private Color colorBarraDisponible = new Color(0.20f, 0.50f, 0.80f, 1f);
    [SerializeField] private Color colorBarraAplicada = new Color(0.16f, 0.42f, 0.30f, 1f);

    // Una conexión vertical dibujada: línea + id del nodo inferior (para iluminarla
    // cuando esa rama está desbloqueada).
    private class Conector
    {
        public Image imagen;
        public string idResaltado;
    }

    // Una puerta Overclock pintada como barra ancha (botón que abre el popup).
    private class Barra
    {
        public Image fondo;
        public Image acentoSup;   // filo de neón superior
        public Image acentoInf;   // filo de neón inferior
        public Image iconoIzq;    // icono Overclock (izquierda)
        public Image iconoDer;    // icono Overclock (derecha, en espejo)
        public TextMeshProUGUI etiqueta;
        public NodoInvestigacion nodo;
        public RectTransform rt;
    }

    private readonly List<UINodoInvestigacion> tarjetas = new List<UINodoInvestigacion>();
    private readonly List<Conector> conectores = new List<Conector>();
    private readonly List<Barra> barras = new List<Barra>();
    private readonly Dictionary<string, RectTransform> rectsPorId = new Dictionary<string, RectTransform>();

    private void Awake()
    {
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        if (contenedorNodos == null) contenedorNodos = lienzo;
        if (contenedorLineas == null) contenedorLineas = lienzo;
        if (scrollRect == null && lienzo != null) scrollRect = lienzo.GetComponentInParent<ScrollRect>();

        // Con zoom activo, la rueda del ratón hace ZOOM (no scroll); el arrastre sigue desplazando.
        if (scrollRect != null && permitirZoom) scrollRect.scrollSensitivity = 0f;
    }

    // Abrir/Cerrar para cablear desde botones (mismo idiom que UIRanking/UISelectorAvatar).
    // Al activarse, OnEnable reconstruye/refresca el árbol.
    public void Abrir() { gameObject.SetActive(true); }
    public void Cerrar() { gameObject.SetActive(false); }

    // La invoca un nodo al ser pulsado: abre el popup de detalle con ese nodo.
    public void AbrirDetalle(NodoInvestigacion nodo)
    {
        if (popupDetalle != null) popupDetalle.Mostrar(nodo);
    }

    private void OnEnable()
    {
        ConstruirSiHaceFalta();
        if (GestorInvestigacion.Instance != null)
            GestorInvestigacion.Instance.OnCambiado += ActualizarPanel;
        ActualizarPanel();

        // Coloca la vista (zoom inicial + esquina sup-izq) tras un frame, cuando el
        // ScrollRect ya ha medido el lienzo. Solo si el objeto está activo en jerarquía.
        if (isActiveAndEnabled) StartCoroutine(ColocarVistaAlInicio());
    }

    private void OnDisable()
    {
        if (GestorInvestigacion.Instance != null)
            GestorInvestigacion.Instance.OnCambiado -= ActualizarPanel;
        distanciaPellizcoPrevia = -1f;
    }

    // Zoom: rueda del ratón (PC) y pellizco de dos dedos (móvil). El arrastre del
    // ScrollRect sigue funcionando para desplazarse por el mapa.
    private void Update()
    {
        if (!permitirZoom || lienzo == null) return;

        // PC: rueda del ratón.
        Mouse raton = Mouse.current;
        if (raton != null)
        {
            float rueda = raton.scroll.ReadValue().y;
            if (Mathf.Abs(rueda) > 0.01f)
                AplicarZoom(zoomActual + Mathf.Sign(rueda) * velocidadZoomRueda);
        }

        // Móvil: pellizco con dos dedos (variación de la distancia entre ellos).
        Touchscreen tactil = Touchscreen.current;
        if (tactil != null)
        {
            Vector2 a = Vector2.zero, b = Vector2.zero;
            int dedos = 0;
            var toques = tactil.touches;
            for (int i = 0; i < toques.Count && dedos < 2; i++)
            {
                if (!toques[i].press.isPressed) continue;
                Vector2 p = toques[i].position.ReadValue();
                if (dedos == 0) a = p; else b = p;
                dedos++;
            }

            if (dedos >= 2)
            {
                float dist = Vector2.Distance(a, b);
                if (distanciaPellizcoPrevia > 0f)
                    AplicarZoom(zoomActual + (dist - distanciaPellizcoPrevia) * velocidadZoomPellizco);
                distanciaPellizcoPrevia = dist;
            }
            else distanciaPellizcoPrevia = -1f;
        }
    }

    // Espera un frame (a que el ScrollRect mida el lienzo) y coloca la vista: aplica el
    // zoom inicial y, si procede, la sitúa en la esquina superior-izquierda.
    private IEnumerator ColocarVistaAlInicio()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();

        zoomActual = -1f;            // fuerza que AplicarZoom recalcule
        AplicarZoom(zoomInicial);

        if (empezarArribaIzquierda && scrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            if (scrollRect.horizontal) scrollRect.horizontalNormalizedPosition = 0f; // izquierda
            if (scrollRect.vertical) scrollRect.verticalNormalizedPosition = 1f;     // arriba
        }
    }

    // Escala el lienzo (Content) manteniendo aproximadamente la zona visible. El
    // ScrollRect respeta el localScale al calcular sus límites de desplazamiento.
    private void AplicarZoom(float objetivo)
    {
        float z = Mathf.Clamp(objetivo, zoomMin, zoomMax);
        if (Mathf.Approximately(z, zoomActual) || lienzo == null) return;

        Vector2 norm = scrollRect != null ? scrollRect.normalizedPosition : Vector2.zero;
        zoomActual = z;
        lienzo.localScale = new Vector3(z, z, 1f);

        if (scrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.normalizedPosition = norm; // conserva la zona que estabas mirando
        }
    }

    public void ConstruirSiHaceFalta()
    {
        if (GestorInvestigacion.Instance == null) return;
        if (lienzo == null || prefabNodo == null) return;
        if (tarjetas.Count > 0 || barras.Count > 0) return;

        List<NodoInvestigacion> nodos = GestorInvestigacion.Instance.ObtenerNodosDeCategoria(categoria);
        if (nodos.Count == 0) return;

        // 0) Fondo invisible que capta el ARRASTRE en todo el mapa. Sin esto, el
        //    ScrollRect solo se movería al agarrar un nodo; el espacio vacío entre
        //    nodos no recibiría el drag y el mapa parecería "atascado".
        AsegurarFondoRaycast();

        // 1) Posiciones de rejilla → píxeles, centradas en el lienzo.
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        Dictionary<string, Vector2> posPorId = new Dictionary<string, Vector2>();

        for (int i = 0; i < nodos.Count; i++)
        {
            NodoInvestigacion n = nodos[i];
            if (n == null || string.IsNullOrWhiteSpace(n.id)) continue;
            // Fila crece hacia ABAJO (y negativa), columna hacia la derecha.
            Vector2 raw = new Vector2(n.posicion.x * espaciado.x, -n.posicion.y * espaciado.y);
            posPorId[n.id] = raw;
            min = Vector2.Min(min, raw);
            max = Vector2.Max(max, raw);
        }

        Vector2 centro = (min + max) * 0.5f;

        // 2) Instancia: cofres (mejoras) y BARRAS (puertas Overclock, efecto Ninguno).
        for (int i = 0; i < nodos.Count; i++)
        {
            NodoInvestigacion n = nodos[i];
            if (n == null || string.IsNullOrWhiteSpace(n.id) || !posPorId.ContainsKey(n.id)) continue;

            if (EsPuerta(n))
            {
                // La puerta se pinta como barra ancha centrada (su ancho se fija en el paso 5).
                CrearBarra(n, posPorId[n.id].y - centro.y);
                continue;
            }

            UINodoInvestigacion tarjeta = Instantiate(prefabNodo, contenedorNodos);
            tarjeta.Configurar(this, n);

            RectTransform rt = (RectTransform)tarjeta.transform;
            AnclarAlCentro(rt);
            rt.sizeDelta = tamanoNodo;
            rt.anchoredPosition = posPorId[n.id] - centro;

            tarjetas.Add(tarjeta);
            rectsPorId[n.id] = rt;
        }

        // 3) Conectores VERTICALES por columna: une cada cofre con el de arriba de su
        //    misma columna (rama). Sin diagonales; las barras los cruzan como divisores.
        if (prefabLinea != null)
        {
            Dictionary<int, List<NodoInvestigacion>> porColumna = new Dictionary<int, List<NodoInvestigacion>>();
            for (int i = 0; i < nodos.Count; i++)
            {
                NodoInvestigacion n = nodos[i];
                if (n == null || EsPuerta(n) || !rectsPorId.ContainsKey(n.id)) continue;
                if (!porColumna.TryGetValue(n.posicion.x, out List<NodoInvestigacion> lista))
                {
                    lista = new List<NodoInvestigacion>();
                    porColumna[n.posicion.x] = lista;
                }
                lista.Add(n);
            }

            foreach (KeyValuePair<int, List<NodoInvestigacion>> par in porColumna)
            {
                List<NodoInvestigacion> col = par.Value;
                col.Sort((a, b) => a.posicion.y.CompareTo(b.posicion.y)); // de arriba (fila menor) a abajo
                for (int k = 0; k + 1 < col.Count; k++)
                {
                    RectTransform arriba = rectsPorId[col[k].id];
                    RectTransform abajo = rectsPorId[col[k + 1].id];
                    CrearLinea(arriba.anchoredPosition, abajo.anchoredPosition, col[k + 1].id);
                }
            }
        }

        // 4) Dimensiona el lienzo para que el ScrollRect lo recorra entero.
        // IMPORTANTE: forzamos anclas/pivote al centro para que sizeDelta sea TAMAÑO
        // ABSOLUTO. Si el lienzo está en 'stretch' (anclado a los bordes), sizeDelta
        // se interpretaría como margen y el árbol saldría diminuto y descentrado.
        lienzo.anchorMin = lienzo.anchorMax = lienzo.pivot = new Vector2(0.5f, 0.5f);
        float ancho = (max.x - min.x) + tamanoNodo.x + margen.x * 2f;
        float alto = (max.y - min.y) + tamanoNodo.y + margen.y * 2f;
        lienzo.sizeDelta = new Vector2(Mathf.Max(ancho, tamanoNodo.x), Mathf.Max(alto, tamanoNodo.y));
        lienzo.anchoredPosition = Vector2.zero;

        // 5) Las barras Overclock ocupan todo el ancho útil del lienzo.
        float anchoBarra = lienzo.sizeDelta.x - margen.x * 2f;
        for (int i = 0; i < barras.Count; i++)
        {
            Barra b = barras[i];
            if (b == null || b.rt == null) continue;
            b.rt.sizeDelta = new Vector2(Mathf.Max(anchoBarra, tamanoNodo.x), alturaBarra);
            b.rt.anchoredPosition = new Vector2(0f, b.rt.anchoredPosition.y);
        }
    }

    private void CrearLinea(Vector2 a, Vector2 b, string idResaltado)
    {
        RectTransform linea = Instantiate(prefabLinea, contenedorLineas);
        AnclarAlCentro(linea);

        Vector2 dir = b - a;
        float largo = dir.magnitude;
        linea.sizeDelta = new Vector2(largo, grosorLinea);
        linea.anchoredPosition = (a + b) * 0.5f;
        linea.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        linea.SetAsFirstSibling(); // detrás de los nodos

        Image img = linea.GetComponent<Image>();
        if (img != null) conectores.Add(new Conector { imagen = img, idResaltado = idResaltado });
    }

    // Una puerta Overclock es un nodo sin bonus (efecto Ninguno): se pinta como barra.
    private static bool EsPuerta(NodoInvestigacion n)
    {
        return n != null && n.tipoEfecto == TipoEfectoInvestigacion.Ninguno;
    }

    // Crea la barra ancha de una puerta Overclock. Es un botón: al pulsarla abre el
    // popup para investigarla, igual que un nodo. El ancho definitivo se fija en el paso 5.
    // Estética: panel redondeado + filos de neón arriba/abajo + icono Overclock a los
    // lados (espejo) + etiqueta en mayúsculas con espaciado. Los colores los pone ActualizarPanel.
    private void CrearBarra(NodoInvestigacion nodo, float y)
    {
        GameObject go = new GameObject("BarraOverclock",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(contenedorNodos, false);
        AnclarAlCentro(rt);
        rt.sizeDelta = new Vector2(tamanoNodo.x, alturaBarra);
        rt.anchoredPosition = new Vector2(0f, y);

        Image fondo = go.GetComponent<Image>();
        fondo.color = colorBarraBloqueada;
        fondo.sprite = SpriteRedondeado();   // esquinas redondeadas (sliced)
        fondo.type = Image.Type.Sliced;

        Button boton = go.GetComponent<Button>();
        boton.targetGraphic = fondo;
        NodoInvestigacion captura = nodo;
        boton.onClick.AddListener(() => AbrirDetalle(captura));

        // Filos de neón (acentos "tech") arriba y abajo.
        Image acentoSup = CrearFiloBarra(rt, "AcentoSup", true);
        Image acentoInf = CrearFiloBarra(rt, "AcentoInf", false);

        // Icono Overclock a ambos lados; el derecho en espejo. Usa el icono del nodo.
        Image iconoIzq = CrearIconoBarra(rt, "IconoIzq", nodo.icono, true);
        Image iconoDer = CrearIconoBarra(rt, "IconoDer", nodo.icono, false);

        // Etiqueta central (deja hueco a los iconos laterales).
        GameObject txt = new GameObject("Etiqueta", typeof(RectTransform), typeof(CanvasRenderer));
        RectTransform trt = (RectTransform)txt.transform;
        trt.SetParent(rt, false);
        trt.anchorMin = new Vector2(0.20f, 0f); trt.anchorMax = new Vector2(0.80f, 1f);
        trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;

        TextMeshProUGUI etiqueta = txt.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) etiqueta.font = TMP_Settings.defaultFontAsset;
        etiqueta.alignment = TextAlignmentOptions.Center;
        etiqueta.enableAutoSizing = true;
        etiqueta.fontSizeMin = 10f;
        etiqueta.fontSizeMax = 22f;
        etiqueta.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
        etiqueta.characterSpacing = 5f;
        etiqueta.color = Color.white;
        etiqueta.raycastTarget = false;
        etiqueta.text = nodo.nombre;

        barras.Add(new Barra
        {
            fondo = fondo, acentoSup = acentoSup, acentoInf = acentoInf,
            iconoIzq = iconoIzq, iconoDer = iconoDer,
            etiqueta = etiqueta, nodo = nodo, rt = rt
        });
    }

    // Sprite redondeado integrado de Unity (UISprite), cacheado. Sirve para dar
    // esquinas redondeadas a la barra usando Image.Type.Sliced.
    private static Sprite spriteRedondeadoCache;
    private static Sprite SpriteRedondeado()
    {
        if (spriteRedondeadoCache == null)
            spriteRedondeadoCache = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
        return spriteRedondeadoCache;
    }

    // Filo fino horizontal (acento de neón) pegado al borde superior o inferior.
    private Image CrearFiloBarra(RectTransform parent, string nombre, bool arriba)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.04f, arriba ? 0.84f : 0.08f);
        rt.anchorMax = new Vector2(0.96f, arriba ? 0.92f : 0.16f);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        Image img = go.GetComponent<Image>();
        img.color = colorLineaDesbloqueada;
        img.raycastTarget = false;
        return img;
    }

    // Icono cuadrado del nodo a un lado de la barra (el derecho se voltea en espejo).
    private Image CrearIconoBarra(RectTransform parent, string nombre, Sprite sprite, bool izquierda)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(izquierda ? 0.02f : 0.86f, 0.16f);
        rt.anchorMax = new Vector2(izquierda ? 0.14f : 0.98f, 0.84f);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.enabled = sprite != null;            // sin icono asignado → no se dibuja
        if (!izquierda) rt.localScale = new Vector3(-1f, 1f, 1f);
        return img;
    }

    private static void AnclarAlCentro(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
    }

    // Crea (una sola vez) un Image transparente que rellena el lienzo y es raycast
    // target, para que el ScrollRect reciba el arrastre en cualquier punto del mapa,
    // no solo encima de un nodo. Va detrás de todo (no tapa nodos ni líneas).
    private void AsegurarFondoRaycast()
    {
        if (lienzo == null || lienzo.Find("FondoRaycast") != null) return;

        GameObject go = new GameObject("FondoRaycast", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(lienzo, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.SetAsFirstSibling();

        Image img = go.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f); // invisible
        img.raycastTarget = true;              // pero capta el arrastre del ScrollRect
    }

    public void ActualizarPanel()
    {
        GestorInvestigacion gestor = GestorInvestigacion.Instance;

        if (textoNucleos != null && gameManager != null)
            textoNucleos.text = $"Núcleos: {gameManager.FormatearNumero(gameManager.ObtenerNucleos())}";

        for (int i = 0; i < tarjetas.Count; i++)
            if (tarjetas[i] != null) tarjetas[i].Actualizar();

        if (gestor != null)
        {
            // Ilumina cada conector cuando su nodo inferior ya está desbloqueado.
            for (int i = 0; i < conectores.Count; i++)
            {
                Conector c = conectores[i];
                if (c == null || c.imagen == null) continue;
                c.imagen.color = gestor.EstaDesbloqueado(c.idResaltado) ? colorLineaDesbloqueada : colorLineaBloqueada;
            }

            // Estado de cada barra Overclock: bloqueada / disponible / investigando / aplicada.
            for (int i = 0; i < barras.Count; i++)
            {
                Barra b = barras[i];
                if (b == null || b.fondo == null || b.nodo == null) continue;

                bool desbloqueada = gestor.EstaDesbloqueado(b.nodo.id);
                bool aplicada = gestor.ObtenerNivel(b.nodo.id) > 0;
                bool investigando = gestor.EstaInvestigando(b.nodo.id);

                b.fondo.color = !desbloqueada ? colorBarraBloqueada
                    : (aplicada ? colorBarraAplicada : colorBarraDisponible);

                // Filos de neón: apagados si bloqueada, verdes si aplicada, cian si disponible.
                Color acento = !desbloqueada ? new Color(1f, 1f, 1f, 0.12f)
                    : aplicada ? new Color(0.40f, 0.95f, 0.60f, 1f)
                    : colorLineaDesbloqueada;
                if (b.acentoSup != null) b.acentoSup.color = acento;
                if (b.acentoInf != null) b.acentoInf.color = acento;

                // Iconos: brillantes si la puerta está desbloqueada, atenuados si no.
                Color tintIcono = desbloqueada ? Color.white : new Color(1f, 1f, 1f, 0.25f);
                if (b.iconoIzq != null) b.iconoIzq.color = tintIcono;
                if (b.iconoDer != null) b.iconoDer.color = tintIcono;

                if (b.etiqueta != null)
                {
                    string estado = aplicada ? "aplicado"
                        : investigando ? "investigando…"
                        : desbloqueada ? "disponible" : "bloqueado";
                    b.etiqueta.text = b.nodo.nombre + "  ·  " + estado;
                }
            }
        }
    }
}
