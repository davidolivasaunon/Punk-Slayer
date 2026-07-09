using System;
using System.Collections;
using UnityEngine;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// CUENTA ATRÁS HASTA EL RESET DIARIO DE INTENTOS  (panel de lista de mazmorras)
// · Puramente visual: no lee ni escribe el estado de ninguna mazmorra, solo
//   calcula el tiempo hasta la próxima medianoche UTC (mismo criterio que
//   ControladorMazmorra.ComprobarResetDiario).
// · Colócalo UNA vez en el panel de la lista (el reset es global, no por fila).
// ─────────────────────────────────────────────────────────────────────────────
public class UITemporizadorResetMazmorras : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textoCuentaAtras;
    [Tooltip("Formato del texto; {0} es el HH:mm:ss restante.")]
    // "Intentos", no "llaves": las Llaves reales (moneda permanente) NO se renuevan;
    // lo que rellena el reset diario son los intentos.
    [SerializeField] private string formato = "Los intentos se renuevan en {0}";

    private Coroutine rutina;

    private void OnEnable()
    {
        rutina = StartCoroutine(ActualizarCadaSegundo());
    }

    private void OnDisable()
    {
        if (rutina != null) StopCoroutine(rutina);
    }

    private IEnumerator ActualizarCadaSegundo()
    {
        var espera = new WaitForSeconds(1f);
        while (true)
        {
            Actualizar();
            yield return espera;
        }
    }

    private void Actualizar()
    {
        if (textoCuentaAtras == null) return;

        DateTime ahora = DateTime.UtcNow;
        DateTime proximoReset = ahora.Date.AddDays(1);
        TimeSpan restante = proximoReset - ahora;
        if (restante < TimeSpan.Zero) restante = TimeSpan.Zero;

        textoCuentaAtras.text = string.Format(formato,
            $"{(int)restante.TotalHours:00}:{restante.Minutes:00}:{restante.Seconds:00}");
    }
}
