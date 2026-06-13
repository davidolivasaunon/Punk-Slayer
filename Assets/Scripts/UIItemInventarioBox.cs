using System;
using UnityEngine;
using UnityEngine.UI;

// Una caja del grid del inventario: imagen del item, marco de rareza, resaltado
// de selección y marcador de "equipada en este loadout".
public class UIItemInventarioBox : MonoBehaviour
{
    public Button boton;
    public Image icono;
    public Image marco;
    public GameObject resaltadoSeleccion; // borde grueso cuando está seleccionado
    public GameObject marcadorEquipado;   // badge cuando ya está equipada (opcional)

    private Action onClick;

    public void Configurar(ItemEquipo item, bool seleccionado, bool equipado, Action alPulsar)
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

        if (boton != null)
        {
            boton.onClick.RemoveAllListeners();
            boton.onClick.AddListener(() => onClick?.Invoke());
        }
    }

    // Compatibilidad con la firma antigua.
    public void Configurar(ItemEquipo item, bool seleccionado, Action alPulsar)
    {
        Configurar(item, seleccionado, false, alPulsar);
    }
}