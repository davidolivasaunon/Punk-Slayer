using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// BANDEJA DE EQUIPAMIENTO NUEVO
// Arriba: ficha del item seleccionado (icono + marco de rareza + stats), SIN
// comparación. Abajo: ScrollView con GridLayout de todas las piezas nuevas (arte).
// Al tocar una pieza, se rellena la ficha de arriba. Permite equipar y vender.
// Incluye modo de venta múltiple (espejo de UIPopupInventarioSlot) que opera
// sobre los drops nuevos. Al cerrar, marca todo como visto (apaga el badge).
// ─────────────────────────────────────────────────────────────────────────────
public class UIBandejaNuevoEquipo : MonoBehaviour
{
    [Header("Ficha del seleccionado (arriba)")]
    [SerializeField] private Image iconoSel;
    [SerializeField] private Image marcoSel;
    [SerializeField] private TextMeshProUGUI textoSel;

    [Header("Botones de acción")]
    [SerializeField] private Button botonEquipar;
    [SerializeField] private Button botonVender;
    [SerializeField] private TextMeshProUGUI textoBotonVender;
    [Tooltip("Anclas (minX,minY,maxX,maxY) del botón Vender EN REPOSO: grande, llena el panel.")]
    [SerializeField] private Vector4 anchorVenderReposo = new Vector4(0.06f, 0.20f, 0.94f, 0.80f);
    [Tooltip("Anclas (minX,minY,maxX,maxY) del botón Vender EN SELECCIÓN: pequeño, esquina sup-dcha.")]
    [SerializeField] private Vector4 anchorVenderSeleccion = new Vector4(0.75f, 0.6f, 0.95f, 0.9f);

    [Header("Rejilla (Content del ScrollView)")]
    [SerializeField] private Transform contenedorGrid;
    [SerializeField] private GameObject prefabBox;   // prefab con UIItemInventarioBox
    [SerializeField] private GameObject textoVacio;   // "No tienes equipamiento nuevo"

    [Header("Venta (selección múltiple)")]
    [SerializeField] private GameObject barraVentaMultiple;       // extras del modo selección (dropdown + conteo + total + Limpiar); solo visible en modo
    [SerializeField] private Image marcoVenta;                    // marco/fondo del panel de venta: solo se ve en modo selección
    [SerializeField] private Button botonLimpiar;                 // Limpiar marcas / Salir del modo selección
    [SerializeField] private TextMeshProUGUI textoBotonLimpiar;
    [SerializeField] private TextMeshProUGUI textoConteoVenta;    // "3 seleccionados"
    [SerializeField] private TextMeshProUGUI textoTotalVenta;     // "+540 Chatarra"
    [SerializeField] private GameObject panelConfirmarVenta;      // diálogo "¿Vender N?"
    [SerializeField] private TextMeshProUGUI textoConfirmarVenta;
    [Tooltip("Desplegable \"Marcar hasta rareza\": se puebla solo con los tiers presentes en la bandeja.")]
    [SerializeField] private TMP_Dropdown dropdownMarcarHasta;

    [Header("Refs")]
    [SerializeField] private GameManager gameManager;

    private static readonly Color ColorMarcoVacio = new Color(0.22f, 0.22f, 0.22f, 1f);

    private ItemEquipo seleccionado;

    private bool modoVentaMultiple;
    private readonly HashSet<ItemEquipo> marcadosVenta = new HashSet<ItemEquipo>();

    private bool repoblandoDropdown;                                 // guarda para no disparar el callback al repoblar
    private readonly List<TierEquipo> tiersDropdown = new List<TierEquipo>();

    private void Awake()
    {
        if (dropdownMarcarHasta != null)
            dropdownMarcarHasta.onValueChanged.AddListener(OnDropdownMarcarHasta);
    }

    public void Abrir()
    {
        gameObject.SetActive(true);

        // Selecciona el primer nuevo por defecto (o nada si no hay).
        GestorEquipoDios g = GestorEquipoDios.Instance;
        seleccionado = (g != null && g.NumDropsNuevos > 0) ? g.DropsNuevos[0] : null;

        modoVentaMultiple = false;
        marcadosVenta.Clear();
        if (panelConfirmarVenta != null) panelConfirmarVenta.SetActive(false);

        Refrescar();
    }

    // Botón Cerrar → marca todos como vistos (apaga el badge) y cierra.
    // Si estaba en modo selección, lo deja reseteado para la próxima apertura.
    public void Cerrar()
    {
        modoVentaMultiple = false;
        marcadosVenta.Clear();
        CerrarConfirmacion();

        if (GestorEquipoDios.Instance != null)
            GestorEquipoDios.Instance.LimpiarDropsNuevos();

        gameObject.SetActive(false);
    }

    // Botón Equipar → equipa el seleccionado en su primer hueco válido y lo saca de "nuevos".
    public void Equipar()
    {
        if (seleccionado == null || GestorEquipoDios.Instance == null) return;

        GestorEquipoDios.Instance.Equipar(seleccionado);
        GestorEquipoDios.Instance.QuitarDropNuevo(seleccionado);

        if (gameManager != null) gameManager.GuardarPartida();

        AvanzarSeleccion();
        Refrescar();
    }

    // Botón principal de venta. Fuera del modo selección lo inicia; con piezas ya
    // marcadas, abre la confirmación de venta.
    public void AccionVender()
    {
        if (!modoVentaMultiple) { EntrarModoSeleccion(); return; }
        PedirConfirmacionVenta();
    }

    private void EntrarModoSeleccion()
    {
        modoVentaMultiple = true;
        marcadosVenta.Clear();
        CerrarConfirmacion();
        Refrescar();
    }

    // Botón Limpiar / Salir (banda de selección): si hay marcas las borra; si no
    // queda ninguna, sale del modo y vuelve a la selección por defecto.
    public void LimpiarOSalir()
    {
        if (!modoVentaMultiple) return;
        if (marcadosVenta.Count > 0) marcadosVenta.Clear();
        else { modoVentaMultiple = false; AvanzarSeleccion(); }
        CerrarConfirmacion();
        Refrescar();
    }

    private void AvanzarSeleccion()
    {
        GestorEquipoDios g = GestorEquipoDios.Instance;
        seleccionado = (g != null && g.NumDropsNuevos > 0) ? g.DropsNuevos[0] : null;
    }

    private void Seleccionar(ItemEquipo item)
    {
        seleccionado = item;
        Refrescar();
    }

    // ─── Venta (selección múltiple) ──────────────────────────────────────────
    // Clic sobre una pieza estando en modo venta: la marca o desmarca. La equipada
    // no se puede marcar (protegida).
    private void AlternarMarcaVenta(ItemEquipo item)
    {
        if (item == null) return;
        if (GestorEquipoDios.Instance != null && GestorEquipoDios.Instance.EstaEquipado(item)) return;

        if (!marcadosVenta.Add(item)) marcadosVenta.Remove(item);
        if (panelConfirmarVenta != null) panelConfirmarVenta.SetActive(false); // cambió la selección
        Refrescar();
    }

    // Chips de marcado rápido (cablear en el OnClick de cada botón).
    public void MarcarTodo()
    {
        if (!modoVentaMultiple || GestorEquipoDios.Instance == null) return;
        foreach (ItemEquipo it in GestorEquipoDios.Instance.DropsNuevos)
            if (PuedeMarcar(it)) marcadosVenta.Add(it);
        CerrarConfirmacion();
        Refrescar();
    }

    // Selector "Marcar hasta rareza X": deja marcadas EXACTAMENTE las piezas de tier
    // ≤ tope (no equipadas). Reemplaza la selección actual (es un filtro, no suma).
    public void MarcarHasta(TierEquipo tope)
    {
        if (!modoVentaMultiple || GestorEquipoDios.Instance == null) return;
        marcadosVenta.Clear();
        foreach (ItemEquipo it in GestorEquipoDios.Instance.DropsNuevos)
            if (PuedeMarcar(it) && it.tier <= tope) marcadosVenta.Add(it);
        CerrarConfirmacion();
        Refrescar();
    }

    // Callback del TMP_Dropdown. El índice 0 es el texto guía ("Marcar hasta…") y no hace nada.
    private void OnDropdownMarcarHasta(int index)
    {
        if (repoblandoDropdown) return;
        if (index <= 0 || index - 1 >= tiersDropdown.Count) return;

        MarcarHasta(tiersDropdown[index - 1]);
        // Es un selector de acción, no un estado: vuelve al texto guía.
        SeleccionarOpcionDropdown(0);
    }

    // Puebla el desplegable solo con los tiers presentes en la bandeja, en orden.
    // Solo reconstruye si cambió el conjunto de rarezas (evita parpadeo en cada clic).
    private void RepoblarDropdownMarcado()
    {
        if (dropdownMarcarHasta == null || GestorEquipoDios.Instance == null) return;

        var presentes = new List<TierEquipo>();
        foreach (ItemEquipo it in GestorEquipoDios.Instance.DropsNuevos)
            if (PuedeMarcar(it) && !presentes.Contains(it.tier)) presentes.Add(it.tier);
        presentes.Sort((a, b) => ((int)a).CompareTo((int)b));

        if (MismaLista(presentes, tiersDropdown)) return;

        tiersDropdown.Clear();
        tiersDropdown.AddRange(presentes);

        var opciones = new List<string> { "Marcar hasta rareza…" };
        foreach (TierEquipo t in tiersDropdown)
        {
            string hex = ColorUtility.ToHtmlStringRGB(EquipoTextos.ColorDeTier(t));
            opciones.Add($"Hasta <color=#{hex}>{EquipoTextos.EtiquetaTier(t)}</color>");
        }

        repoblandoDropdown = true;
        dropdownMarcarHasta.ClearOptions();
        dropdownMarcarHasta.AddOptions(opciones);
        dropdownMarcarHasta.interactable = tiersDropdown.Count > 0;
        repoblandoDropdown = false;
        SeleccionarOpcionDropdown(0);
    }

    private static bool MismaLista(List<TierEquipo> a, List<TierEquipo> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if (a[i] != b[i]) return false;
        return true;
    }

    private void SeleccionarOpcionDropdown(int index)
    {
        if (dropdownMarcarHasta == null) return;
        repoblandoDropdown = true;
        dropdownMarcarHasta.SetValueWithoutNotify(index);
        dropdownMarcarHasta.RefreshShownValue();
        repoblandoDropdown = false;
    }

    public void MarcarNinguno()
    {
        marcadosVenta.Clear();
        CerrarConfirmacion();
        Refrescar();
    }

    private bool PuedeMarcar(ItemEquipo it)
    {
        return it != null && !(GestorEquipoDios.Instance != null && GestorEquipoDios.Instance.EstaEquipado(it));
    }

    // Botón "Vender todo": pide confirmación (o vende directo si no hay panel cableado).
    public void PedirConfirmacionVenta()
    {
        if (!modoVentaMultiple || marcadosVenta.Count == 0) return;

        if (panelConfirmarVenta == null) { ConfirmarVentaMultiple(); return; }

        panelConfirmarVenta.SetActive(true);
        if (textoConfirmarVenta != null)
        {
            int n = marcadosVenta.Count;
            string chat = FormatearChatarra(TotalMarcado());
            textoConfirmarVenta.text = $"¿Vender {n} {(n == 1 ? "objeto" : "objetos")} por +{chat} Chatarra?";
        }
    }

    // Botón "Sí, vender" del diálogo de confirmación.
    public void ConfirmarVentaMultiple()
    {
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        if (gameManager == null) return;

        gameManager.VenderItemsEquipo(marcadosVenta); // EliminarVariasDeColeccion ya las saca de "nuevos"
        marcadosVenta.Clear();
        CerrarConfirmacion();
        AvanzarSeleccion();
        Refrescar();
    }

    // Botón "No" del diálogo de confirmación.
    public void CancelarConfirmacionVenta()
    {
        CerrarConfirmacion();
    }

    private void CerrarConfirmacion()
    {
        if (panelConfirmarVenta != null) panelConfirmarVenta.SetActive(false);
    }

    private long TotalMarcado()
    {
        long total = 0;
        foreach (ItemEquipo it in marcadosVenta)
            total += TablaDropsEquipo.PrecioVenta(it);
        return total;
    }

    private string FormatearChatarra(long v)
    {
        return gameManager != null ? gameManager.FormatearNumero(v) : v.ToString();
    }

    // Refresca el botón Vender (siempre visible) y, en modo selección, la banda de
    // extras (dropdown + conteo + total + Limpiar/Salir).
    private void ActualizarUIVentaMultiple()
    {
        int nuevos = GestorEquipoDios.Instance != null ? GestorEquipoDios.Instance.NumDropsNuevos : 0;
        int n = marcadosVenta.Count;

        // Vender: fuera del modo inicia la selección; dentro, confirma (según nº marcadas).
        if (botonVender != null)
            botonVender.interactable = modoVentaMultiple ? n > 0 : nuevos > 0;
        if (textoBotonVender != null)
            textoBotonVender.text = modoVentaMultiple ? $"Vender ({n})" : "Vender";
        ColocarBotonVender();

        // La banda de extras y el marco solo se ven en modo selección (en reposo
        // queda solo el botón Vender grande).
        if (barraVentaMultiple != null) barraVentaMultiple.SetActive(modoVentaMultiple);
        if (marcoVenta != null) marcoVenta.enabled = modoVentaMultiple;

        if (!modoVentaMultiple)
        {
            CerrarConfirmacion();
            return;
        }

        RepoblarDropdownMarcado();

        if (textoConteoVenta != null)
            textoConteoVenta.text = n == 1 ? "1 seleccionado" : $"{n} seleccionados";
        if (textoTotalVenta != null)
            textoTotalVenta.text = $"+{FormatearChatarra(TotalMarcado())} Chatarra";

        // Limpiar (con marcas) / Salir (sin marcas).
        if (botonLimpiar != null) botonLimpiar.interactable = true;
        if (textoBotonLimpiar != null) textoBotonLimpiar.text = n > 0 ? "Limpiar" : "Cancelar";
    }

    // Vender grande al reposo (llena el panel) y en la esquina al seleccionar.
    private void ColocarBotonVender()
    {
        if (botonVender == null) return;
        Vector4 a = modoVentaMultiple ? anchorVenderSeleccion : anchorVenderReposo;
        RectTransform rt = (RectTransform)botonVender.transform;
        rt.anchorMin = new Vector2(a.x, a.y);
        rt.anchorMax = new Vector2(a.z, a.w);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private void Refrescar()
    {
        GestorEquipoDios g = GestorEquipoDios.Instance;
        if (g == null) return;

        // En modo venta no hay pieza "seleccionada para equipar": apagamos ficha y botones.
        PintarFicha(modoVentaMultiple ? null : seleccionado);
        if (botonEquipar != null) botonEquipar.interactable = !modoVentaMultiple && seleccionado != null;

        // Descarta marcas de piezas que ya no estén (p. ej. tras vender o equipar).
        marcadosVenta.RemoveWhere(it => !EstaEnNuevos(g, it));

        // Rejilla de nuevos
        LimpiarHijos(contenedorGrid);
        if (contenedorGrid != null && prefabBox != null)
        {
            foreach (ItemEquipo item in g.DropsNuevos)
            {
                UIItemInventarioBox box = Instantiate(prefabBox, contenedorGrid).GetComponent<UIItemInventarioBox>();
                ItemEquipo cap = item;
                if (modoVentaMultiple)
                    box.ConfigurarVenta(item, false, marcadosVenta.Contains(item), () => AlternarMarcaVenta(cap));
                else
                    box.Configurar(item, item == seleccionado, false, () => Seleccionar(cap));
            }
        }

        if (textoVacio != null) textoVacio.SetActive(g.NumDropsNuevos == 0);

        ActualizarUIVentaMultiple();
    }

    private static bool EstaEnNuevos(GestorEquipoDios g, ItemEquipo item)
    {
        for (int i = 0; i < g.NumDropsNuevos; i++)
            if (g.DropsNuevos[i] == item) return true;
        return false;
    }

    private void PintarFicha(ItemEquipo item)
    {
        bool hay = item != null;

        if (iconoSel != null)
        {
            Sprite sp = (hay && CatalogoArteEquipo.Instance != null)
                ? CatalogoArteEquipo.Instance.Obtener(item.slot, item.tier, item.idArte)
                : null;
            iconoSel.sprite = sp;
            iconoSel.enabled = sp != null;
            iconoSel.color = Color.white;
        }

        if (marcoSel != null)
            marcoSel.color = hay ? EquipoTextos.ColorDeTier(item.tier) : ColorMarcoVacio;

        if (textoSel != null)
            textoSel.text = EquipoTextos.DescribirDetallado(item);
    }

    private void LimpiarHijos(Transform t)
    {
        if (t == null) return;
        for (int i = t.childCount - 1; i >= 0; i--)
            Destroy(t.GetChild(i).gameObject);
    }
}
