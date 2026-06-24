using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// FILA DE LA TABLA DE BOTÍN  (un tier: punto de color, nombre, barra y %)
// Prefab que instancia UIMazmorra por cada tier con probabilidad > 0.
// ─────────────────────────────────────────────────────────────────────────────
public class UIFilaBotin : MonoBehaviour
{
    [SerializeField] private Image punto;          // punto de color del tier
    [SerializeField] private Image barraRelleno;   // relleno de la barra (filled o ancho)
    [SerializeField] private TextMeshProUGUI textoNombre;     // etiqueta del tier
    [SerializeField] private TextMeshProUGUI textoPorcentaje; // "45%"

    // porcentaje en 0..100.
    public void Configurar(TierEquipo tier, float porcentaje)
    {
        Color color = EquipoTextos.ColorDeTier(tier);

        if (punto != null) punto.color = color;
        if (barraRelleno != null)
        {
            barraRelleno.color = color;
            // Si la barra es de tipo Filled, fillAmount es 0..1; si no, no estorba.
            barraRelleno.fillAmount = Mathf.Clamp01(porcentaje / 100f);
        }
        if (textoNombre != null) textoNombre.text = EquipoTextos.EtiquetaTier(tier);
        if (textoPorcentaje != null) textoPorcentaje.text = porcentaje.ToString("0") + "%";
    }
}
