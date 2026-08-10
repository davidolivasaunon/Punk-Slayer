#if UNITY_EDITOR
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// REDISEÑO DEL POPUP DE MEJORAS DEL HÉROE (#62, utilidad de EDITOR)
//
// Deja el popup con la composición acordada: "ficha compacta". El retrato deja
// de ser un cuadro gigante centrado con el héroe flotando en el vacío y pasa a
// una miniatura a la izquierda; el hueco que sobraba se rellena con los datos
// que hacían falta para decidir una compra (nombre, epíteto, nivel y DPS).
//
//   PanelCompleto
//   ├── CabeceraHeroe          ← creada aquí
//   │   ├── (marco + retrato)  ← el que ya existía, recolocado y encogido
//   │   └── DatosHeroe
//   │       ├── TextoNombre    ← el que ya existía, sin el "Mejoras de"
//   │       ├── TextoEpiteto   ← clonado del nombre (hereda fuente y estilo)
//   │       ├── TextoNivel     ← clonado
//   │       └── TextoDps       ← clonado
//   ├── (línea de escalado #56)
//   ├── (lista de tarjetas)    ← se estira hacia arriba al espacio liberado
//   └── (botón cerrar)
//
// Y de paso reordena el prefab TarjetaMejora: efecto destacado encima de la
// descripción, y fuera la línea "Requiere Nivel: X" (redundante con el botón).
//
// Es IDEMPOTENTE: se puede ejecutar tantas veces como haga falta. Reaprovecha
// todo lo que ya exista y solo lo recoloca y recablea.
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorPopupMejoras
{
    private const string RUTA_PREFAB_TARJETA = "Assets/Prefabs/UI/TarjetaMejora.prefab";

    // #58: mismo marco que el inventario, pero desaturado, para poder teñirlo por
    // estado. El morado original no sirve: el tinte multiplica, y morado x verde
    // da azul. Ver MarcoDoble_Blanco.png al lado del original.
    private const string RUTA_MARCO_TARJETA = "Assets/UI/Frames/Inventario/MarcoDoble_Blanco.png";

    // El sprite trae bordes de 9-slice de 310/252/308/256, o sea 508 px solo entre
    // el borde de arriba y el de abajo. La tarjeta mide 320 de alto: sin dividir,
    // Unity aplasta el marco. Con 3 las esquinas quedan pequeñas y el aspecto
    // rectangular, que es justo lo que se buscaba.
    private const float MARCO_DIVISOR_BORDES = 3f;

    // #58: el botón, mismo tratamiento. El original es rosa fosforito y el tinte
    // multiplica, así que rosa x verde da un morado sucio. La versión desaturada
    // acepta cualquier color.
    private const string RUTA_MARCO_BOTON = "Assets/UI/Frames/Inventario/BotonVender(Activado)_Blanco.png";

    // Bordes de 9-slice del botón: 413 horizontal y 336 vertical, sobre un botón
    // de 96 de alto. Sin dividir no cabrían ni los bordes. Con 8 el bisel del
    // octógono queda a escala y solo se estiran los tramos rectos.
    private const float BOTON_DIVISOR_BORDES = 8f;

    // ── Cabecera (unidades del canvas de 1440 de ancho) ──────────────────────
    private const float CABECERA_ALTO = 300f;
    private const float CABECERA_MARGEN_X = 40f;
    private const float CABECERA_MARGEN_ARRIBA = 40f;
    private const float RETRATO_LADO = 260f;
    private const float SEPARACION_ESCALADO = 16f;
    private const float ESCALADO_ALTO = 44f;

    private const float NOMBRE_TAM = 54f;
    private const float EPITETO_TAM = 30f;
    private const float DATO_TAM = 34f;

    // ── Tarjeta de mejora ────────────────────────────────────────────────────
    // Antes medía 400 de alto con una línea de más. Al quitar "Requiere Nivel"
    // caben 4 tarjetas en pantalla en vez de 3.
    private const float TARJETA_ALTO = 320f;
    private const float TARJETA_MARGEN = 20f;
    private const float ICONO_LADO = 200f;
    private const float BOTON_ANCHO = 230f;
    private const float BOTON_ALTO = 96f;

    private const float TXT_NOMBRE_ALTO = 52f;
    private const float TXT_EFECTO_ALTO = 46f;
    private const float TXT_DESC_ALTO = 88f;
    private const float TXT_HUECO = 6f;

    private const float TARJETA_NOMBRE_TAM = 40f;
    private const float TARJETA_EFECTO_TAM = 34f;
    private const float TARJETA_DESC_TAM = 27f;

    // Entrada normal: monta lo que falte y NO recoloca lo que ya esté puesto.
    // Si has retocado la cabecera a mano (anclas, tamaños, fuentes), esto la
    // respeta y solo actualiza la tarjeta.
    [MenuItem("Tools/Idle/Rediseñar Popup Mejoras (#62)")]
    public static void Rediseñar()
    {
        Ejecutar(forzarLayout: false);
    }

    // Entrada destructiva: vuelve a colocar la cabecera con las medidas de este
    // script, tirando cualquier ajuste manual. Solo para empezar de cero.
    [MenuItem("Tools/Idle/Rediseñar Popup Mejoras — recolocar cabecera desde cero (#62)")]
    public static void RediseñarForzando()
    {
        bool seguir = EditorUtility.DisplayDialog("Recolocar cabecera desde cero (#62)",
            "Esto DESCARTA cualquier ajuste manual de la cabecera (anclas, tamaños, " +
            "fuentes, posición del retrato) y la deja con las medidas del script.\n\n" +
            "La entrada normal del menú respeta lo que ya tengas montado.",
            "Recolocar", "Cancelar");

        if (seguir)
            Ejecutar(forzarLayout: true);
    }

    private static void Ejecutar(bool forzarLayout)
    {
        StringBuilder informe = new StringBuilder();

        PopupMejorasHeroe popup = Object.FindFirstObjectByType<PopupMejorasHeroe>(FindObjectsInactive.Include);
        if (popup == null)
        {
            EditorUtility.DisplayDialog("Popup de mejoras (#62)",
                "No encontré ningún PopupMejorasHeroe en la escena.\n" +
                "¿Está abierta SampleScene?", "Ok");
            return;
        }

        // El panel puede colgar de otro sitio distinto del propio popup, así que
        // se registra también para que un Ctrl+Z deshaga el rediseño entero.
        Undo.RegisterFullObjectHierarchyUndo(popup.gameObject, "Rediseñar popup mejoras (#62)");
        if (popup.panelCompleto != null && popup.panelCompleto != popup.gameObject)
            Undo.RegisterFullObjectHierarchyUndo(popup.panelCompleto, "Rediseñar popup mejoras (#62)");

        if (MontarCabecera(popup, informe, forzarLayout))
        {
            EditorUtility.SetDirty(popup);
            EditorSceneManager.MarkSceneDirty(popup.gameObject.scene);
        }

        ReordenarPrefabTarjeta(informe);

        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog("Popup de mejoras (#62)", informe.ToString(), "Ok");
        Debug.Log($"[#62] Rediseño del popup de mejoras:\n{informe}");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // CABECERA
    // ─────────────────────────────────────────────────────────────────────────
    // 'forzarLayout' a false = respeta la cabecera que ya exista. Solo se coloca
    // lo que se crea de cero. Es lo que permite retocar anclas y tamaños a mano
    // en el editor sin que la siguiente pasada del cableador te lo tire.
    private static bool MontarCabecera(PopupMejorasHeroe popup, StringBuilder informe, bool forzarLayout)
    {
        RectTransform panel = popup.panelCompleto != null
            ? popup.panelCompleto.transform as RectTransform
            : popup.transform as RectTransform;

        if (panel == null)
        {
            informe.AppendLine("✗ El popup no tiene PanelCompleto asignado: no toco la cabecera.");
            return false;
        }

        // Antes aquí se abandonaba si faltaban ImagenHeroe o TextoNombreHeroe.
        // Mal sitio para rendirse: son justo las referencias que se pierden al
        // borrar un objeto en el editor, y es cuando más falta hace reconstruir.
        // Ahora se crean más abajo si no están.

        RectTransform cabecera = BuscarOCrear(panel, "CabeceraHeroe", out bool cabeceraNueva);
        bool colocar = cabeceraNueva || forzarLayout;

        if (colocar)
        {
            Anclar(cabecera, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
            cabecera.offsetMin = new Vector2(CABECERA_MARGEN_X, cabecera.offsetMin.y);
            cabecera.offsetMax = new Vector2(-CABECERA_MARGEN_X, cabecera.offsetMax.y);
            cabecera.anchoredPosition = new Vector2(0f, -CABECERA_MARGEN_ARRIBA);
            cabecera.sizeDelta = new Vector2(cabecera.sizeDelta.x, CABECERA_ALTO);
            cabecera.SetSiblingIndex(0);
        }

        RectTransform datos = BuscarOCrear(cabecera, "DatosHeroe", out bool datosNuevos);
        if (datosNuevos || forzarLayout)
        {
            Anclar(datos, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f));
            datos.offsetMin = new Vector2(RETRATO_LADO + 28f, 0f);
            datos.offsetMax = Vector2.zero;
        }

        // ── RETRATO ──────────────────────────────────────────────────────────
        // Si la referencia se ha perdido (por ejemplo borrando el objeto en el
        // editor), se reconstruye en vez de abandonar: la foto la pone el popup
        // en runtime desde heroe.fotoDelHeroe, así que un Image vacío basta.
        bool retratoNuevo = false;
        RectTransform retrato;

        if (popup.imagenHeroe == null)
        {
            RectTransform nuevoRetrato = BuscarOCrear(cabecera, "RetratoHeroe", out retratoNuevo);
            Image img = nuevoRetrato.GetComponent<Image>();
            if (img == null) img = Undo.AddComponent<Image>(nuevoRetrato.gameObject);
            img.preserveAspect = true;

            popup.imagenHeroe = img;
            retrato = nuevoRetrato;
            informe.AppendLine("✓ RECONSTRUIDO: faltaba el retrato del héroe, lo he vuelto a crear.");
        }
        else
        {
            // El retrato puede venir envuelto en un marco (un objeto padre con
            // su propia Image). Si es así movemos el marco entero, no la foto
            // suelta, para no dejar el marco huérfano donde estaba.
            retrato = popup.imagenHeroe.rectTransform;
            RectTransform padreRetrato = retrato.parent as RectTransform;
            if (padreRetrato != null && padreRetrato != panel && padreRetrato != cabecera
                && padreRetrato.GetComponent<Image>() != null)
            {
                retrato = padreRetrato;
                informe.AppendLine("· El retrato venía con marco propio: muevo el marco entero.");
            }
        }

        if (colocar || retratoNuevo)
        {
            retrato.SetParent(cabecera, false);
            Anclar(retrato, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            retrato.anchoredPosition = new Vector2(0f, 0f);
            retrato.sizeDelta = new Vector2(RETRATO_LADO, RETRATO_LADO);
            retrato.localScale = Vector3.one;
        }

        // ── NOMBRE ───────────────────────────────────────────────────────────
        // Mismo criterio: si falta, se clona de cualquier TMP del popup para
        // heredar fuente y material, en vez de rendirse.
        bool nombreNuevo = false;

        if (popup.textoNombreHeroe == null)
        {
            TextMeshProUGUI modelo = popup.textoEscalado != null
                ? popup.textoEscalado
                : panel.GetComponentInChildren<TextMeshProUGUI>(true);

            if (modelo == null)
            {
                informe.AppendLine("✗ No hay ningún texto en el popup del que copiar la fuente: no puedo reconstruir el nombre.");
                return false;
            }

            popup.textoNombreHeroe = ClonarTexto(null, modelo, datos, "TextoNombreHeroe", out nombreNuevo);
            informe.AppendLine("✓ RECONSTRUIDO: faltaba el nombre del héroe, lo he vuelto a crear.");
        }

        RectTransform nombre = popup.textoNombreHeroe.rectTransform;
        if (nombre.parent != datos)
            nombre.SetParent(datos, false);

        TextMeshProUGUI epiteto = ClonarTexto(popup.textoEpitetoHeroe, popup.textoNombreHeroe, datos, "TextoEpiteto", out bool epitetoNuevo);
        TextMeshProUGUI nivel = ClonarTexto(popup.textoNivelHeroe, popup.textoNombreHeroe, datos, "TextoNivel", out bool nivelNuevo);
        TextMeshProUGUI dps = ClonarTexto(popup.textoDpsHeroe, popup.textoNombreHeroe, datos, "TextoDps", out bool dpsNuevo);

        // Cada línea se estiliza solo si la acabamos de crear (o si se fuerza),
        // para no tirar tamaños de fuente ajustados a mano.
        if (colocar || nombreNuevo)
        {
            popup.textoNombreHeroe.fontSize = NOMBRE_TAM;
            popup.textoNombreHeroe.color = Color.white;
            popup.textoNombreHeroe.alignment = TextAlignmentOptions.BottomLeft;
            popup.textoNombreHeroe.enableAutoSizing = false;
            ApilarEnColumna(nombre, 0f, 78f);
        }

        EstilarLinea(epiteto, epitetoNuevo || forzarLayout, EPITETO_TAM, new Color(0.60f, 0.57f, 0.69f), 78f, 46f);
        EstilarLinea(nivel, nivelNuevo || forzarLayout, DATO_TAM, Color.white, 136f, 52f);
        EstilarLinea(dps, dpsNuevo || forzarLayout, DATO_TAM, Color.white, 188f, 52f);

        popup.textoEpitetoHeroe = epiteto;
        popup.textoNivelHeroe = nivel;
        popup.textoDpsHeroe = dps;

        if (!colocar)
        {
            informe.AppendLine("· Cabecera ya montada: respeto tus ajustes y no la recoloco.");
            informe.AppendLine("  (para rehacerla desde cero, usa la entrada \"recolocar cabecera desde cero\")");
            return true;
        }

        float cursor = CABECERA_MARGEN_ARRIBA + CABECERA_ALTO + SEPARACION_ESCALADO;

        // La línea de escalado (#56) va justo bajo la cabecera.
        if (popup.textoEscalado != null)
        {
            RectTransform esc = popup.textoEscalado.rectTransform;
            if (esc.parent == panel)
            {
                Anclar(esc, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
                esc.offsetMin = new Vector2(CABECERA_MARGEN_X, esc.offsetMin.y);
                esc.offsetMax = new Vector2(-CABECERA_MARGEN_X, esc.offsetMax.y);
                esc.anchoredPosition = new Vector2(0f, -cursor);
                esc.sizeDelta = new Vector2(esc.sizeDelta.x, ESCALADO_ALTO);
                cursor += ESCALADO_ALTO + SEPARACION_ESCALADO;
                informe.AppendLine("✓ Línea de escalado (#56) recolocada bajo la cabecera.");
            }
            else
            {
                informe.AppendLine("· La línea de escalado no cuelga del panel: la dejo donde está.");
            }
        }

        // La lista sube a ocupar el espacio liberado. Si va dentro de un
        // ScrollRect, lo que hay que estirar es el viewport, no el Content.
        RectTransform aEstirar = ResolverAreaDeLista(popup, panel);
        if (aEstirar != null)
        {
            float margenAbajo = AlturaReservadaAbajo(popup, panel);

            Anclar(aEstirar, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
            aEstirar.offsetMin = new Vector2(CABECERA_MARGEN_X, margenAbajo);
            aEstirar.offsetMax = new Vector2(-CABECERA_MARGEN_X, -cursor);
            informe.AppendLine($"✓ Lista de mejoras estirada (arriba {cursor:0}, abajo {margenAbajo:0}).");
        }
        else
        {
            informe.AppendLine("· No pude resolver el área de la lista: repásala a mano.");
        }

        informe.AppendLine("✓ Cabecera de ficha montada (retrato + nombre, epíteto, nivel y DPS).");
        return true;
    }

    // El contenedor de tarjetas suele ser el Content de un ScrollRect: estirar
    // el Content directamente no sirve de nada (lo recalcula el layout), hay que
    // estirar el viewport, o el propio ScrollRect si no tiene viewport aparte.
    private static RectTransform ResolverAreaDeLista(PopupMejorasHeroe popup, RectTransform panel)
    {
        if (popup.contenedorTarjetas == null) return null;

        ScrollRect scroll = popup.contenedorTarjetas.GetComponentInParent<ScrollRect>();
        if (scroll != null)
            return scroll.transform as RectTransform;

        RectTransform lista = popup.contenedorTarjetas as RectTransform;
        return lista != null && lista != panel ? lista : null;
    }

    // Deja libre la franja de abajo donde vive el botón CERRAR.
    private static float AlturaReservadaAbajo(PopupMejorasHeroe popup, RectTransform panel)
    {
        if (popup.botonCerrar == null) return 200f;

        RectTransform boton = popup.botonCerrar.transform as RectTransform;
        if (boton == null) return 200f;

        // Distancia entre el borde inferior del panel y el borde superior del botón.
        Vector3[] esquinasBoton = new Vector3[4];
        Vector3[] esquinasPanel = new Vector3[4];
        boton.GetWorldCorners(esquinasBoton);
        panel.GetWorldCorners(esquinasPanel);

        float alto = esquinasBoton[1].y - esquinasPanel[0].y;
        float escala = panel.lossyScale.y != 0f ? panel.lossyScale.y : 1f;

        float enUnidades = alto / escala;
        return Mathf.Clamp(enUnidades + 24f, 120f, 600f);
    }

    private static void ApilarEnColumna(RectTransform rt, float desdeArriba, float alto)
    {
        Anclar(rt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
        rt.offsetMin = new Vector2(0f, rt.offsetMin.y);
        rt.offsetMax = new Vector2(0f, rt.offsetMax.y);
        rt.anchoredPosition = new Vector2(0f, -desdeArriba);
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, alto);
        rt.localScale = Vector3.one;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // PREFAB DE LA TARJETA
    // ─────────────────────────────────────────────────────────────────────────
    private static void ReordenarPrefabTarjeta(StringBuilder informe)
    {
        GameObject raiz = PrefabUtility.LoadPrefabContents(RUTA_PREFAB_TARJETA);
        if (raiz == null)
        {
            informe.AppendLine($"✗ No encuentro {RUTA_PREFAB_TARJETA}.");
            return;
        }

        UITarjetaMejora tarjeta = raiz.GetComponent<UITarjetaMejora>();
        if (tarjeta == null)
        {
            informe.AppendLine("✗ El prefab TarjetaMejora no tiene el componente UITarjetaMejora.");
            PrefabUtility.UnloadPrefabContents(raiz);
            return;
        }

        RectTransform rt = raiz.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, TARJETA_ALTO);

        LayoutElement le = raiz.GetComponent<LayoutElement>();
        if (le != null)
            le.preferredHeight = TARJETA_ALTO;

        AplicarMarcoDeFondo(tarjeta, informe);
        AplicarMarcoDeBoton(tarjeta, informe);
        AplicarColoresDeEstado(tarjeta);

        // Icono: cuadrado a la izquierda. Si cuelga de un panel contenedor, se
        // mueve el panel (que es quien lleva el marco), no la Image suelta.
        if (tarjeta.imagenIcono != null)
        {
            RectTransform icono = tarjeta.imagenIcono.rectTransform;
            RectTransform padre = icono.parent as RectTransform;
            RectTransform aColocar = icono;

            if (padre != null && padre != rt)
            {
                aColocar = padre;

                // #58: fuera el recuadro del icono, igual que se le quitó al
                // retrato del héroe. Con el marco de la tarjeta ya alrededor,
                // tanto recuadro anidado ensuciaba. El objeto se conserva (es
                // quien posiciona el icono), solo se apaga su Image.
                Image marcoIcono = padre.GetComponent<Image>();
                if (marcoIcono != null && marcoIcono.enabled)
                {
                    marcoIcono.enabled = false;
                    informe.AppendLine("✓ Marco del icono de la mejora apagado.");
                }

                // El icono pasa a ocupar todo el hueco que dejaba el marco.
                Anclar(icono, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
                icono.offsetMin = Vector2.zero;
                icono.offsetMax = Vector2.zero;
            }

            Anclar(aColocar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            aColocar.anchoredPosition = new Vector2(TARJETA_MARGEN, 0f);
            aColocar.sizeDelta = new Vector2(ICONO_LADO, ICONO_LADO);
        }

        if (tarjeta.botonComprar != null)
        {
            RectTransform boton = tarjeta.botonComprar.transform as RectTransform;
            Anclar(boton, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            boton.anchoredPosition = new Vector2(-TARJETA_MARGEN, 0f);
            boton.sizeDelta = new Vector2(BOTON_ANCHO, BOTON_ALTO);
        }

        float izquierda = TARJETA_MARGEN + ICONO_LADO + TARJETA_MARGEN;
        float derecha = TARJETA_MARGEN + BOTON_ANCHO + TARJETA_MARGEN;

        float bloque = TXT_NOMBRE_ALTO + TXT_EFECTO_ALTO + TXT_DESC_ALTO + TXT_HUECO * 2f;
        float arriba = (TARJETA_ALTO - bloque) * 0.5f;

        // Orden acordado en #62: nombre → EFECTO (destacado) → descripción en
        // letra pequeña. Antes la descripción de sabor pesaba más que el efecto,
        // que es lo único que se usa para decidir.
        ColocarTexto(tarjeta.textoNombre, izquierda, derecha, arriba, TXT_NOMBRE_ALTO,
                     TARJETA_NOMBRE_TAM, TextAlignmentOptions.BottomLeft);

        ColocarTexto(tarjeta.textoRequisitos, izquierda, derecha,
                     arriba + TXT_NOMBRE_ALTO + TXT_HUECO, TXT_EFECTO_ALTO,
                     TARJETA_EFECTO_TAM, TextAlignmentOptions.MidlineLeft);

        ColocarTexto(tarjeta.textoDescripcion, izquierda, derecha,
                     arriba + TXT_NOMBRE_ALTO + TXT_EFECTO_ALTO + TXT_HUECO * 2f, TXT_DESC_ALTO,
                     TARJETA_DESC_TAM, TextAlignmentOptions.TopLeft);

        if (tarjeta.textoDescripcion != null)
        {
            // PROVISIONAL: hasta que se acorten las 128 descripciones (issue
            // aparte), las actuales no caben en dos líneas. Elipsis para que
            // desborden con dignidad en vez de reventar la caja.
            tarjeta.textoDescripcion.overflowMode = TextOverflowModes.Ellipsis;
            tarjeta.textoDescripcion.color = new Color(0.62f, 0.60f, 0.69f);
        }

        // La línea "Requiere Nivel: X" se apaga en el propio prefab, para que no
        // parpadee en el primer frame antes de que el script la esconda.
        if (tarjeta.textoEstado != null)
            tarjeta.textoEstado.gameObject.SetActive(false);

        PrefabUtility.SaveAsPrefabAsset(raiz, RUTA_PREFAB_TARJETA);
        PrefabUtility.UnloadPrefabContents(raiz);

        informe.AppendLine("✓ Prefab TarjetaMejora reordenado (efecto sobre descripción, sin \"Requiere Nivel\").");
        informe.AppendLine($"✓ Alto de tarjeta {TARJETA_ALTO:0} (antes 400): entra una tarjeta más en pantalla.");
    }

    // #58: el fondo de la tarjeta pasa a ser el mismo marco del inventario (en su
    // versión desaturada), en 9-slice, para que todo el juego hable el mismo idioma.
    private static void AplicarMarcoDeFondo(UITarjetaMejora tarjeta, StringBuilder informe)
    {
        Image fondo = tarjeta.imagenFondo != null
            ? tarjeta.imagenFondo
            : tarjeta.GetComponent<Image>();

        if (fondo == null)
        {
            informe.AppendLine("· La tarjeta no tiene Image de fondo: no le pongo marco.");
            return;
        }

        Sprite marco = AssetDatabase.LoadAssetAtPath<Sprite>(RUTA_MARCO_TARJETA);
        if (marco == null)
        {
            informe.AppendLine($"✗ No encuentro {RUTA_MARCO_TARJETA} (¿importado como Sprite 2D and UI?).");
            return;
        }

        fondo.sprite = marco;
        fondo.type = Image.Type.Sliced;
        fondo.fillCenter = true;
        fondo.pixelsPerUnitMultiplier = MARCO_DIVISOR_BORDES;

        tarjeta.imagenFondo = fondo;
        informe.AppendLine($"✓ Fondo de tarjeta = MarcoDoble_Blanco en 9-slice (bordes ÷{MARCO_DIVISOR_BORDES:0}).");
    }

    // #58: el botón de comprar, mismo tratamiento que el fondo de la tarjeta.
    private static void AplicarMarcoDeBoton(UITarjetaMejora tarjeta, StringBuilder informe)
    {
        if (tarjeta.botonComprar == null)
        {
            informe.AppendLine("· La tarjeta no tiene botón de comprar: no le pongo marco.");
            return;
        }

        Image img = tarjeta.botonComprar.image != null
            ? tarjeta.botonComprar.image
            : tarjeta.botonComprar.GetComponent<Image>();

        if (img == null)
        {
            informe.AppendLine("· El botón de comprar no tiene Image: no le pongo marco.");
            return;
        }

        Sprite marco = AssetDatabase.LoadAssetAtPath<Sprite>(RUTA_MARCO_BOTON);
        if (marco == null)
        {
            informe.AppendLine($"✗ No encuentro {RUTA_MARCO_BOTON}.");
            return;
        }

        img.sprite = marco;
        img.type = Image.Type.Sliced;
        img.fillCenter = true;
        img.pixelsPerUnitMultiplier = BOTON_DIVISOR_BORDES;

        // Los sprites por estado se vacían a propósito: si hay uno puesto, manda
        // el sprite y el tinte se ignora, que es justo lo contrario de lo que
        // queremos ahora (un único sprite blanco teñido de cuatro colores).
        tarjeta.spriteBotonComprada = null;
        tarjeta.spriteBotonDisponible = null;
        tarjeta.spriteBotonSinOro = null;
        tarjeta.spriteBotonBloqueada = null;

        informe.AppendLine($"✓ Botón = BotonVender(Activado)_Blanco en 9-slice (bordes ÷{BOTON_DIVISOR_BORDES:0}).");
    }

    // Los colores viven en el prefab, no en los valores por defecto del script:
    // el prefab ya tiene estos campos serializados, así que cambiar el default en
    // C# no habría servido de nada.
    private static void AplicarColoresDeEstado(UITarjetaMejora tarjeta)
    {
        // Volumen decreciente: disponible > sin oro > bloqueada > comprada.
        tarjeta.colorTarjetaComprada = new Color(0.176f, 0.588f, 0.451f);  // #2D9673
        tarjeta.colorTarjetaDisponible = new Color(1.00f, 0.843f, 0.00f);  // #FFD700
        tarjeta.colorTarjetaSinOro = new Color(1.00f, 0.420f, 0.420f);     // #FF6B6B
        tarjeta.colorTarjetaBloqueada = new Color(0.290f, 0.275f, 0.345f); // #4A4658

        // El botón repite los mismos cuatro colores que el marco.
        tarjeta.colorBotonComprada = tarjeta.colorTarjetaComprada;
        tarjeta.colorBotonDisponible = tarjeta.colorTarjetaDisponible;
        tarjeta.colorBotonSinOro = tarjeta.colorTarjetaSinOro;
        tarjeta.colorBotonBloqueada = tarjeta.colorTarjetaBloqueada;

        // El texto del efecto va a juego, pero sin apagarse tanto: tiene que
        // seguir leyéndose.
        tarjeta.colorEfectoDisponible = new Color(1.00f, 0.843f, 0.00f);
        tarjeta.colorEfectoComprada = new Color(0.310f, 0.647f, 0.533f);

        // El nombre baja a gris claro: con el efecto ya coloreado, dos textos
        // fuertes competían. Así manda el color del efecto.
        if (tarjeta.textoNombre != null)
            tarjeta.textoNombre.color = new Color(0.85f, 0.84f, 0.90f);
    }

    private static void ColocarTexto(TextMeshProUGUI texto, float izquierda, float derecha,
                                     float desdeArriba, float alto, float tam,
                                     TextAlignmentOptions alineacion)
    {
        if (texto == null) return;

        RectTransform rt = texto.rectTransform;
        Anclar(rt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
        rt.offsetMin = new Vector2(izquierda, rt.offsetMin.y);
        rt.offsetMax = new Vector2(-derecha, rt.offsetMax.y);
        rt.anchoredPosition = new Vector2((izquierda - derecha) * 0.5f, -desdeArriba);
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, alto);
        rt.localScale = Vector3.one;

        texto.enableAutoSizing = false;
        texto.fontSize = tam;
        texto.alignment = alineacion;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // PREVISUALIZACIÓN DE ESTADOS (#58)
    //
    // Problema práctico: para calibrar los cuatro colores hay que VER los cuatro,
    // y un héroe con todo comprado solo enseña el verde. Esto pinta las primeras
    // cuatro tarjetas de la lista una de cada estado.
    //
    // Solo tiene sentido en Play Mode (las tarjetas se instancian en runtime), y
    // apaga el refresco automático del popup mientras dura — si no, el propio
    // popup repintaría los estados de verdad 6 veces por segundo.
    // ─────────────────────────────────────────────────────────────────────────
    [MenuItem("Tools/Idle/Previsualizar estados de tarjeta (#58)")]
    public static void PrevisualizarEstados()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Previsualizar estados (#58)",
                "Esto solo funciona en Play Mode: las tarjetas se crean en runtime.\n\n" +
                "Dale al Play, abre el popup de mejoras de un héroe, y vuelve a lanzarlo.", "Ok");
            return;
        }

        PopupMejorasHeroe popup = Object.FindFirstObjectByType<PopupMejorasHeroe>(FindObjectsInactive.Include);
        if (popup == null) return;

        CambiarRefrescoAutomatico(popup, false);

        UITarjetaMejora[] tarjetas = popup.GetComponentsInChildren<UITarjetaMejora>(true);
        if (tarjetas.Length == 0)
        {
            EditorUtility.DisplayDialog("Previsualizar estados (#58)",
                "No hay tarjetas en pantalla. Abre el popup de mejoras de un héroe primero.", "Ok");
            return;
        }

        string[] etiquetas =
        {
            "Comprada",
            "1,2 K " + IconosMoneda.Oro,
            "1,2 K " + IconosMoneda.Oro,
            "Nivel 50"
        };

        for (int i = 0; i < tarjetas.Length; i++)
        {
            UITarjetaMejora t = tarjetas[i];
            int estado = i % 4;

            Color fondo;
            Color boton;
            switch (estado)
            {
                case 0: fondo = t.colorTarjetaComprada;   boton = t.colorBotonComprada;   break;
                case 1: fondo = t.colorTarjetaDisponible; boton = t.colorBotonDisponible; break;
                case 2: fondo = t.colorTarjetaSinOro;     boton = t.colorBotonSinOro;     break;
                default: fondo = t.colorTarjetaBloqueada; boton = t.colorBotonBloqueada;  break;
            }

            if (t.imagenFondo != null)
                t.imagenFondo.color = fondo;

            if (t.textoRequisitos != null)
            {
                t.textoRequisitos.color = estado == 0 ? t.colorEfectoComprada
                                        : estado == 1 ? t.colorEfectoDisponible
                                        : t.colorEfectoApagado;
            }

            if (t.botonComprar != null && t.botonComprar.image != null)
                t.botonComprar.image.color = boton;

            if (t.textoBotonComprar != null)
            {
                t.textoBotonComprar.text = etiquetas[estado];
                t.textoBotonComprar.color = estado == 2 ? t.colorTextoBotonSinOro : t.colorTextoBotonNormal;
            }
        }

        Debug.Log($"[#58] Previsualizando estados en {tarjetas.Length} tarjetas " +
                  "(comprada / disponible / sin oro / bloqueada, en ese orden y repitiendo). " +
                  "Refresco automático APAGADO: usa 'Restaurar tarjetas' para volver.");
    }

    [MenuItem("Tools/Idle/Restaurar tarjetas tras previsualizar (#58)")]
    public static void RestaurarTrasPrevisualizar()
    {
        PopupMejorasHeroe popup = Object.FindFirstObjectByType<PopupMejorasHeroe>(FindObjectsInactive.Include);
        if (popup == null) return;

        CambiarRefrescoAutomatico(popup, true);

        if (Application.isPlaying)
            popup.Refrescar();

        Debug.Log("[#58] Tarjetas restauradas: vuelven a pintar su estado real.");
    }

    private static void CambiarRefrescoAutomatico(PopupMejorasHeroe popup, bool activo)
    {
        SerializedObject so = new SerializedObject(popup);
        SerializedProperty prop = so.FindProperty("refrescarMientrasEstaAbierto");
        if (prop == null) return;

        prop.boolValue = activo;
        so.ApplyModifiedProperties();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // AYUDAS
    // ─────────────────────────────────────────────────────────────────────────
    private static void Anclar(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivote)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = pivote;
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one;
    }

    private static void EstilarLinea(TextMeshProUGUI texto, bool aplicar, float tam,
                                     Color color, float desdeArriba, float alto)
    {
        if (texto == null || !aplicar) return;

        texto.fontSize = tam;
        texto.color = color;
        texto.alignment = TextAlignmentOptions.MidlineLeft;
        texto.enableAutoSizing = false;
        ApilarEnColumna(texto.rectTransform, desdeArriba, alto);
    }

    private static RectTransform BuscarOCrear(RectTransform padre, string nombre, out bool creado)
    {
        Transform existente = padre.Find(nombre);
        if (existente is RectTransform encontrado)
        {
            creado = false;
            return encontrado;
        }

        creado = true;
        GameObject nuevo = new GameObject(nombre, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(nuevo, $"Crear {nombre}");
        nuevo.layer = padre.gameObject.layer;

        RectTransform rt = nuevo.GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        return rt;
    }

    // Clona un texto que ya existe para heredar fuente, material y estilo del
    // proyecto, en vez de crear un TMP pelado con la fuente por defecto.
    private static TextMeshProUGUI ClonarTexto(TextMeshProUGUI existente, TextMeshProUGUI modelo,
                                               RectTransform padre, string nombre, out bool creado)
    {
        creado = false;

        if (existente != null && existente.transform.parent == padre)
            return existente;

        Transform yaEsta = padre.Find(nombre);
        if (yaEsta != null)
        {
            TextMeshProUGUI reutilizado = yaEsta.GetComponent<TextMeshProUGUI>();
            if (reutilizado != null) return reutilizado;
        }

        creado = true;
        GameObject copia = Object.Instantiate(modelo.gameObject, padre);
        Undo.RegisterCreatedObjectUndo(copia, $"Crear {nombre}");
        copia.name = nombre;

        TextMeshProUGUI texto = copia.GetComponent<TextMeshProUGUI>();
        texto.text = string.Empty;
        texto.color = Color.white;
        return texto;
    }
}
#endif
