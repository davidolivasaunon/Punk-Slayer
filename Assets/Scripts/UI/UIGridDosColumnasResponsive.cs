using UnityEngine;
using UnityEngine.UI;

// Ajusta el cellSize de un GridLayoutGroup para repartir N columnas en el ancho disponible.
// COMPATIBLE CON ContentSizeFitter vertical (scroll): lee el ancho del CONTENEDOR PADRE
// (el Viewport del ScrollView), que es estable, y solo recalcula cuando cambia ese ancho.
// Así no entra en conflicto con el ContentSizeFitter, que modifica la ALTURA del Content.
[ExecuteAlways]
[RequireComponent(typeof(GridLayoutGroup))]
public class UIGridDosColumnasResponsive : MonoBehaviour
{
    [Header("Configuración")]
    [SerializeField] private int columnas = 2;
    [SerializeField] private float alturaCelda = 104f;
    [SerializeField] private bool mantenerRelacionAspecto = false;
    [SerializeField] private float relacionAnchoAlto = 1.8f; // ancho / alto

    private GridLayoutGroup grid;
    private RectTransform rectTransform;
    private float ultimoAncho = -1f;

    private void Awake()
    {
        Inicializar();
        ActualizarGrid(true);
    }

    private void OnEnable()
    {
        Inicializar();
        ActualizarGrid(true);
    }

    private void OnRectTransformDimensionsChange()
    {
        // Solo recalculamos si cambió el ANCHO. Los cambios de ALTURA (los que provoca
        // el ContentSizeFitter) se ignoran para no pelearnos con él.
        ActualizarGrid(false);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        Inicializar();
        ActualizarGrid(true);
    }
#endif

    private void Inicializar()
    {
        if (grid == null)
            grid = GetComponent<GridLayoutGroup>();

        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();
    }

    // Ancho del contenedor padre (Viewport). Es estable: no cambia cuando el
    // ContentSizeFitter modifica la altura del Content.
    private float ObtenerAnchoDisponible()
    {
        RectTransform padre = rectTransform.parent as RectTransform;
        if (padre != null && padre.rect.width > 0f)
            return padre.rect.width;
        return rectTransform.rect.width;
    }

    private void ActualizarGrid(bool forzar)
    {
        if (grid == null || rectTransform == null || columnas <= 0)
            return;

        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columnas;

        float anchoTotal = ObtenerAnchoDisponible();
        if (anchoTotal <= 0f)
            return;

        // Si el ancho no cambió, no tocamos el cellSize (rompe el bucle con el fitter).
        if (!forzar && Mathf.Abs(anchoTotal - ultimoAncho) < 0.5f)
            return;

        ultimoAncho = anchoTotal;

        float paddingHorizontal = grid.padding.left + grid.padding.right;
        float spacingTotal = grid.spacing.x * (columnas - 1);

        float anchoDisponible = anchoTotal - paddingHorizontal - spacingTotal;
        float anchoCelda = anchoDisponible / columnas;

        float altoFinal = alturaCelda;
        if (mantenerRelacionAspecto && relacionAnchoAlto > 0f)
            altoFinal = anchoCelda / relacionAnchoAlto;

        grid.cellSize = new Vector2(anchoCelda, altoFinal);
    }
}