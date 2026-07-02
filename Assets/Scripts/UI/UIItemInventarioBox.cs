using System;
using UnityEngine;
using UnityEngine.UI;

// Una caja del grid del inventario: imagen del item, marco de rareza, resaltado
// de selección y marcador de "equipada".
public class UIItemInventarioBox : MonoBehaviour
{
    public Button boton;
    public Image icono;
    public Image marco;
    public GameObject resaltadoSeleccion; // borde grueso cuando está seleccionado
    public GameObject marcadorEquipado;   // badge cuando ya está equipada (opcional)

    [Header("Venta múltiple")]
    public GameObject marcadorVenta;       // badge de papelera cuando está marcada para vender
    public GameObject oscurecidoVenta;     // velo oscuro encima del icono cuando está marcada

    private Action onClick;

    // Pintado normal (modo equipar). Mantiene la firma original.
    public void Configurar(ItemEquipo item, bool seleccionado, bool equipado, Action alPulsar)
    {
        Pintar(item, seleccionado, equipado, false, alPulsar);
    }

    // Pintado en modo venta múltiple: sin resaltado de selección; muestra papelera
    // y velo oscuro si está marcada para vender.
    public void ConfigurarVenta(ItemEquipo item, bool equipado, bool marcadaVenta, Action alPulsar)
    {
        Pintar(item, false, equipado, marcadaVenta, alPulsar);
    }

    private void Pintar(ItemEquipo item, bool seleccionado, bool equipado, bool marcadaVenta, Action alPulsar)
    {
        onClick = alPulsar;

        if (icono != null)
        {
            Sprite sp = (item != null && CatalogoArteEquipo.Instance != null)
                ? CatalogoArteEquipo.Instance.Obtener(item.slot, item.tier, item.idArte)
                : null;
            icono.sprite = sp;
            icono.enabled = sp != null;
            icono.color = Color.white;
        }

        if (marco != null && item != null)
            marco.color = EquipoTextos.ColorDeTier(item.tier);

        if (resaltadoSeleccion != null)
            resaltadoSeleccion.SetActive(seleccionado);

        if (marcadorEquipado != null)
            marcadorEquipado.SetActive(equipado);

        if (marcadorVenta != null)
            marcadorVenta.SetActive(marcadaVenta);

        if (oscurecidoVenta != null)
            oscurecidoVenta.SetActive(marcadaVenta);

        if (boton != null)
        {
            boton.onClick.RemoveAllListeners();
            boton.onClick.AddListener(() => onClick?.Invoke());
        }
    }
}