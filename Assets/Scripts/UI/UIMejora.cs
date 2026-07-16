using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIMejora : MonoBehaviour
{
    [Header("Referencias UI")]
    public Button boton;
    public Image imagenFondo;
    public Image imagenIcono;
    public TextMeshProUGUI textoNivel;
    public GameObject marcaComprada;

    // Campos RENOMBRADOS a propósito (#46): los valores serializados antiguos eran
    // tan oscuros que el borde no se distinguía; al renombrar, Unity los descarta
    // y entran estos defaults saturados (es un borde fino: necesita chillar).
    [Header("Borde del icono por estado")]
    public Color colorBordeComprada = new Color(0.18f, 0.80f, 0.44f);   // verde
    public Color colorBordeDisponible = new Color(0.95f, 0.77f, 0.06f); // dorado
    public Color colorBordeSinOro = new Color(0.91f, 0.30f, 0.24f);     // rojo
    public Color colorBordeBloqueada = new Color(0.35f, 0.35f, 0.42f);  // gris

    private GameManager gameManager;
    private int indiceHeroe;
    private int indiceMejora;

    public void Configurar(GameManager manager, int idHeroe, int idMejora)
    {
        gameManager = manager;
        indiceHeroe = idHeroe;
        indiceMejora = idMejora;

        if (boton == null)
            boton = GetComponent<Button>();

        if (boton == null)
            boton = GetComponentInChildren<Button>();

        if (imagenFondo == null)
            imagenFondo = GetComponent<Image>();

        if (boton != null)
        {
            // Antes el icono abría el popup. Ahora la apertura la gestiona la tarjeta
            // completa (UIHeroe.OnPointerClick). Desactivamos el Button para que el
            // icono sea solo informativo y deje pasar el toque (burbujee) a la tarjeta.
            boton.onClick.RemoveAllListeners();
            boton.enabled = false;
        }

        ActualizarEstado();
    }

    public void ActualizarEstado()
    {
        if (gameManager == null) return;
        if (indiceHeroe < 0 || indiceHeroe >= gameManager.listaHeroes.Count) return;

        Heroe heroe = gameManager.listaHeroes[indiceHeroe];

        if (indiceMejora < 0 || indiceMejora >= heroe.listaMejoras.Count) return;

        Mejora mejora = heroe.listaMejoras[indiceMejora];

        bool debeMostrarse = gameManager.DebeMostrarMejoraEnUI(indiceHeroe, indiceMejora);
        gameObject.SetActive(debeMostrarse);

        if (!debeMostrarse)
            return;

        if (imagenIcono != null && mejora.iconoMejora != null)
            imagenIcono.sprite = mejora.iconoMejora;

        if (textoNivel != null)
            textoNivel.text = mejora.comprada ? "✓" : mejora.nivelNecesario.ToString();

        if (marcaComprada != null)
            marcaComprada.SetActive(mejora.comprada);

        if (imagenFondo != null)
        {
            if (mejora.comprada)
            {
                imagenFondo.color = colorBordeComprada;
            }
            else if (heroe.nivel < mejora.nivelNecesario)
            {
                imagenFondo.color = colorBordeBloqueada;
            }
            else if (gameManager.TieneOroSuficiente(mejora.coste))
            {
                imagenFondo.color = colorBordeDisponible;
            }
            else
            {
                imagenFondo.color = colorBordeSinOro;
            }
        }
    }
}