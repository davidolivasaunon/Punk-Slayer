using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// RANURA DE FORJA  (un substat de la pieza)
// · Muestra nombre del substat, su valor actual y el RANGO en que rola.
// · Botón a la derecha para BLOQUEAR (si está bloqueado, la forja no lo modifica).
// Prefab que instancia UIForja, una por substat.
// ─────────────────────────────────────────────────────────────────────────────
public class UIFilaForja : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textoNombre;   // "Ataque"
    [SerializeField] private TextMeshProUGUI textoValor;    // "+12%"
    [SerializeField] private TextMeshProUGUI textoRango;    // "rango 5% – 45%"
    [SerializeField] private Button botonBloquear;
    [SerializeField] private GameObject indicadorBloqueado; // candado cerrado (se ve si bloqueado)
    [SerializeField] private GameObject indicadorAbierto;   // candado abierto (opcional)

    private Action alAlternar;

    private void Awake()
    {
        if (botonBloquear != null)
            botonBloquear.onClick.AddListener(() => alAlternar?.Invoke());
    }

    public void Configurar(TipoBonusEquipo tipo, double valor, double rangoMin, double rangoMax,
                           bool bloqueado, Action alAlternarBloqueo)
    {
        alAlternar = alAlternarBloqueo;

        if (textoNombre != null) textoNombre.text = EquipoTextos.EtiquetaBonus(tipo);
        if (textoValor != null) textoValor.text = "+" + EquipoTextos.FormatearValorBonus(tipo, valor);
        if (textoRango != null)
            textoRango.text = $"{EquipoTextos.FormatearValorBonus(tipo, rangoMin)} – {EquipoTextos.FormatearValorBonus(tipo, rangoMax)}";

        if (indicadorBloqueado != null) indicadorBloqueado.SetActive(bloqueado);
        if (indicadorAbierto != null) indicadorAbierto.SetActive(!bloqueado);
    }
}
