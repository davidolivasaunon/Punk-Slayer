using TMPro;
using UnityEngine;

public class UIEstadisticasCombate : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TextMeshProUGUI textoDpc;
    [SerializeField] private TextMeshProUGUI textoDps;

    [Header("Configuración")]
    [SerializeField] private float intervaloActualizacion = 0.1f;

    private float tiempoHastaActualizar;

    private void Reset()
    {
        gameManager = FindAnyObjectByType<GameManager>();
    }

    private void OnEnable()
    {
        tiempoHastaActualizar = 0f;
        ActualizarTextos();
    }

    private void Update()
    {
        tiempoHastaActualizar -= Time.unscaledDeltaTime;

        if (tiempoHastaActualizar > 0f)
            return;

        tiempoHastaActualizar = intervaloActualizacion;
        ActualizarTextos();
    }

    private void ActualizarTextos()
    {
        if (gameManager == null)
        {
            gameManager = FindAnyObjectByType<GameManager>();

            if (gameManager == null)
                return;
        }

        double dpc = gameManager.ObtenerDpcRealActual();
        double dps = gameManager.ObtenerDpsRealActual();

        if (textoDpc != null)
            textoDpc.text = "DPC: " + gameManager.FormatearNumero(dpc);

        if (textoDps != null)
            textoDps.text = "DPS: " + gameManager.FormatearNumero(dps);
    }
}