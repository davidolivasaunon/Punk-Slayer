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

    [Header("Rejilla")]
    [SerializeField] private Transform contenedorGrid;
    [SerializeField] private GameObject prefabBox;

    [Header("Forja")]
    [SerializeField] private UIForja uiForja;
    [SerializeField] private Button botonForjar;

    [Header("Chatarra")]
    [SerializeField] private TextMeshProUGUI textoChatarra;

    [Header("Refs")]
    [SerializeField] private GameManager gameManager;

    private static readonly Color ColorMarcoVacio = new Color(0.22f, 0.22f, 0.22f, 1f);

    private SlotEquipo slotActual;
    private PosicionEquipo posicionActual;
    private ItemEquipo seleccionado;
    private bool ventaArmada;

    private readonly List<ItemEquipo> filtrados = new List<ItemEquipo>();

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
        ventaArmada = false;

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
        ventaArmada = false;

        if (gameManager != null) gameManager.GuardarPartida();
        Refrescar();
    }

    public void Quitar()
    {
        if (GestorEquipoDios.Instance == null) return;

        GestorEquipoDios.Instance.Desequipar(posicionActual);
        ventaArmada = false;

        if (gameManager != null) gameManager.GuardarPartida();
        Refrescar();
    }

    // Primer toque arma la confirmación, el segundo vende.
    public void Vender()
    {
        if (seleccionado == null || gameManager == null) return;
        if (GestorEquipoDios.Instance != null && GestorEquipoDios.Instance.EstaEquipado(seleccionado)) return;
        if (!ventaArmada)
        {
            ventaArmada = true;
            ActualizarBotonVender();
            return;
        }

        gameManager.VenderItemEquipo(seleccionado);
        seleccionado = null;
        ventaArmada = false;
        Refrescar();
    }

    // Abre la forja para la pieza seleccionada (reroll de sus substats).
    public void Forjar()
    {
        if (seleccionado == null || uiForja == null) return;
        uiForja.Abrir(seleccionado);
    }

    private void Seleccionar(ItemEquipo item)
    {
        seleccionado = item;
        ventaArmada = false;
        Refrescar();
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
        if (botonQuitar != null) botonQuitar.interactable = actual != null;

        if (seleccionado != null && !GestorEquipoDios.Instance.inventario.Contains(seleccionado))
            seleccionado = null;
        PintarFicha(seleccionado, iconoSel, marcoSel, textoSel);
        if (botonEquipar != null) botonEquipar.interactable = seleccionado != null;
        ActualizarBotonVender();

        // El botón Forjar se ilumina solo si hay pieza seleccionada (como Vender).
        if (botonForjar != null) botonForjar.interactable = seleccionado != null;

        ActualizarTextoChatarra();

        filtrados.Clear();
        foreach (ItemEquipo item in GestorEquipoDios.Instance.inventario)
            if (item != null && item.slot == slotActual)
                filtrados.Add(item);
        filtrados.Sort(CompararItems);

        LimpiarHijos(contenedorGrid);
        if (contenedorGrid != null && prefabBox != null)
        {
            foreach (ItemEquipo item in filtrados)
            {
                UIItemInventarioBox box = Instantiate(prefabBox, contenedorGrid).GetComponent<UIItemInventarioBox>();
                ItemEquipo cap = item;
                bool equipado = GestorEquipoDios.Instance.EstaEquipado(item);
                box.Configurar(item, item == seleccionado, equipado, () => Seleccionar(cap));
            }
        }

        if (textoVacio != null) textoVacio.SetActive(filtrados.Count == 0);
    }

    // Mejor tier primero; a igual tier, caído más profundo primero.
    private static int CompararItems(ItemEquipo a, ItemEquipo b)
    {
        int porTier = ((int)b.tier).CompareTo((int)a.tier);
        if (porTier != 0) return porTier;
        return b.nivelItem.CompareTo(a.nivelItem);
    }

    private void ActualizarBotonVender()
    {
        bool equipado = seleccionado != null && GestorEquipoDios.Instance != null
                        && GestorEquipoDios.Instance.EstaEquipado(seleccionado);

        if (botonVender != null)
            botonVender.interactable = seleccionado != null && !equipado;

        if (textoBotonVender == null) return;

        if (seleccionado == null)
        {
            textoBotonVender.text = "Vender";
        }
        else if (equipado)
        {
            ventaArmada = false;
            textoBotonVender.text = "Equipado";
        }
        else
        {
            long precio = TablaDropsEquipo.PrecioVenta(seleccionado);
            textoBotonVender.text = ventaArmada ? $"¿Seguro? +{precio} Chatarra" : $"Vender (+{precio} Chatarra)";
        }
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