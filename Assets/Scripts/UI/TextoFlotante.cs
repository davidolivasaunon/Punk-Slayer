using UnityEngine;
using TMPro;

public class TextoFlotante : MonoBehaviour
{
    public TextMeshProUGUI textoDaño;
    public float velocidadSubida = 150f; // Píxeles por segundo en la UI
    public float tiempoDeVida = 0.7f;    // Cuánto dura el número en pantalla
    
    private Color colorOriginal;
    private float cronometro = 0f;

    // Esta función la llamará el GameManager para configurar el número y el color.
    // Resetea el cronómetro para poder REUTILIZAR el objeto desde un pool.
    public void Inicializar(string texto, Color color)
    {
        textoDaño.text = texto;
        colorOriginal = color;
        textoDaño.color = colorOriginal;
        cronometro = 0f;
    }

    void Update()
    {
        // 1. Mover el texto hacia arriba en el espacio de la UI
        transform.localPosition += Vector3.up * velocidadSubida * Time.deltaTime;

        // 2. Calcular el desvanecimiento progresivo (Fade Out)
        cronometro += Time.deltaTime;
        float alpha = Mathf.Lerp(1f, 0f, cronometro / tiempoDeVida);
        textoDaño.color = new Color(colorOriginal.r, colorOriginal.g, colorOriginal.b, alpha);

        // 3. Al acabar su tiempo se DESACTIVA (no se destruye) para reutilizarlo
        //    desde el pool del GameManager: evita Instantiate/Destroy por golpe.
        if (cronometro >= tiempoDeVida)
        {
            gameObject.SetActive(false);
        }
    }
}