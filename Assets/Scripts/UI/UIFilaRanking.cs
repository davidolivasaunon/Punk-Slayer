using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Una fila del ranking: puesto, nombre y score. Se resalta si es el jugador.
public class UIFilaRanking : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textoPuesto;
    [SerializeField] private TextMeshProUGUI textoNombre;
    [SerializeField] private TextMeshProUGUI textoScore;
    [SerializeField] private Image avatar;
    [SerializeField] private Image fondo;
    [SerializeField] private Color colorNormal = new Color(0f, 0f, 0f, 0f);
    [SerializeField] private Color colorEsYo = new Color(0.78f, 0.59f, 0.24f, 0.35f);

    public void Configurar(int puesto, string nombre, string score, bool esYo, Sprite iconoAvatar)
    {
        if (textoPuesto != null) textoPuesto.text = $"#{puesto}";
        if (textoNombre != null) textoNombre.text = nombre;
        if (textoScore != null) textoScore.text = score;
        if (fondo != null) fondo.color = esYo ? colorEsYo : colorNormal;
        if (avatar != null)
        {
            avatar.sprite = iconoAvatar;
            avatar.enabled = iconoAvatar != null;
        }
    }
}