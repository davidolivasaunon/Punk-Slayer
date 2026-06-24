using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// PUENTE MUNDO → UI  (Ruta B · huesos 2D / Sprite Skinning)
// · Un personaje riggeado con huesos 2D vive en el MUNDO (SpriteRenderer + Sprite
//   Skin), NO dentro de un Canvas. Este componente lo "trae" a la UI: una cámara
//   ortográfica dedicada enfoca al rig y lo vuelca en un RenderTexture que se pinta
//   en ESTE RawImage.
// · Gracias a esto, el AnimadorCombate sigue funcionando IGUAL: mueve este RawImage
//   (embestida/retroceso) como antes movía la Image, y el Animator del rig (asignado
//   en 'monstruoAnimator'/'heroeAnimator') pone la pose. No hay que tocar el motor.
// · Va en el GameObject del RawImage. La cámara debe ser ORTOGRÁFICA, con fondo
//   transparente (alfa 0), y enfocar SOLO al rig (colócalo apartado del resto).
// · El RenderTexture se crea/recrea solo al tamaño del RawImage (incluido cambio de
//   resolución o de layout) y se libera al desactivarse: sin fugas de memoria.
// ─────────────────────────────────────────────────────────────────────────────
[ExecuteAlways]
[RequireComponent(typeof(RawImage))]
[DisallowMultipleComponent]
public class RigMundoEnUI : MonoBehaviour
{
    [Header("Fuente en el mundo")]
    [Tooltip("Cámara ortográfica dedicada que enfoca al rig en el mundo. " +
             "Debe tener fondo transparente (Solid Color con alfa 0).")]
    [SerializeField] private Camera camaraRig;

    [Header("Calidad del volcado")]
    [Tooltip("Multiplica la resolución del RenderTexture respecto al tamaño en pantalla " +
             "del RawImage. 1 = nitidez de pantalla; 2 = más nítido (más memoria/relleno).")]
    [SerializeField, Range(1, 3)] private int superMuestreo = 2;

    private RawImage destino;
    private RenderTexture rt;
    private Vector2Int tamActual;
    private bool avisadoSinCamara;

    /// <summary>Cámara que renderiza el rig (por si otro script la necesita).</summary>
    public Camera Camara => camaraRig;

    private void Awake()
    {
        destino = GetComponent<RawImage>();
    }

    private void OnEnable()  => Regenerar();
    private void Start()     => Regenerar();
    private void OnDisable() => Liberar();

    // Red de seguridad: si el RT aún no se ha creado (p. ej. el Canvas todavía no
    // había calculado el tamaño del RawImage en OnEnable/Start), reintentamos cada
    // frame hasta lograrlo. Una vez creado, no vuelve a entrar (rt deja de ser null).
    private void LateUpdate()
    {
        if (rt == null && camaraRig != null) Regenerar();

        // En modo edición la cámara con RenderTexture NO repinta sola, así que el
        // RawImage se vería en blanco. La forzamos a renderizar para que el monstruo
        // se vea en el Game view también fuera de Play (lo que ves es lo que hay).
        if (!Application.isPlaying && camaraRig != null && rt != null)
            camaraRig.Render();
    }

    // Unity envía este mensaje cuando cambia el tamaño del RectTransform (layout,
    // cambio de resolución de pantalla, anclajes…): recreamos el RT a la medida nueva.
    private void OnRectTransformDimensionsChange() => Regenerar();

    // Crea (o recrea) el RenderTexture al tamaño actual del RawImage y lo cablea
    // cámara → RT → RawImage. No hace nada si el tamaño no cambió.
    private void Regenerar()
    {
        if (destino == null) destino = GetComponent<RawImage>();
        if (destino == null) return;

        if (camaraRig == null)
        {
            if (!avisadoSinCamara)
            {
                Debug.LogWarning($"[RigMundoEnUI] '{name}' no tiene cámara asignada; " +
                                 "no hay nada que volcar. Asigna 'Camara Rig' en el inspector.", this);
                avisadoSinCamara = true;
            }
            return;
        }

        Vector2 r = destino.rectTransform.rect.size;
        int w = Mathf.Clamp(Mathf.RoundToInt(r.x * superMuestreo), 16, 4096);
        int h = Mathf.Clamp(Mathf.RoundToInt(r.y * superMuestreo), 16, 4096);
        if (w <= 16 && h <= 16) return; // aún sin layout válido

        // Si ya tenemos un RT del tamaño correcto, no hacemos nada (evita recrear cada frame).
        if (rt != null && tamActual.x == w && tamActual.y == h) return;

        Liberar();

        rt = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32)
        {
            name = $"RT_{name}",
            antiAliasing = 1,
            useMipMap = false,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };
        rt.Create();
        tamActual = new Vector2Int(w, h);

        camaraRig.targetTexture = rt;
        camaraRig.enabled = true;   // por si quedó desactivada
        destino.texture = rt;
    }

    // Suelta el RenderTexture y desconecta cámara y RawImage (sin fugas de memoria).
    private void Liberar()
    {
        if (camaraRig != null && camaraRig.targetTexture == rt)
            camaraRig.targetTexture = null;
        if (destino != null && destino.texture == rt)
            destino.texture = null;

        if (rt != null)
        {
            rt.Release();
            if (Application.isPlaying) Destroy(rt);
            else DestroyImmediate(rt);
            rt = null;
        }
        tamActual = Vector2Int.zero;
    }
}
