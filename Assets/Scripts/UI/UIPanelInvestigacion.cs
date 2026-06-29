using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// PANEL DE UN ÁRBOL DE INVESTIGACIÓN  (una CATEGORÍA, en forma de MAPA)
// · Coloca cada nodo en el lienzo según su 'posicion' de rejilla (columna, fila),
//   y traza líneas entre cada nodo y sus prerrequisitos (estilo árbol de skills).
// · El lienzo se auto-dimensiona al contenido: mételo como Content de un ScrollRect
//   con horizontal=ON y vertical=ON para recorrerlo en cualquier dirección.
// · Las líneas se iluminan cuando la rama está desbloqueada (prereq alcanzado).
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

    // Una conexión dibujada: línea + a qué prereq pertenece (para iluminarla).
    private class Conector
    {
        public Image imagen;
        public string prereqId;
        public int nivelRequerido;
    }

    private readonly List<UINodoInvestigacion> tarjetas = new List<UINodoInvestigacion>();
    private readonly List<Conector> conectores = new List<Conector>();
    private readonly Dictionary<string, RectTransform> rectsPorId = new Dictionary<string, RectTransform>();

    private void Awake()
    {
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        if (contenedorNodos == null) contenedorNodos = lienzo;
        if (contenedorLineas == null) contenedorLineas = lienzo;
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
    }

    private void OnDisable()
    {
        if (GestorInvestigacion.Instance != null)
            GestorInvestigacion.Instance.OnCambiado -= ActualizarPanel;
    }

    public void ConstruirSiHaceFalta()
    {
        if (GestorInvestigacion.Instance == null) return;
        if (lienzo == null || prefabNodo == null) return;
        if (tarjetas.Count > 0) return;

        List<NodoInvestigacion> nodos = GestorInvestigacion.Instance.ObtenerNodosDeCategoria(categoria);
        if (nodos.Count == 0) return;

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

        // 2) Instancia los nodos en su sitio.
        for (int i = 0; i < nodos.Count; i++)
        {
            NodoInvestigacion n = nodos[i];
            if (n == null || string.IsNullOrWhiteSpace(n.id) || !posPorId.ContainsKey(n.id)) continue;

            UINodoInvestigacion tarjeta = Instantiate(prefabNodo, contenedorNodos);
            tarjeta.Configurar(this, n);

            RectTransform rt = (RectTransform)tarjeta.transform;
            AnclarAlCentro(rt);
            rt.sizeDelta = tamanoNodo;
            rt.anchoredPosition = posPorId[n.id] - centro;

            tarjetas.Add(tarjeta);
            rectsPorId[n.id] = rt;
        }

        // 3) Traza las líneas a los prerrequisitos (detrás de los nodos).
        if (prefabLinea != null)
        {
            for (int i = 0; i < nodos.Count; i++)
            {
                NodoInvestigacion n = nodos[i];
                if (n == null || n.prerequisitos == null) continue;
                if (!rectsPorId.TryGetValue(n.id, out RectTransform destino)) continue;

                for (int j = 0; j < n.prerequisitos.Count; j++)
                {
                    string preId = n.prerequisitos[j];
                    if (string.IsNullOrWhiteSpace(preId)) continue;
                    if (!rectsPorId.TryGetValue(preId, out RectTransform origen)) continue; // prereq de otra categoría → sin línea

                    CrearLinea(origen.anchoredPosition, destino.anchoredPosition, preId, Mathf.Max(1, n.nivelRequeridoPrereq));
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
    }

    private void CrearLinea(Vector2 a, Vector2 b, string prereqId, int nivelRequerido)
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
        if (img != null) conectores.Add(new Conector { imagen = img, prereqId = prereqId, nivelRequerido = nivelRequerido });
    }

    private static void AnclarAlCentro(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
    }

    public void ActualizarPanel()
    {
        GestorInvestigacion gestor = GestorInvestigacion.Instance;

        if (textoNucleos != null && gameManager != null)
            textoNucleos.text = $"Núcleos: {gameManager.FormatearNumero(gameManager.ObtenerNucleos())}";

        for (int i = 0; i < tarjetas.Count; i++)
            if (tarjetas[i] != null) tarjetas[i].Actualizar();

        // Ilumina las ramas cuyo prerrequisito ya está alcanzado.
        if (gestor != null)
        {
            for (int i = 0; i < conectores.Count; i++)
            {
                Conector c = conectores[i];
                if (c == null || c.imagen == null) continue;
                bool activa = gestor.ObtenerNivel(c.prereqId) >= c.nivelRequerido;
                c.imagen.color = activa ? colorLineaDesbloqueada : colorLineaBloqueada;
            }
        }
    }
}
