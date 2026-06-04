using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIAmuletoPrestigio : MonoBehaviour
{
    [Header("Textos")]
    [SerializeField] private TextMeshProUGUI textoNombre;
    [SerializeField] private TextMeshProUGUI textoDescripcion;
    [SerializeField] private TextMeshProUGUI textoNivel;
    [SerializeField] private TextMeshProUGUI textoCoste;
    [SerializeField] private TextMeshProUGUI textoBotonComprar;

    [Header("Botón")]
    [SerializeField] private Button botonComprar;

    private GameManager gameManager;
    private UIPanelAmuletosPrestigio panelPadre;
    private AmuletoPrestigio amuleto;

    public void Configurar(GameManager nuevoGameManager, UIPanelAmuletosPrestigio nuevoPanelPadre, AmuletoPrestigio nuevoAmuleto)
    {
        gameManager = nuevoGameManager;
        panelPadre = nuevoPanelPadre;
        amuleto = nuevoAmuleto;

        if (botonComprar != null)
        {
            botonComprar.onClick.RemoveListener(Comprar);
            botonComprar.onClick.AddListener(Comprar);
        }

        Actualizar();
    }

    public void Actualizar()
    {
        if (gameManager == null || amuleto == null)
            return;

        int nivelActual = gameManager.ObtenerNivelAmuletoPrestigio(amuleto.id);
        bool estaMaximo = gameManager.AmuletoPrestigioEstaAlMaximo(amuleto.id);
        bool puedeComprar = gameManager.PuedeComprarNivelAmuletoPrestigio(amuleto.id);
        long coste = gameManager.CalcularCosteSiguienteNivelAmuletoPrestigio(amuleto.id);

        if (textoNombre != null)
            textoNombre.text = amuleto.nombre;

        if (textoDescripcion != null)
            textoDescripcion.text = amuleto.descripcion;

        if (textoNivel != null)
            textoNivel.text = $"Nivel {nivelActual}/{amuleto.nivelMaximo}";

        if (textoCoste != null)
        {
            if (estaMaximo)
                textoCoste.text = "Coste: MAX";
            else
                textoCoste.text = $"Coste: {coste} Esquirlas";
        }

        if (botonComprar != null)
            botonComprar.interactable = puedeComprar;

        if (textoBotonComprar != null)
        {
            if (estaMaximo)
                textoBotonComprar.text = "MAX";
            else if (puedeComprar)
                textoBotonComprar.text = "COMPRAR";
            else
                textoBotonComprar.text = "SIN ESQUIRLAS";
        }
    }

    private void Comprar()
    {
        if (gameManager == null || amuleto == null)
            return;

        bool comprado = gameManager.ComprarNivelAmuletoPrestigio(amuleto.id);

        if (comprado && panelPadre != null)
        {
            panelPadre.ActualizarPanel();
        }
        else
        {
            Actualizar();
        }
    }
}