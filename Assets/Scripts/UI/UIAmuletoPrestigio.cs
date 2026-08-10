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
            // Etiqueta de nivel: sin "/0" para los amuletos sin tope.
            string etiquetaNivel = amuleto.sinTope
                ? $"Nivel {nivelActual}"
                : $"Nivel {nivelActual}/{amuleto.nivelMaximo}";

            string efecto;

            if (amuleto.modoEfecto == ModoEfectoAmuleto.Multiplicativo)
            {
                // Efecto REAL multiplicativo: valor^nivel (no nivel*valor).
                double factor = System.Math.Pow(amuleto.valorPorNivel, nivelActual);
                efecto = $"×{gameManager.FormatearNumero(factor)} (×{amuleto.valorPorNivel:0.##}/nivel)";
            }
            else
            {
                // Aditivo: bonus (+) o reductor (−).
                bool esReductor =
                    amuleto.tipoEfecto == TipoEfectoAmuletoPrestigio.ReduccionCooldownHabilidades ||
                    amuleto.tipoEfecto == TipoEfectoAmuletoPrestigio.ReduccionCosteHeroes ||
                    amuleto.tipoEfecto == TipoEfectoAmuletoPrestigio.ReduccionVidaMaximaJefe;

                string signo = esReductor ? "−" : "+";
                double bonusPorNivel = amuleto.valorPorNivel * 100.0;
                double bonusTotal = nivelActual * bonusPorNivel;
                efecto = $"{signo}{bonusTotal:0.#}% ({signo}{bonusPorNivel:0.#}%/nivel)";
            }

             textoNivel.text = $"{etiquetaNivel}   <color=#C77DFF>{efecto}</color>";
        }

        if (textoCoste != null)
        {
            if (estaMaximo)
                textoCoste.text = "Coste: MAX";
            else
                textoCoste.text = $"{coste} {IconosMoneda.Esquirlas}";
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