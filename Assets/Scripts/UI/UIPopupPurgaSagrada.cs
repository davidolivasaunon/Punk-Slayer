using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIPopupPurgaSagrada : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameManager gameManager;

    [Header("Panel")]
    [SerializeField] private GameObject panelPopup;

    [Header("Textos")]
    [SerializeField] private TextMeshProUGUI textoTitulo;
    [SerializeField] private TextMeshProUGUI textoDescripcion;
    [SerializeField] private TextMeshProUGUI textoEsquirlasGanadas;
    [SerializeField] private TextMeshProUGUI textoAviso;

    [Header("Botones")]
    [SerializeField] private Button botonConfirmar;
    [SerializeField] private Button botonCancelar;
    [SerializeField] private TextMeshProUGUI textoBotonConfirmar;

    // Última preview pintada: el popup se repinta solo si cambia mientras está
    // abierto (el piso máximo puede subir con el juego corriendo detrás).
    private long previewVista = -1;

    private void Awake()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();

        if (botonCancelar != null)
        {
            botonCancelar.onClick.RemoveListener(Cerrar);
            botonCancelar.onClick.AddListener(Cerrar);
        }

        if (botonConfirmar != null)
        {
            botonConfirmar.onClick.RemoveListener(ConfirmarPurga);
            botonConfirmar.onClick.AddListener(ConfirmarPurga);
        }

        Cerrar();
    }

    public void Abrir()
    {
        if (panelPopup != null)
            panelPopup.SetActive(true);

        ActualizarContenido();
    }

    // Este componente vive en un objeto siempre activo (el panel es un hijo), así
    // que solo vigila cuando el popup está abierto de verdad.
    private void Update()
    {
        if (gameManager == null || panelPopup == null || !panelPopup.activeInHierarchy)
            return;

        if (gameManager.CalcularEsquirlasGanadasPorPurga() != previewVista)
            ActualizarContenido();
    }

    public void Cerrar()
    {
        if (panelPopup != null)
            panelPopup.SetActive(false);
    }

    private void ActualizarContenido()
    {
        if (gameManager == null)
            return;

        long esquirlasGanadas = gameManager.CalcularEsquirlasGanadasPorPurga();
        previewVista = esquirlasGanadas;
        bool puedePurgar = esquirlasGanadas > 0;
        int pisoMinimo = gameManager.ObtenerPisoMinimoEsquirlasSagradas();

        if (textoTitulo != null)
            textoTitulo.text = "Purga Sagrada";

        if (textoDescripcion != null)
        {
            textoDescripcion.text =
                "Eva abrirá el velo y limpiará este mundo corrupto.\n\n" +
                "Perderás el oro, los niveles de héroes y las mejoras compradas de esta run, " +
                "pero conservarás tus Esquirlas Sagradas y el progreso permanente.";
        }

        if (textoEsquirlasGanadas != null)
            textoEsquirlasGanadas.text = $"Ganarás: {esquirlasGanadas} {IconosMoneda.Esquirlas}";

        if (textoAviso != null)
        {
            if (puedePurgar)
            {
                textoAviso.text =
                    "Esta acción reiniciará el mundo actual.\n" +
                    "Los beneficios permanentes se conservarán.";
            }
            else
            {
                textoAviso.text =
                    $"Aún no puedes obtener Esquirlas Sagradas.\n" +
                    $"Alcanza al menos el piso {pisoMinimo} para iniciar una Purga útil.";
            }
        }

        if (botonConfirmar != null)
            botonConfirmar.interactable = puedePurgar;

        if (textoBotonConfirmar != null)
            textoBotonConfirmar.text = puedePurgar ? "PURGAR" : "NO DISPONIBLE";
    }

    private void ConfirmarPurga()
    {
        if (gameManager == null)
            return;

        if (!gameManager.PuedeEjecutarPurgaSagrada())
        {
            ActualizarContenido();
            return;
        }

        gameManager.EjecutarPurgaSagrada();

        Cerrar();
    }
}