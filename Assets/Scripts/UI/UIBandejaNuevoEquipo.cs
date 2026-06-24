using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// BANDEJA DE EQUIPAMIENTO NUEVO
// Arriba: ficha del item seleccionado (icono + marco de rareza + stats), SIN
// comparación. Abajo: ScrollView con GridLayout de todas las piezas nuevas (arte).
// Al tocar una pieza, se rellena la ficha de arriba. Permite equipar y vender.
// Al cerrar, marca todo como visto (apaga el badge).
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

    [Header("Rejilla (Content del ScrollView)")]
    [SerializeField] private Transform contenedorGrid;
    [SerializeField] private GameObject prefabBox;   // prefab con UIItemInventarioBox
    [SerializeField] private GameObject textoVacio;   // "No tienes equipamiento nuevo"

    [Header("Refs")]
    [SerializeField] private GameManager gameManager;

    private static readonly Color ColorMarcoVacio = new Color(0.22f, 0.22f, 0.22f, 1f);

    private ItemEquipo seleccionado;
    private bool ventaArmada;

    public void Abrir()
    {
        gameObject.SetActive(true);

        // Selecciona el primer nuevo por defecto (o nada si no hay).
        GestorEquipoDios g = GestorEquipoDios.Instance;
        seleccionado = (g != null && g.NumDropsNuevos > 0) ? g.DropsNuevos[0] : null;
        ventaArmada = false;

        Refrescar();
    }

    // Botón Cerrar → marca todos como vistos (apaga el badge) y cierra.
    public void Cerrar()
    {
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

    // Botón Vender → primer toque confirma, segundo vende (paga esquirlas).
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

        gameManager.VenderItemEquipo(seleccionado); // EliminarDeColeccion ya lo saca de "nuevos"
        ventaArmada = false;

        AvanzarSeleccion();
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
        ventaArmada = false;
        Refrescar();
    }

    private void Refrescar()
    {
        GestorEquipoDios g = GestorEquipoDios.Instance;
        if (g == null) return;

        // Ficha del seleccionado
        PintarFicha(seleccionado);
        if (botonEquipar != null) botonEquipar.interactable = seleccionado != null;
        ActualizarBotonVender();

        // Rejilla de nuevos
        LimpiarHijos(contenedorGrid);
        if (contenedorGrid != null && prefabBox != null)
        {
            foreach (ItemEquipo item in g.DropsNuevos)
            {
                UIItemInventarioBox box = Instantiate(prefabBox, contenedorGrid).GetComponent<UIItemInventarioBox>();
                ItemEquipo cap = item;
                box.Configurar(item, item == seleccionado, false, () => Seleccionar(cap));
            }
        }

        if (textoVacio != null) textoVacio.SetActive(g.NumDropsNuevos == 0);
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

    private void LimpiarHijos(Transform t)
    {
        if (t == null) return;
        for (int i = t.childCount - 1; i >= 0; i--)
            Destroy(t.GetChild(i).gameObject);
    }
}