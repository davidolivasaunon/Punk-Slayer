using UnityEngine;
using TMPro;

public class TextoFlotante : MonoBehaviour
{
    public TextMeshProUGUI textoDaño;
    public float velocidadSubida = 150f; // Píxeles por segundo en la UI
    public float tiempoDeVida = 0.7f;    // Cuánto dura el número en pantalla
    
    private Color colorOriginal;
    private float cronometro = 0f;

    // Esta función la llamará el GameManager para configurar el número y el color
    public void Inicializar(string texto, Color color)
    {
        textoDaño.text = texto;
        colorOriginal = color;
        textoDaño.color = colorOriginal;
    }

    void Update()
    {
        // 1. Mover el texto hacia arriba en el espacio de la UI
        transform.localPosition += Vector3.up * velocidadSubida * Time.deltaTime;

        // 2. Calcular el desvanecimiento progresivo (Fade Out)
        cronometro += Time.deltaTime;
        float alpha = Mathf.Lerp(1f, 0f, cronometro / tiempoDeVida);
        textoDaño.color = new Color(colorOriginal.r, colorOriginal.g, colorOriginal.b, alpha);

        // 3. Suicidio del objeto cuando se acaba su tiempo
        if (cronometro >= tiempoDeVida)
        {
            Destroy(gameObject);
        }
    }
}