using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// CUADRÍCULA DE RAREZAS para la venta múltiple (#42). Sustituye al viejo
// desplegable "Marcar hasta rareza…" por una cuadrícula FIJA de 5×2 con las 10
// rarezas SIEMPRE visibles y en el mismo orden (mockup aprobado 2026-07-16):
// el jugador se acostumbra a un menú que no baila. Cada cuadrado es un toggle
// de TODA su rareza (aditivo entre rarezas). Tres estados, sin texto:
//   · MARCADA   → relleno del color del tier + check oscuro.
//   · CON PIEZAS → borde del color del tier, fondo oscuro.
//   · SIN PIEZAS → gris muy atenuado, no pulsable.
// La colocación es MANUAL (sin LayoutGroup): este objeto vive dentro de una
// banda que se activa/desactiva y los LayoutGroup añadidos en runtime se
// perdían pasadas de layout según el orden de activación (los cuadrados se
// apilaban en el centro). Posicionar por código en cada repintado es
// determinista siempre. Los cuadrados los construye este código en runtime; el
// contenedor lo crea "Tools/Idle/Botones de rareza en venta".
// ─────────────────────────────────────────────────────────────────────────────
public class UIBotonesRarezaVenta : MonoBehaviour
{
    private const int COLUMNAS = 5;

    [Tooltip("Hueco entre cuadrados, en píxeles.")]
    [SerializeField] private float espaciado = 8f;

    private static readonly Color FondoOscuro = new Color(0.08f, 0.08f, 0.11f, 0.95f);
    private static readonly Color MarcoApagado = new Color(0.20f, 0.20f, 0.24f, 0.5f);
    private static readonly Color FondoApagado = new Color(0.08f, 0.08f, 0.11f, 0.4f);
    private static readonly Color CheckOscuro = new Color(0.06f, 0.06f, 0.08f);

    private static readonly TierEquipo[] TODOS =
        (TierEquipo[])Enum.GetValues(typeof(TierEquipo));

    private readonly List<Button> botones = new List<Button>();
    private readonly List<Image> marcos = new List<Image>();   // raíz: hace de borde
    private readonly List<Image> fondos = new List<Image>();   // interior, inset
    private readonly List<TextMeshProUGUI> checks = new List<TextMeshProUGUI>();

    private bool layoutsLimpiados;

    private void OnRectTransformDimensionsChange()
    {
        if (botones.Count > 0) Recolocar();
    }

    // Repinta la cuadrícula completa: 'presentes' son las rarezas con piezas
    // vendibles ahora mismo; 'rarezaMarcada' dice si TODA una rareza está
    // marcada; 'alPulsar' recibe el tier del cuadrado tocado.
    public void Refrescar(List<TierEquipo> presentes,
                          Func<TierEquipo, bool> rarezaMarcada,
                          Action<TierEquipo> alPulsar)
    {
        // Pasadas antiguas del menú de editor dejaban un LayoutGroup en el
        // contenedor: fuera, que pisaría la colocación manual.
        if (!layoutsLimpiados)
        {
            layoutsLimpiados = true;
            foreach (LayoutGroup lg in GetComponents<LayoutGroup>())
                Destroy(lg);
        }

        while (botones.Count < TODOS.Length) CrearChip();
        Recolocar();

        for (int i = 0; i < TODOS.Length; i++)
        {
            TierEquipo tier = TODOS[i]; // captura por valor para el listener
            bool hayPiezas = presentes != null && presentes.Contains(tier);
            bool marcada = hayPiezas && rarezaMarcada != null && rarezaMarcada(tier);
            Color colorTier = EquipoTextos.ColorDeTier(tier);

            botones[i].onClick.RemoveAllListeners();
            botones[i].interactable = hayPiezas;
            if (hayPiezas && alPulsar != null)
                botones[i].onClick.AddListener(() => alPulsar(tier));

            if (!hayPiezas)
            {
                marcos[i].color = MarcoApagado;
                fondos[i].color = FondoApagado;
                checks[i].enabled = false;
            }
            else if (marcada)
            {
                marcos[i].color = colorTier;
                fondos[i].color = colorTier;
                checks[i].enabled = true;
                checks[i].color = CheckOscuro;
            }
            else
            {
                marcos[i].color = colorTier;   // el marco hace de borde
                fondos[i].color = FondoOscuro;
                checks[i].enabled = false;
            }
        }
    }

    // Coloca los cuadrados a mano en 5 columnas × 2 filas llenando el rect del
    // contenedor (anclados arriba-izquierda; se recalcula si el rect cambia).
    private void Recolocar()
    {
        Rect r = ((RectTransform)transform).rect;
        if (r.width <= 0f || r.height <= 0f) return;

        int filas = Mathf.CeilToInt(TODOS.Length / (float)COLUMNAS);
        float ancho = Mathf.Max(8f, (r.width - espaciado * (COLUMNAS - 1)) / COLUMNAS);
        float alto = Mathf.Max(8f, (r.height - espaciado * (filas - 1)) / filas);

        for (int i = 0; i < botones.Count; i++)
        {
            RectTransform rt = (RectTransform)botones[i].transform;
            int col = i % COLUMNAS;
            int fila = i / COLUMNAS;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(ancho, alto);
            rt.anchoredPosition = new Vector2(col * (ancho + espaciado), -fila * (alto + espaciado));
        }
    }

    private void CrearChip()
    {
        GameObject go = new GameObject("ChipRareza", typeof(RectTransform), typeof(Image), typeof(Button));
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);

        Image marco = go.GetComponent<Image>();
        marco.raycastTarget = true;

        Button boton = go.GetComponent<Button>();
        boton.targetGraphic = marco;
        // Sin ColorTint: el color del cuadrado ES el estado; no queremos que Unity lo pise.
        boton.transition = Selectable.Transition.None;

        // Interior con inset: deja ver el marco (raíz) como borde de 3 px.
        GameObject fondoGo = new GameObject("Fondo", typeof(RectTransform), typeof(Image));
        fondoGo.layer = go.layer;
        fondoGo.transform.SetParent(go.transform, false);
        RectTransform rtFondo = fondoGo.GetComponent<RectTransform>();
        rtFondo.anchorMin = Vector2.zero;
        rtFondo.anchorMax = Vector2.one;
        rtFondo.offsetMin = new Vector2(3f, 3f);
        rtFondo.offsetMax = new Vector2(-3f, -3f);
        Image fondo = fondoGo.GetComponent<Image>();
        fondo.raycastTarget = false;

        GameObject checkGo = new GameObject("Check", typeof(RectTransform));
        checkGo.layer = go.layer;
        checkGo.transform.SetParent(fondoGo.transform, false);
        RectTransform rtCheck = checkGo.GetComponent<RectTransform>();
        rtCheck.anchorMin = Vector2.zero;
        rtCheck.anchorMax = Vector2.one;
        rtCheck.offsetMin = Vector2.zero;
        rtCheck.offsetMax = Vector2.zero;
        TextMeshProUGUI check = checkGo.AddComponent<TextMeshProUGUI>();
        check.text = "✓";
        check.alignment = TextAlignmentOptions.Center;
        check.enableAutoSizing = true;
        check.fontSizeMin = 10f;
        check.fontSizeMax = 60f;
        check.fontStyle = FontStyles.Bold;
        check.raycastTarget = false;
        check.enabled = false;

        botones.Add(boton);
        marcos.Add(marco);
        fondos.Add(fondo);
        checks.Add(check);
    }
}
