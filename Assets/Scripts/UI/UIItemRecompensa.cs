using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// FILA DE RECOMPENSA  (una pieza obtenida en el scroll de resultados)
// · Icono del objeto + marco con el color de su rareza + info del equipo.
// · Mismo criterio de pintado que el inventario (UIItemInventarioBox): el sprite
//   sale de CatalogoArteEquipo y el color del marco de EquipoTextos.ColorDeTier.
// Prefab que instancia UIMazmorra por cada pieza de la recompensa.
// ─────────────────────────────────────────────────────────────────────────────
public class UIItemRecompensa : MonoBehaviour
{
    [SerializeField] private Image icono;                 // imagen del objeto
    [SerializeField] private Image marco;                 // marco coloreado por rareza
    [SerializeField] private TextMeshProUGUI textoInfo;   // descripción del equipo

    public void Configurar(ItemEquipo item)
    {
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

        if (textoInfo != null)
            textoInfo.text = item != null ? EquipoTextos.DescribirDetallado(item) : "";
    }
}
