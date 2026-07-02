using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// POPUP DE INVENTARIO POR TIPO (un solo loadout)
// Se abre para un slot concreto del equipo. Muestra la pieza equipada, la
// seleccionada (para comparar), la rejilla filtrada por tipo (ordenada por tier
// y profundidad), marca las equipadas, y permite equipar / quitar / vender
// (vender pide doble toque). Botones se cablean en el inspector.
// ─────────────────────────────────────────────────────────────────────────────
public class UIPopupInventarioSlot : MonoBehaviour
{
    [Header("Título / estado")]
    [SerializeField] private TextMeshProUGUI textoTitulo;
    [SerializeField] private GameObject textoVacio;

    [Header("Equipo actual")]
    [SerializeField] private Image iconoActual;
    [SerializeField] private Image marcoActual;
    [SerializeField] private TextMeshProUGUI textoActual;
    [SerializeField] private Button botonQuitar;

    [Header("Seleccionado")]
    [SerializeField] private Image iconoSel;
    [SerializeField] private Image marcoSel;
    [SerializeField] private TextMeshProUGUI textoSel;
    [SerializeField] private Button botonEquipar;

    [Header("Vender")]
    [SerializeField] private Button botonVender;
    [SerializeField] private TextMeshProUGUI textoBotonVender;
    [Tooltip("Anclas (minX,minY,maxX,maxY) del botón Vender EN REPOSO: grande, llena el panel.")]
    [SerializeField] private Vector4 anchorVenderReposo = new Vector4(0.06f, 0.20f, 0.94f, 0.80f);
    [Tooltip("Anclas (minX,minY,maxX,maxY) del botón Vender EN SELECCIÓN: pequeño, esquina sup-dcha.")]
    [SerializeField] private Vector4 anchorVenderSeleccion = new Vector4(0.75f, 0.6f, 0.95f, 0.9f);

    [Header("Rejilla")]
    [SerializeField] private Transform contenedorGrid;
    [SerializeField] private GameObject prefabBox;

    [Header("Forja")]
    [SerializeField] private UIForja uiForja;
    [SerializeField] private Button botonForjarActual;   // ficha izquierda: forja lo equipado
    [SerializeField] private Button botonForjarSel;      // ficha derecha: forja lo seleccionado

    [Header("Chatarra")]
    [SerializeField] private TextMeshProUGUI textoChatarra;

    [Header("Venta (selección múltiple)")]
    [SerializeField] private GameObject barraVentaMultiple;       // extras del modo selección (dropdown + conteo + total + Limpiar); solo visible en modo
    [SerializeField] private Image marcoVenta;                    // marco/fondo del panel de venta: solo se ve en modo selección
    [SerializeField] private Button botonLimpiar;                 // Limpiar marcas / Salir del modo selección
    [SerializeField] private TextMeshProUGUI textoBotonLimpiar;
    [SerializeField] private TextMeshProUGUI textoConteoVenta;    // "3 seleccionados"
    [SerializeField] private TextMeshProUGUI textoTotalVenta;     // "+540 Chatarra"
    [SerializeField] private GameObject panelConfirmarVenta;      // diálogo "¿Vender N?"
    [SerializeField] private TextMeshProUGUI textoConfirmarVenta;
    [Tooltip("Desplegable \"Marcar hasta rareza\": se puebla solo con los tiers presentes en el slot.")]
    [SerializeField] private TMP_Dropdown dropdownMarcarHasta;

    [Header("Refs")]
    [SerializeField] private GameManager gameManager;

    private static readonly Color ColorMarcoVacio = new Color(0.22f, 0.22f, 0.22f, 1f);

    private SlotEquipo slotActual;
    private PosicionEquipo posicionActual;
    private ItemEquipo seleccionado;

    private bool modoVentaMultiple;
    private readonly HashSet<ItemEquipo> marcadosVenta = new HashSet<ItemEquipo>();

    private bool repoblandoDropdown;                                 // guarda para no disparar el callback al repoblar
    private readonly List<TierEquipo> tiersDropdown = new List<TierEquipo>();

    private readonly List<ItemEquipo> filtrados = new List<ItemEquipo>();

    private void Awake()
    {
        if (dropdownMarcarHasta != null)
            dropdownMarcarHasta.onValueChanged.AddListener(OnDropdownMarcarHasta);
    }

    private void OnEnable()
    {
        // Al forjar (desde el popup de forja) se gasta chatarra: refrescamos el texto.
        if (ControladorReroll.Instance != null)
            ControladorReroll.Instance.OnRerolled += ActualizarTextoChatarra;
    }

    private void OnDisable()
    {
        if (ControladorReroll.Instance != null)
            ControladorReroll.Instance.OnRerolled -= ActualizarTextoChatarra;
    }

    public void Abrir(SlotEquipo slot, PosicionEquipo pos)
    {
        slotActual = slot;
        posicionActual = pos;
        seleccionado = null;

        modoVentaMultiple = false;
        marcadosVenta.Clear();
        if (panelConfirmarVenta != null) panelConfirmarVenta.SetActive(false);

        gameObject.SetActive(true);
        Refrescar();
    }

    public void Cerrar()
    {
        gameObject.SetActive(false);
    }

    public void Equipar()
    {
        if (seleccionado == null || GestorEquipoDios.Instance == null) return;

        GestorEquipoDios.Instance.Equipar(seleccionado, posicionActual);
        seleccionado = null;

        if (gameManager != null) gameManager.GuardarPartida();
        Refrescar();
    }

    public void Quitar()
    {
        if (GestorEquipoDios.Instance == null) return;

        GestorEquipoDios.Instance.Desequipar(posicionActual);

        if (gameManager != null) gameManager.GuardarPartida();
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
        seleccionado = null;
        CerrarConfirmacion();
        Refrescar();
    }

    // Botón Limpiar / Salir (banda de selección): si hay marcas las borra; si no
    // queda ninguna, sale del modo selección.
    public void LimpiarOSalir()
    {
        if (!modoVentaMultiple) return;
        if (marcadosVenta.Count > 0) marcadosVenta.Clear();
        else modoVentaMultiple = false;
        CerrarConfirmacion();
        Refrescar();
    }

    // Forja de la ficha izquierda: reroll de la pieza equipada en este slot.
    public void ForjarActual()
    {
        if (uiForja == null || GestorEquipoDios.Instance == null) return;
        ItemEquipo actual = GestorEquipoDios.Instance.ObtenerEquipado(posicionActual);
        if (actual == null) return;
        uiForja.Abrir(actual);
    }

    // Forja de la ficha derecha: reroll de la pieza seleccionada del inventario.
    public void ForjarSeleccionado()
    {
        if (uiForja == null || seleccionado == null) return;
        uiForja.Abrir(seleccionado);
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
        if (!modoVentaMultiple) return;
        foreach (ItemEquipo it in filtrados)
            if (PuedeMarcar(it)) marcadosVenta.Add(it);
        CerrarConfirmacion();
        Refrescar();
    }

    // Selector "Marcar hasta rareza X": deja marcadas EXACTAMENTE las piezas de tier
    // ≤ tope (no equipadas). Reemplaza la selección actual (es un filtro, no suma).
    public void MarcarHasta(TierEquipo tope)
    {
        if (!modoVentaMultiple) return;
        marcadosVenta.Clear();
        foreach (ItemEquipo it in filtrados)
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

    // Puebla el desplegable solo con los tiers presentes (no equipados) del slot, en orden.
    // Solo reconstruye si cambió el conjunto de rarezas (evita parpadeo en cada clic).
    private void RepoblarDropdownMarcado()
    {
        if (dropdownMarcarHasta == null) return;

        var presentes = new List<TierEquipo>();
        foreach (ItemEquipo it in filtrados)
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

        gameManager.VenderItemsEquipo(marcadosVenta);
        marcadosVenta.Clear();
        CerrarConfirmacion();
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
        int n = marcadosVenta.Count;

        // Vender: fuera del modo inicia la selección; dentro, confirma (según nº marcadas).
        if (botonVender != null)
            botonVender.interactable = modoVentaMultiple ? n > 0 : HayVendibles();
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

    // ¿Hay al menos una pieza vendible (no equipada) en el slot?
    private bool HayVendibles()
    {
        foreach (ItemEquipo it in filtrados)
            if (PuedeMarcar(it)) return true;
        return false;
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

    // Refresca solo el texto de chatarra (busca el GameManager si no está asignado).
    private void ActualizarTextoChatarra()
    {
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        if (textoChatarra != null && gameManager != null)
            textoChatarra.text = "Chatarra: " + gameManager.FormatearNumero(gameManager.ObtenerChatarra());
    }

    private void Refrescar()
    {
        if (GestorEquipoDios.Instance == null) return;

        if (textoTitulo != null)
            textoTitulo.text = "Inventario · " + NombreSlot(slotActual);

        ItemEquipo actual = GestorEquipoDios.Instance.ObtenerEquipado(posicionActual);
        PintarFicha(actual, iconoActual, marcoActual, textoActual);
        if (botonQuitar != null) botonQuitar.interactable = actual != null && !modoVentaMultiple;

        if (seleccionado != null && !GestorEquipoDios.Instance.inventario.Contains(seleccionado))
            seleccionado = null;
        // En modo venta no hay pieza "seleccionada para equipar": apagamos esas fichas/botones.
        PintarFicha(modoVentaMultiple ? null : seleccionado, iconoSel, marcoSel, textoSel);
        if (botonEquipar != null) botonEquipar.interactable = !modoVentaMultiple && seleccionado != null;

        // Forja: un botón por ficha (equipado / seleccionado); se apagan en modo selección.
        if (botonForjarActual != null) botonForjarActual.interactable = !modoVentaMultiple && actual != null;
        if (botonForjarSel != null) botonForjarSel.interactable = !modoVentaMultiple && seleccionado != null;

        ActualizarTextoChatarra();

        filtrados.Clear();
        foreach (ItemEquipo item in GestorEquipoDios.Instance.inventario)
            if (item != null && item.slot == slotActual)
                filtrados.Add(item);
        filtrados.Sort(CompararItems);

        // Descarta marcas de piezas que ya no estén (p. ej. tras vender).
        marcadosVenta.RemoveWhere(it => !filtrados.Contains(it));

        LimpiarHijos(contenedorGrid);
        if (contenedorGrid != null && prefabBox != null)
        {
            foreach (ItemEquipo item in filtrados)
            {
                UIItemInventarioBox box = Instantiate(prefabBox, contenedorGrid).GetComponent<UIItemInventarioBox>();
                ItemEquipo cap = item;
                bool equipado = GestorEquipoDios.Instance.EstaEquipado(item);
                if (modoVentaMultiple)
                    box.ConfigurarVenta(item, equipado, marcadosVenta.Contains(item), () => AlternarMarcaVenta(cap));
                else
                    box.Configurar(item, item == seleccionado, equipado, () => Seleccionar(cap));
            }
        }

        if (textoVacio != null) textoVacio.SetActive(filtrados.Count == 0);

        ActualizarUIVentaMultiple();
    }

    // Mejor tier primero; a igual tier, caído más profundo primero.
    private static int CompararItems(ItemEquipo a, ItemEquipo b)
    {
        int porTier = ((int)b.tier).CompareTo((int)a.tier);
        if (porTier != 0) return porTier;
        return b.nivelItem.CompareTo(a.nivelItem);
    }

    private void PintarFicha(ItemEquipo item, Image icono, Image marco, TextMeshProUGUI texto)
    {
        bool hay = item != null;

        if (icono != null)
        {
            Sprite sp = (hay && CatalogoArteEquipo.Instance != null)
                ? CatalogoArteEquipo.Instance.Obtener(item.slot, item.tier, item.idArte)
                : null;
            icono.sprite = sp;
            icono.enabled = sp != null;
            icono.color = Color.white;
        }

        if (marco != null)
            marco.color = hay ? EquipoTextos.ColorDeTier(item.tier) : ColorMarcoVacio;

        if (texto != null)
            texto.text = hay ? EquipoTextos.DescribirDetallado(item) : "<color=#777777>—</color>";
    }

    private void LimpiarHijos(Transform t)
    {
        if (t == null) return;
        for (int i = t.childCount - 1; i >= 0; i--)
            Destroy(t.GetChild(i).gameObject);
    }

    private static string NombreSlot(SlotEquipo s)
    {
        switch (s)
        {
            case SlotEquipo.Arma: return "Arma";
            case SlotEquipo.Casco: return "Casco";
            case SlotEquipo.Torso: return "Torso";
            case SlotEquipo.Guantes: return "Guantes";
            case SlotEquipo.Pantalones: return "Pantalones";
            case SlotEquipo.Botas: return "Botas";
            case SlotEquipo.Collar: return "Collar";
            case SlotEquipo.Anillo: return "Anillo";
            default: return s.ToString();
        }
    }
}