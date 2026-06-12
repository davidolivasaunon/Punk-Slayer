using System;
using UnityEngine;
using UnityEngine.UI;

// Un slot de la rejilla de equipo. Muestra la imagen del item equipado y un marco
// cuyo color indica la rareza. Avisa al pulsarlo (para abrir el popup de inventario).
public class UISlotEquipo : MonoBehaviour
{
    [Header("Qué hueco es este (ponlo en el inspector)")]
    public PosicionEquipo posicion;

    [Header("Refs visuales")]
    public Button boton;
    public Image icono;   // imagen del item (su sprite lo pone el script desde el catálogo)
    public Image marco;   // borde de rareza (lo tiñe el script). Puede ser la Image del propio botón.

    [Header("Aspecto cuando está vacío")]
    public Color colorMarcoVacio = new Color(0.22f, 0.22f, 0.22f, 1f);

    private Action onClick;

    public void Inicializar(Action alPulsar)
    {
        onClick = alPulsar;

        if (boton != null)
        {
            boton.onClick.RemoveAllListeners();
            boton.onClick.AddListener(() => onClick?.Invoke());
        }
    }

    public void Pintar(ItemEquipo item)
    {
        bool ocupado = item != null;

        // Icono: el sprite del item resuelto desde el catálogo (null si aún no hay arte).
        if (icono != null)
        {
            Sprite sp = (ocupado && CatalogoArteEquipo.Instance != null)
                ? CatalogoArteEquipo.Instance.Obtener(item.slot, item.tier, item.idArte)
                : null;

            icono.sprite = sp;
            icono.enabled = sp != null;   // si no hay arte todavía, no se muestra el icono
            icono.color = Color.white;
        }

        // Marco: color del tier si hay pieza, gris neutro si está vacío.
        if (marco != null)
            marco.color = ocupado ? EquipoTextos.ColorDeTier(item.tier) : colorMarcoVacio;
    }
}