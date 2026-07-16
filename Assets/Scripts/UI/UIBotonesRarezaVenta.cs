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

    [Header("Arte (lo cablea Tools/Idle/Botones de rareza en venta)")]
    [Tooltip("Socket en escala de grises (SocketRareza.png): el código lo tinta con el color de cada tier. Sin sprite, cuadrados planos.")]
    [SerializeField] private Sprite spriteSocket;
    [Tooltip("Check de 'rareza marcada' (opcional). Sin sprite se usa un '✓' de texto.")]
    [SerializeField] private Sprite spriteCheck;
    [Tooltip("Con arte de socket: fracción del cuadrado que ocupa el relleno interior (deja ver el marco).")]
    [SerializeField, Range(0f, 0.4f)] private float insetRelleno = 0.12f;

    private static readonly Color FondoOscuro = new Color(0.08f, 0.08f, 0.11f, 0.95f);
    private static readonly Color MarcoApagado = new Color(0.20f, 0.20f, 0.24f, 0.5f);
    private static readonly Color FondoApagado = new Color(0.08f, 0.08f, 0.11f, 0.4f);
    private static readonly Color CheckOscuro = new Color(0.06f, 0.06f, 0.08f);

    private static readonly TierEquipo[] TODOS =
        (TierEquipo[])Enum.GetValues(typeof(TierEquipo));

    private readonly List<Button> botones = new List<Button>();
    private readonly List<Image> marcos = new List<Image>();   // raíz: borde (o socket tintado)
    private readonly List<Image> fondos = new List<Image>();   // interior, inset
    private readonly List<TextMeshProUGUI> checksTexto = new List<TextMeshProUGUI>();
    private readonly List<Image> checksSprite = new List<Image>();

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

        bool conArte = spriteSocket != null;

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

            // Con arte: el socket (gris) se tinta entero — el marco blanco coge el
            // color y el interior oscuro con circuitería se queda oscuro. El fondo
            // hijo solo pinta el RELLENO al marcar; el resto del tiempo es
            // transparente para dejar ver la circuitería del arte.
            marcos[i].sprite = spriteSocket;
            AjustarInsetFondo(fondos[i], conArte);

            if (!hayPiezas)
            {
                marcos[i].color = conArte ? new Color(0.45f, 0.45f, 0.5f, 0.35f) : MarcoApagado;
                fondos[i].color = conArte ? Color.clear : FondoApagado;
                MostrarCheck(i, false, colorTier);
            }
            else if (marcada)
            {
                marcos[i].color = colorTier;
                fondos[i].color = colorTier;
                MostrarCheck(i, true, colorTier);
            }
            else
            {
                marcos[i].color = colorTier;   // el marco hace de borde
                fondos[i].color = conArte ? Color.clear : FondoOscuro;
                MostrarCheck(i, false, colorTier);
            }
        }
    }

    // Check por sprite si hay arte cableado; si no, el "✓" de texto.
    private void MostrarCheck(int i, bool visible, Color colorTier)
    {
        bool porSprite = spriteCheck != null;
        checksSprite[i].sprite = spriteCheck;
        checksSprite[i].enabled = visible && porSprite;
        checksTexto[i].enabled = visible && !porSprite;
        if (!visible) return;
        if (porSprite) checksSprite[i].color = Color.white; // el arte trae su color
        else checksTexto[i].color = CheckOscuro;
    }

    // El relleno interior deja ver el marco: inset fraccional con arte (el marco
    // del socket es ancho), 3 px planos sin arte.
    private void AjustarInsetFondo(Image fondo, bool conArte)
    {
        RectTransform rt = fondo.rectTransform;
        if (conArte)
        {
            rt.anchorMin = new Vector2(insetRelleno, insetRelleno);
            rt.anchorMax = new Vector2(1f - insetRelleno, 1f - insetRelleno);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
        else
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(3f, 3f);
            rt.offsetMax = new Vector2(-3f, -3f);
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

        // Variante en sprite del check (se usa si hay arte cableado), con un
        // pequeño margen para que respire dentro del relleno.
        GameObject checkImgGo = new GameObject("CheckSprite", typeof(RectTransform), typeof(Image));
        checkImgGo.layer = go.layer;
        checkImgGo.transform.SetParent(fondoGo.transform, false);
        RectTransform rtCheckImg = checkImgGo.GetComponent<RectTransform>();
        rtCheckImg.anchorMin = new Vector2(0.15f, 0.15f);
        rtCheckImg.anchorMax = new Vector2(0.85f, 0.85f);
        rtCheckImg.offsetMin = Vector2.zero;
        rtCheckImg.offsetMax = Vector2.zero;
        Image checkImg = checkImgGo.GetComponent<Image>();
        checkImg.raycastTarget = false;
        checkImg.preserveAspect = true;
        checkImg.enabled = false;

        botones.Add(boton);
        marcos.Add(marco);
        fondos.Add(fondo);
        checksTexto.Add(check);
        checksSprite.Add(checkImg);
    }
}
