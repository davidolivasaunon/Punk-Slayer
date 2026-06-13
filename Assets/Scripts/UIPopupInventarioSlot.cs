using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// POPUP DE INVENTARIO POR TIPO
// Se abre para un slot concreto del loadout activo. Muestra la pieza equipada,
// la seleccionada (para comparar), la rejilla filtrada por tipo (ordenada por
// tier y profundidad), marca las piezas ya equipadas, y permite equipar /
// quitar / vender (vender pide doble toque de confirmación).
// Botones Equipar / Quitar / Vender / Cerrar se cablean en el inspector.
// ─────────────────────────────────────────────────────────────────────────────
public class UIPopupInventarioSlot : MonoBehaviour
{
    [Header("Título / estado")]
    [SerializeField] private TextMeshProUGUI textoTitulo;
    [SerializeField] private GameObject textoVacio; // "No tienes piezas de este tipo"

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
    [SerializeField] private GameObject prefabBox; // con UIItemInventarioBox

    [Header("Refs")]
    [SerializeField] private GameManager gameManager;

    private static readonly Color ColorMarcoVacio = new Color(0.22f, 0.22f, 0.22f, 1f);

    private SlotEquipo slotActual;
    private PosicionEquipo posicionActual;
    private TipoLoadout loadoutActual;
    private ItemEquipo seleccionado;
    private bool ventaArmada; // doble toque para confirmar la venta

    private readonly List<ItemEquipo> filtrados = new List<ItemEquipo>();

    public void Abrir(SlotEquipo slot, PosicionEquipo pos, TipoLoadout loadout)
    {
        slotActual = slot;
        posicionActual = pos;
        loadoutActual = loadout;
        seleccionado = null;
        ventaArmada = false;

        gameObject.SetActive(true);
        Refrescar();
    }

    public void Cerrar()
    {
        gameObject.SetActive(false);
    }

    // Botón "Equipar".
    public void Equipar()
    {
        if (seleccionado == null || GestorEquipoDios.Instance == null) return;

        GestorEquipoDios.Instance.Equipar(seleccionado, loadoutActual, posicionActual);
        seleccionado = null;
        ventaArmada = false;

        if (gameManager != null) gameManager.GuardarPartida();
        Refrescar();
    }

    // Botón "Quitar".
    public void Quitar()
    {
        if (GestorEquipoDios.Instance == null) return;

        GestorEquipoDios.Instance.Desequipar(loadoutActual, posicionActual);
        ventaArmada = false;

        if (gameManager != null) gameManager.GuardarPartida();
        Refrescar();
    }

    // Botón "Vender": primer toque arma la confirmación, el segundo vende.
    public void Vender()
    {
        if (seleccionado == null || gameManager == null) return;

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

    private void Seleccionar(ItemEquipo item)
    {
        seleccionado = item;
        ventaArmada = false;
        Refrescar();
    }

    private void Refrescar()
    {
        if (GestorEquipoDios.Instance == null) return;

        if (textoTitulo != null)
            textoTitulo.text = "Inventario · " + NombreSlot(slotActual);

        // Equipo actual
        ItemEquipo actual = GestorEquipoDios.Instance.ObtenerEquipado(loadoutActual, posicionActual);
        PintarFicha(actual, iconoActual, marcoActual, textoActual);
        if (botonQuitar != null) botonQuitar.interactable = actual != null;

        // Seleccionado (si ya no está en el inventario, lo limpiamos)
        if (seleccionado != null && !GestorEquipoDios.Instance.inventario.Contains(seleccionado))
            seleccionado = null;
        PintarFicha(seleccionado, iconoSel, marcoSel, textoSel);
        if (botonEquipar != null) botonEquipar.interactable = seleccionado != null;
        ActualizarBotonVender();

        // Rejilla filtrada por tipo, ordenada por tier y profundidad (mejores primero)
        filtrados.Clear();
        foreach (ItemEquipo item in GestorEquipoDios.Instance.inventario)
        {
            if (item != null && item.slot == slotActual)
                filtrados.Add(item);
        }
        filtrados.Sort(CompararItems);

        LimpiarHijos(contenedorGrid);
        if (contenedorGrid != null && prefabBox != null)
        {
            foreach (ItemEquipo item in filtrados)
            {
                UIItemInventarioBox box = Instantiate(prefabBox, contenedorGrid).GetComponent<UIItemInventarioBox>();
                ItemEquipo cap = item;
                bool equipadoAqui = GestorEquipoDios.Instance.EstaEquipadoEnLoadout(item, loadoutActual);
                box.Configurar(item, item == seleccionado, equipadoAqui, () => Seleccionar(cap));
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
        if (botonVender != null)
            botonVender.interactable = seleccionado != null;

        if (textoBotonVender == null) return;

        if (seleccionado == null)
        {
            textoBotonVender.text = "Vender";
        }
        else
        {
            long precio = TablaDropsEquipo.PrecioVenta(seleccionado);
            textoBotonVender.text = ventaArmada
                ? $"¿Seguro? +{precio} Esq"
                : $"Vender (+{precio} Esq)";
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
            texto.text = hay ? EquipoTextos.Describir(item) : "<color=#777777>—</color>";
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