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

    [Header("Icono")]
    [SerializeField] private Image imagenIcono;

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

        if (imagenIcono != null && amuleto.icono != null)
            imagenIcono.sprite = amuleto.icono;

        if (textoDescripcion != null)
            textoDescripcion.text = amuleto.descripcion;

        if (textoNivel != null)
        {
            double bonusPorNivel = amuleto.valorPorNivel * 100.0;
            double bonusTotal = nivelActual * bonusPorNivel;

            // Los amuletos reductores (CD, coste héroes, vida jefe) se muestran con signo "−".
            bool esReductor =
                amuleto.tipoEfecto == TipoEfectoAmuletoPrestigio.ReduccionCooldownHabilidades ||
                amuleto.tipoEfecto == TipoEfectoAmuletoPrestigio.ReduccionCosteHeroes ||
                amuleto.tipoEfecto == TipoEfectoAmuletoPrestigio.ReduccionVidaMaximaJefe;

            string signo = esReductor ? "−" : "+";

            textoNivel.text =
                $"Nivel {nivelActual}/{amuleto.nivelMaximo}   " +
                $"<color=#C8963E>{signo}{bonusTotal:0.#}%</color> ({signo}{bonusPorNivel:0.#}%/nivel)";
        }

        if (textoCoste != null)
        {
            if (estaMaximo)
                textoCoste.text = "Coste: MAX";
            else
                textoCoste.text = $"{coste} Esq";
        }

        if (botonComprar != null)
            botonComprar.interactable = puedeComprar;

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