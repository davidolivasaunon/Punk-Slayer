using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UIPanelAmuletosPrestigio : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameManager gameManager;

    [Header("Panel")]
    [SerializeField] private GameObject contenidoAmuletos;
    [SerializeField] private GameObject panelBloqueado;

    [Header("Textos")]
    [SerializeField] private TextMeshProUGUI textoEsquirlas;
    // La preview "al purgar ganarías" ya solo vive en el popup de la Purga
    // (UIPopupPurgaSagrada). Aquí se mantiene la referencia solo para poder
    // apagar el objeto si sigue colgado en la escena.
    [SerializeField] private TextMeshProUGUI textoEsquirlasPorPurga;
    [SerializeField] private TextMeshProUGUI textoBloqueado;

    [Header("Lista")]
    [SerializeField] private Transform contenedorAmuletos;
    [SerializeField] private UIAmuletoPrestigio prefabTarjetaAmuleto;

    private readonly List<UIAmuletoPrestigio> tarjetasCreadas = new List<UIAmuletoPrestigio>();

    // Último valor pintado: el panel se repinta solo cuando cambia (purga,
    // recompensas del popup, compra/venta...), sin esperar a reabrirlo.
    private long esquirlasVistas = -1;

    private void Awake()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();
    }

    private void OnEnable()
    {
        ConstruirSiHaceFalta();
        ActualizarPanel();
    }

    // Con el panel abierto, vigila las esquirlas y repinta al vuelo.
    // Inactivo = no corre (coste cero).
    private void Update()
    {
        if (gameManager == null)
            return;

        if (gameManager.ObtenerEsquirlasSagradas() != esquirlasVistas)
            ActualizarPanel();
    }

    public void ConstruirSiHaceFalta()
    {
        if (gameManager == null)
            return;

        if (contenedorAmuletos == null || prefabTarjetaAmuleto == null)
            return;

        if (tarjetasCreadas.Count > 0)
            return;

        List<AmuletoPrestigio> amuletos = gameManager.ObtenerAmuletosPrestigioDisponibles();

        if (amuletos == null)
            return;

        for (int i = 0; i < amuletos.Count; i++)
        {
            AmuletoPrestigio amuleto = amuletos[i];

            if (amuleto == null)
                continue;

            UIAmuletoPrestigio tarjeta = Instantiate(prefabTarjetaAmuleto, contenedorAmuletos);
            tarjeta.Configurar(gameManager, this, amuleto);

            tarjetasCreadas.Add(tarjeta);
        }
    }

    public void ActualizarPanel()
    {
        if (gameManager == null)
            return;

        bool desbloqueado = gameManager.PrimeraPurgaRealizada();

        if (contenidoAmuletos != null)
            contenidoAmuletos.SetActive(desbloqueado);

        if (panelBloqueado != null)
            panelBloqueado.SetActive(!desbloqueado);

        if (textoBloqueado != null)
        {
            textoBloqueado.text =
                "Los Amuletos permanecen sellados.\n" +
                "Realiza tu primera Purga Sagrada para despertar este poder.";
        }

        esquirlasVistas = gameManager.ObtenerEsquirlasSagradas();

        if (textoEsquirlas != null)
            textoEsquirlas.text = $"{esquirlasVistas} {IconosMoneda.Esquirlas}";

        if (textoEsquirlasPorPurga != null && textoEsquirlasPorPurga.gameObject.activeSelf)
            textoEsquirlasPorPurga.gameObject.SetActive(false);

        for (int i = 0; i < tarjetasCreadas.Count; i++)
        {
            if (tarjetasCreadas[i] != null)
                tarjetasCreadas[i].Actualizar();
        }
    }
}