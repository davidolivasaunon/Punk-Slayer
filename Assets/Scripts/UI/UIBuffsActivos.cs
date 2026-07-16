using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// INDICADOR DE BUFFS ACTIVOS  (chips "×2 · 2:34", uno por tipo de buff)
// · GestorBuffs es pura lógica sin UI; este componente solo PINTA: muestra el
//   chip de cada tipo mientras su buff está activo (multiplicador + cuenta
//   atrás) y lo oculta al caducar. Sin buffs no se ve nada.
// · Los chips son objetos REALES de la escena creados por la herramienta
//   Punk Slayer/Recompensas/Crear chips de buffs (en EnemyArea): muévelos y
//   ponles arte en el campo 'icono' a gusto. Al vivir bajo EnemyArea, los
//   paneles que se abren encima los tapan (mismo criterio que el popup fugaz).
// ─────────────────────────────────────────────────────────────────────────────
public class UIBuffsActivos : MonoBehaviour
{
    [System.Serializable]
    public class Chip
    {
        public TipoBuff tipo = TipoBuff.Oro;
        public GameObject raiz;          // chip entero (se muestra/oculta solo)
        public Image icono;              // placeholder de color sólido; ponle arte
        public TextMeshProUGUI texto;    // "×2 · 2:34"

        // Para el parpadeo de caducidad; se crea en runtime si el chip no lo trae.
        [System.NonSerialized] public CanvasGroup grupo;
    }

    [SerializeField] private Chip[] chips = new Chip[0];

    [Tooltip("En los últimos segundos del buff el chip parpadea como aviso. 0 = sin parpadeo.")]
    [SerializeField] private float segundosParpadeo = 10f;

    // Cache del segundo pintado por chip: el string solo se regenera al cambiar.
    private int[] ultimoSegundo;

    private void Awake()
    {
        ultimoSegundo = new int[chips != null ? chips.Length : 0];
        for (int i = 0; i < ultimoSegundo.Length; i++) ultimoSegundo[i] = -1;
    }

    private void Update()
    {
        GestorBuffs g = GestorBuffs.Instance;

        for (int i = 0; i < chips.Length; i++)
        {
            Chip c = chips[i];
            if (c == null || c.raiz == null) continue;

            bool activo = g != null && g.Activo(c.tipo);
            if (c.raiz.activeSelf != activo) c.raiz.SetActive(activo);
            if (!activo) { ultimoSegundo[i] = -1; continue; }

            float restante = g.SegundosRestantes(c.tipo);

            // Aviso de caducidad: parpadeo del chip entero (esto va por frame,
            // fuera del cache por segundo del texto).
            if (segundosParpadeo > 0f)
            {
                if (c.grupo == null)
                {
                    c.grupo = c.raiz.GetComponent<CanvasGroup>();
                    if (c.grupo == null) c.grupo = c.raiz.AddComponent<CanvasGroup>();
                }
                c.grupo.alpha = restante <= segundosParpadeo
                    ? 0.35f + 0.65f * Mathf.PingPong(Time.time * 2.5f, 1f)
                    : 1f;
            }

            int seg = Mathf.CeilToInt(restante);
            if (seg == ultimoSegundo[i] || c.texto == null) continue;
            ultimoSegundo[i] = seg;

            double mult = g.ObtenerMultiplicador(c.tipo);
            // Menos de una hora: "m:ss". A partir de la hora (los buffs se acumulan
            // hasta 24 h): "1h 05m" — con horas, los segundos ya no aportan.
            string tiempo = seg < 3600
                ? $"{seg / 60}:{seg % 60:00}"
                : $"{seg / 3600}h {(seg % 3600) / 60:00}m";
            c.texto.text = $"×{mult:0.#} · {tiempo}";
        }
    }

#if UNITY_EDITOR
    // Construye los chips (uno por TipoBuff) como hijos reales y rellena 'chips'.
    // Lo llama la herramienta de editor; para regenerar, vuelve a ejecutar el menú.
    public void ConstruirUI()
    {
        chips = new Chip[]
        {
            CrearChip(TipoBuff.Oro,  "ChipOro",  new Color(1f, 0.85f, 0.3f)),
            CrearChip(TipoBuff.Dano, "ChipDano", new Color(1f, 0.4f, 0.25f))
        };

        // Arrancan ocultos; Update los enciende cuando haya buff.
        for (int i = 0; i < chips.Length; i++)
            if (chips[i].raiz != null) chips[i].raiz.SetActive(false);
    }

    private Chip CrearChip(TipoBuff tipo, string nombre, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);

        Image fondo = go.GetComponent<Image>();
        fondo.color = new Color(0f, 0f, 0f, 0.45f);
        fondo.raycastTarget = false;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(230f, 68f);

        GameObject icono = new GameObject("Icono", typeof(RectTransform), typeof(Image));
        icono.layer = go.layer;
        icono.transform.SetParent(go.transform, false);
        Image imgIcono = icono.GetComponent<Image>();
        imgIcono.color = color;
        imgIcono.raycastTarget = false;
        RectTransform rtIcono = icono.GetComponent<RectTransform>();
        rtIcono.anchorMin = rtIcono.anchorMax = new Vector2(0f, 0.5f);
        rtIcono.pivot = new Vector2(0f, 0.5f);
        rtIcono.anchoredPosition = new Vector2(8f, 0f);
        rtIcono.sizeDelta = new Vector2(50f, 50f);

        GameObject texto = new GameObject("Texto", typeof(RectTransform));
        texto.layer = go.layer;
        texto.transform.SetParent(go.transform, false);
        TextMeshProUGUI tmp = texto.AddComponent<TextMeshProUGUI>();
        tmp.text = "×2 · 0:00";
        tmp.fontSize = 36f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        RectTransform rtTexto = texto.GetComponent<RectTransform>();
        rtTexto.anchorMin = new Vector2(0f, 0f);
        rtTexto.anchorMax = new Vector2(1f, 1f);
        rtTexto.offsetMin = new Vector2(64f, 0f);
        rtTexto.offsetMax = new Vector2(-10f, 0f);

        return new Chip { tipo = tipo, raiz = go, icono = imgIcono, texto = tmp };
    }
#endif
}
