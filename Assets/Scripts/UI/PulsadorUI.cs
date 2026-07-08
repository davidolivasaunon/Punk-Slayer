using UnityEngine;

// Late (crece↔encoge) la escala de un RectTransform mientras el componente está
// ACTIVO/HABILITADO. Reutilizable para llamar la atención:
//   · En un objeto que se SetActive(true) al aparecer (p. ej. el cofre de botín nuevo):
//     el latido arranca solo al mostrarse.
//   · En un objeto siempre visible cuya animación se enciende/apaga por estado
//     (p. ej. la imagen de recompensa de los cofres): togglear 'enabled'.
[DisallowMultipleComponent]
public class PulsadorUI : MonoBehaviour
{
    [Tooltip("Cuánto crece/encoge respecto a su tamaño base (0.08 = ±8%).")]
    [SerializeField] private float amplitud = 0.08f;
    [Tooltip("Velocidad del latido.")]
    [SerializeField] private float velocidad = 5f;

    private RectTransform rt;
    private Vector3 escalaBase = Vector3.one;
    private bool baseCapturada;

    private void Awake()
    {
        rt = transform as RectTransform;
        if (!baseCapturada && rt != null)
        {
            escalaBase = rt.localScale;
            baseCapturada = true;
        }
    }

    private void OnEnable()
    {
        if (rt == null) rt = transform as RectTransform;
    }

    // Al apagarse deja el tamaño en reposo (no congelado a mitad del latido).
    private void OnDisable()
    {
        if (rt != null && baseCapturada) rt.localScale = escalaBase;
    }

    private void Update()
    {
        if (rt == null) return;
        float p = 1f + Mathf.Sin(Time.time * velocidad) * amplitud;
        rt.localScale = escalaBase * p;
    }
}
