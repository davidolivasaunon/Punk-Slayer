using System;
using UnityEngine;
using UnityEngine.UI;

// Una caja del grid del inventario: imagen del item, marco de rareza y un
// resaltado que se enciende cuando está seleccionado.
public class UIItemInventarioBox : MonoBehaviour
{
    public Button boton;
    public Image icono;
    public Image marco;
    public GameObject resaltadoSeleccion; // borde grueso cuando está seleccionado

    private Action onClick;

    public void Configurar(ItemEquipo item, bool seleccionado, Action alPulsar)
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

        if (boton != null)
        {
            boton.onClick.RemoveAllListeners();
            boton.onClick.AddListener(() => onClick?.Invoke());
        }
    }
}