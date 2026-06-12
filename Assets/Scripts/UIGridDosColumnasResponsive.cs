using UnityEngine;
using UnityEngine.UI;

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

    private void Awake()
    {
        Inicializar();
        ActualizarGrid();
    }

    private void OnEnable()
    {
        Inicializar();
        ActualizarGrid();
    }

    private void OnRectTransformDimensionsChange()
    {
        ActualizarGrid();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        Inicializar();
        ActualizarGrid();
    }
#endif

    private void Inicializar()
    {
        if (grid == null)
            grid = GetComponent<GridLayoutGroup>();

        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();
    }

    private void ActualizarGrid()
    {
        if (grid == null || rectTransform == null || columnas <= 0)
            return;

        // Sincronizar el número de columnas con el Grid
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columnas;

        float anchoTotal = rectTransform.rect.width;

        float paddingHorizontal = grid.padding.left + grid.padding.right;
        float spacingTotal = grid.spacing.x * (columnas - 1);

        float anchoDisponible = anchoTotal - paddingHorizontal - spacingTotal;
        float anchoCelda = anchoDisponible / columnas;

        float altoFinal = alturaCelda;

        if (mantenerRelacionAspecto && relacionAnchoAlto > 0f)
        {
            altoFinal = anchoCelda / relacionAnchoAlto;
        }

        grid.cellSize = new Vector2(anchoCelda, altoFinal);
    }
}