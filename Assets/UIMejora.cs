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

    [Header("Colores")]
    public Color colorComprada = Color.green;
    public Color colorDisponibleConDinero = Color.green;
    public Color colorDisponibleSinDinero = Color.yellow;
    public Color colorFaltaNivel = Color.gray;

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
            boton.onClick.RemoveAllListeners();
            boton.onClick.AddListener(AbrirPopup);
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
                imagenFondo.color = colorComprada;
            }
            else if (heroe.nivel < mejora.nivelNecesario)
            {
                imagenFondo.color = colorFaltaNivel;
            }
            else if (gameManager.TieneOroSuficiente(mejora.coste))
            {
                imagenFondo.color = colorDisponibleConDinero;
            }
            else
            {
                imagenFondo.color = colorDisponibleSinDinero;
            }
        }

        // Aunque no se pueda comprar todavía, el botón abre el popup del héroe.
        if (boton != null)
            boton.interactable = true;
    }

    private void AbrirPopup()
    {
        if (gameManager != null)
            gameManager.AbrirPopupMejorasHeroe(indiceHeroe);
    }
}
