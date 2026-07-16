using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// MONTADOR DE LA CABECERA DE LA ARENA  (rediseño al tema común, issue #34)
// · "Crear cabecera": crea dentro del panel de la Arena la tarjeta fija
//   "Tu puesto" (#puesto + avatar + nombre/poder + pts) y la fila de utilidades
//   (pill de intentos con icono de ticket + botón de refrescar), y lo cablea
//   todo en UIArena. Los objetos son placeholders de color plano: muévelos,
//   redimensiónalos y ponles arte a gusto — los textos los pinta el código.
// · Si textoCombates/botonRefrescar ya estaban cableados a otros objetos, se
//   RE-cablean a los nuevos y se avisa por consola para borrar los viejos a mano.
// · "Añadir poder al prefab": añade el TMP "TextoPoder" al prefab de fila del
//   ranking (bajo el nombre, más pequeño) y lo cablea en UIFilaRanking.
// · Idempotentes: recrear borra la cabecera previa; el prefab no duplica el TMP.
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorArenaUI
{
    private const string NOMBRE_TARJETA = "TarjetaMiPuesto";
    private const string NOMBRE_UTILIDADES = "FilaUtilidades";
    private const string NOMBRE_TEXTO_PODER = "TextoPoder";
    private const string NOMBRE_PILL_TICKETS = "PillTickets";

    // Acento morado del tema común (placeholders; el arte final lo pone el usuario).
    private static readonly Color MORADO_FONDO = new Color(0.32f, 0.22f, 0.55f, 0.55f);
    private static readonly Color MORADO_CLARO = new Color(0.72f, 0.60f, 1.00f);
    private static readonly Color GRIS_PLACA = new Color(0.10f, 0.09f, 0.16f, 0.85f);

    [MenuItem("Punk Slayer/Arena/Crear cabecera (tarjeta 'Tu puesto' + utilidades)")]
    public static void CrearCabecera()
    {
        UIArena ui = BuscarUIArena();
        if (ui == null)
        {
            EditorUtility.DisplayDialog("Cabecera de la Arena",
                "No encuentro UIArena en la escena. Selecciona el panel de la Arena en la jerarquía.", "Ok");
            return;
        }

        SerializedObject so = new SerializedObject(ui);
        GameObject panel = so.FindProperty("panelArena").objectReferenceValue as GameObject;
        Transform padre = panel != null ? panel.transform : ui.transform;

        // Idempotente: fuera la cabecera previa.
        Transform previa = padre.Find(NOMBRE_TARJETA);
        if (previa != null) Object.DestroyImmediate(previa.gameObject);
        Transform previaUtil = padre.Find(NOMBRE_UTILIDADES);
        if (previaUtil != null) Object.DestroyImmediate(previaUtil.gameObject);

        // ── Tarjeta "Tu puesto" (banda alta del panel; ajústala a gusto) ────────
        GameObject tarjeta = CrearRect(NOMBRE_TARJETA, padre,
            new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.90f));
        Image fondoTarjeta = tarjeta.AddComponent<Image>();
        fondoTarjeta.color = MORADO_FONDO;
        fondoTarjeta.raycastTarget = false;

        TextMeshProUGUI tPuesto = CrearTexto("TextoPuesto", tarjeta.transform,
            new Vector2(0f, 0f), new Vector2(0.14f, 1f), "#—", 40f, TextAlignmentOptions.Center);
        tPuesto.color = MORADO_CLARO;

        GameObject avatar = CrearRect("Avatar", tarjeta.transform,
            new Vector2(0.15f, 0.12f), new Vector2(0.28f, 0.88f));
        Image imgAvatar = avatar.AddComponent<Image>();
        imgAvatar.color = Color.white;
        imgAvatar.preserveAspect = true;
        imgAvatar.raycastTarget = false;
        imgAvatar.enabled = false; // lo enciende el código al resolver el avatar

        TextMeshProUGUI tNombre = CrearTexto("TextoNombre", tarjeta.transform,
            new Vector2(0.30f, 0.48f), new Vector2(0.72f, 0.96f), "Tú", 34f, TextAlignmentOptions.BottomLeft);
        TextMeshProUGUI tPoder = CrearTexto(NOMBRE_TEXTO_PODER, tarjeta.transform,
            new Vector2(0.30f, 0.06f), new Vector2(0.72f, 0.48f), "Poder —", 26f, TextAlignmentOptions.TopLeft);
        tPoder.color = MORADO_CLARO;
        TextMeshProUGUI tPuntos = CrearTexto("TextoPuntos", tarjeta.transform,
            new Vector2(0.72f, 0f), new Vector2(0.98f, 1f), "— pts", 30f, TextAlignmentOptions.Right);

        // ── Fila de utilidades: pill de intentos (ticket) + botón refrescar ─────
        GameObject fila = CrearRect(NOMBRE_UTILIDADES, padre,
            new Vector2(0.05f, 0.735f), new Vector2(0.95f, 0.79f));

        GameObject pill = CrearRect("PillIntentos", fila.transform,
            new Vector2(0f, 0f), new Vector2(0.34f, 1f));
        Image fondoPill = pill.AddComponent<Image>();
        fondoPill.color = GRIS_PLACA;
        fondoPill.raycastTarget = false;

        GameObject icono = CrearRect("IconoTicket", pill.transform,
            new Vector2(0.04f, 0.14f), new Vector2(0.30f, 0.86f));
        Image imgIcono = icono.AddComponent<Image>();
        imgIcono.color = MORADO_CLARO;    // placeholder: ponle el arte del ticket
        imgIcono.preserveAspect = true;
        imgIcono.raycastTarget = false;

        TextMeshProUGUI tCombates = CrearTexto("TextoIntentos", pill.transform,
            new Vector2(0.32f, 0f), new Vector2(0.96f, 1f), "5/5", 30f, TextAlignmentOptions.Center);

        GameObject boton = CrearRect("BotonRefrescar", fila.transform,
            new Vector2(0.86f, 0f), new Vector2(1f, 1f));
        Image fondoBoton = boton.AddComponent<Image>();
        fondoBoton.color = GRIS_PLACA;
        Button btn = boton.AddComponent<Button>();
        btn.targetGraphic = fondoBoton;
        TextMeshProUGUI tRefresh = CrearTexto("Simbolo", boton.transform,
            Vector2.zero, Vector2.one, "↻", 34f, TextAlignmentOptions.Center);
        tRefresh.color = MORADO_CLARO;

        // ── Cableado en UIArena (avisando de lo que se re-cablea) ───────────────
        AvisarSiRecablea(so, "textoCombates", tCombates.gameObject);
        AvisarSiRecablea(so, "botonRefrescar", boton);

        so.FindProperty("tarjetaMiPuesto").objectReferenceValue = tarjeta;
        so.FindProperty("textoMiPuestoNum").objectReferenceValue = tPuesto;
        so.FindProperty("textoMiNombre").objectReferenceValue = tNombre;
        so.FindProperty("textoMiPoder").objectReferenceValue = tPoder;
        so.FindProperty("textoMiPuntos").objectReferenceValue = tPuntos;
        so.FindProperty("imagenMiAvatar").objectReferenceValue = imgAvatar;
        so.FindProperty("textoCombates").objectReferenceValue = tCombates;
        so.FindProperty("botonRefrescar").objectReferenceValue = btn;
        so.ApplyModifiedProperties();

        Undo.RegisterCreatedObjectUndo(tarjeta, "Crear cabecera de la Arena");
        Undo.RegisterCreatedObjectUndo(fila, "Crear cabecera de la Arena");
        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        Selection.activeGameObject = tarjeta;

        EditorUtility.DisplayDialog("Cabecera de la Arena",
            "Tarjeta 'Tu puesto' y fila de utilidades creadas y cableadas.\n" +
            "Ajusta posición/arte a gusto; los textos los pinta UIArena en runtime.\n" +
            "Si tenías la pill vieja 'Tu puesto: #...' o el botón Refrescar antiguos, bórralos a mano.", "Ok");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // PILL DE TICKETS (cartera; issue #53): crea "PillTickets" junto a la pill de
    // intentos (misma geometría, desplazada a la derecha), con el arte del ticket
    // de Assets/UI/Loot, y la cablea en UIArena (raizTickets/textoTickets). De
    // paso cablea textoBotonPelear (el TMP bajo botonPelear) para que el botón
    // pueda mostrar el precio ("Pelear · 1 Ticket"). Idempotente.
    // ─────────────────────────────────────────────────────────────────────────
    [MenuItem("Punk Slayer/Arena/Crear pill de tickets (cartera)")]
    public static void CrearPillTickets()
    {
        UIArena ui = BuscarUIArena();
        if (ui == null)
        {
            EditorUtility.DisplayDialog("Pill de tickets",
                "No encuentro UIArena en la escena. Selecciona el panel de la Arena en la jerarquía.", "Ok");
            return;
        }

        SerializedObject so = new SerializedObject(ui);

        // Geometría de referencia: la pill de intentos (padre del textoCombates).
        var propCombates = so.FindProperty("textoCombates");
        var textoCombates = propCombates != null ? propCombates.objectReferenceValue as TextMeshProUGUI : null;
        RectTransform refRect = textoCombates != null ? textoCombates.transform.parent as RectTransform : null;
        Transform padre;
        if (refRect != null && refRect.parent != null)
        {
            padre = refRect.parent; // hermana de PillIntentos, en la fila de utilidades
        }
        else
        {
            GameObject panel = so.FindProperty("panelArena").objectReferenceValue as GameObject;
            padre = panel != null ? panel.transform : ui.transform;
        }

        // Idempotente: fuera la pill anterior bajo ese padre.
        Transform previa = padre.Find(NOMBRE_PILL_TICKETS);
        if (previa != null) Object.DestroyImmediate(previa.gameObject);

        GameObject pill;
        if (refRect != null)
        {
            // Copia los anclajes de la pill de intentos, desplazados a su derecha.
            float ancho = refRect.anchorMax.x - refRect.anchorMin.x;
            float x0 = refRect.anchorMax.x + 0.02f;
            pill = CrearRect(NOMBRE_PILL_TICKETS, padre,
                new Vector2(x0, refRect.anchorMin.y),
                new Vector2(x0 + ancho * 0.75f, refRect.anchorMax.y));
        }
        else
        {
            pill = CrearRect(NOMBRE_PILL_TICKETS, padre,
                new Vector2(0.38f, 0.735f), new Vector2(0.62f, 0.79f));
        }
        Image fondoPill = pill.AddComponent<Image>();
        fondoPill.color = GRIS_PLACA;
        fondoPill.raycastTarget = false;

        GameObject icono = CrearRect("IconoTicket", pill.transform,
            new Vector2(0.06f, 0.14f), new Vector2(0.40f, 0.86f));
        Image imgIcono = icono.AddComponent<Image>();
        imgIcono.preserveAspect = true;
        imgIcono.raycastTarget = false;
        Sprite ticket = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Loot/ticketArena.png");
        if (ticket != null) imgIcono.sprite = ticket;
        else imgIcono.color = MORADO_CLARO; // placeholder si falta el arte

        TextMeshProUGUI tTickets = CrearTexto("TextoTickets", pill.transform,
            new Vector2(0.42f, 0f), new Vector2(0.96f, 1f), "0", 30f, TextAlignmentOptions.Center);

        // ── Cableado en UIArena ──
        so.FindProperty("raizTickets").objectReferenceValue = pill;
        so.FindProperty("textoTickets").objectReferenceValue = tTickets;

        // El precio va en la etiqueta del botón PELEAR (si tiene TMP y no estaba cableada).
        var propTextoPelear = so.FindProperty("textoBotonPelear");
        if (propTextoPelear != null && propTextoPelear.objectReferenceValue == null)
        {
            var botonPelear = so.FindProperty("botonPelear").objectReferenceValue as Button;
            TextMeshProUGUI etiqueta = botonPelear != null
                ? botonPelear.GetComponentInChildren<TextMeshProUGUI>(true) : null;
            if (etiqueta != null) propTextoPelear.objectReferenceValue = etiqueta;
            else Debug.LogWarning("[Arena] El botón PELEAR no tiene TMP hijo: cablea textoBotonPelear a mano si quieres el precio en el botón.");
        }
        so.ApplyModifiedProperties();

        Undo.RegisterCreatedObjectUndo(pill, "Crear pill de tickets");
        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        Selection.activeGameObject = pill;

        EditorUtility.DisplayDialog("Pill de tickets",
            "PillTickets creada y cableada (saldo + precio en el botón PELEAR).\n" +
            "Ajusta posición/arte a gusto; el número lo pinta UIArena en runtime.", "Ok");
    }

    [MenuItem("Punk Slayer/Arena/Cablear marco del nº1 en el prefab de fila")]
    public static void CablearMarcoTop1()
    {
        const string RUTA_ORO = "Assets/UI/Frames/Arena/fondoPrimerPuesto.png";
        Sprite oro = AssetDatabase.LoadAssetAtPath<Sprite>(RUTA_ORO);
        if (oro == null)
        {
            EditorUtility.DisplayDialog("Marco del nº1",
                "No puedo cargar '" + RUTA_ORO + "' como Sprite.\n" +
                "Comprueba que existe y que su Texture Type es 'Sprite (2D and UI)'.", "Ok");
            return;
        }

        UIArena ui = BuscarUIArena();
        var prefabFila = ui != null
            ? new SerializedObject(ui).FindProperty("prefabFilaRanking").objectReferenceValue as UIFilaRanking
            : null;
        if (prefabFila == null)
        {
            EditorUtility.DisplayDialog("Marco del nº1",
                "No encuentro el prefab de fila (UIArena.prefabFilaRanking).", "Ok");
            return;
        }

        string ruta = AssetDatabase.GetAssetPath(prefabFila);
        GameObject raiz = PrefabUtility.LoadPrefabContents(ruta);
        try
        {
            UIFilaRanking fila = raiz.GetComponentInChildren<UIFilaRanking>(true);
            SerializedObject soFila = new SerializedObject(fila);
            soFila.FindProperty("spriteTop1").objectReferenceValue = oro;
            soFila.ApplyModifiedProperties();
            PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
            Debug.Log("[Arena] spriteTop1 = fondoPrimerPuesto cableado en '" + ruta + "'.");
            EditorUtility.DisplayDialog("Marco del nº1",
                "Cableado: la fila del nº1 usará fondoPrimerPuesto.png en runtime.", "Ok");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(raiz);
        }
    }

    [MenuItem("Punk Slayer/Arena/Añadir poder al prefab de fila del ranking")]
    public static void AnadirPoderAlPrefab()
    {
        UIArena ui = BuscarUIArena();
        if (ui == null)
        {
            EditorUtility.DisplayDialog("Poder en la fila del ranking",
                "No encuentro UIArena en la escena para localizar el prefab de fila.", "Ok");
            return;
        }

        SerializedObject soArena = new SerializedObject(ui);
        var prefabFila = soArena.FindProperty("prefabFilaRanking").objectReferenceValue as UIFilaRanking;
        if (prefabFila == null)
        {
            EditorUtility.DisplayDialog("Poder en la fila del ranking",
                "UIArena no tiene prefabFilaRanking asignado.", "Ok");
            return;
        }

        string ruta = AssetDatabase.GetAssetPath(prefabFila);
        if (string.IsNullOrEmpty(ruta))
        {
            EditorUtility.DisplayDialog("Poder en la fila del ranking",
                "prefabFilaRanking no es un asset de prefab (¿es un objeto de escena?).", "Ok");
            return;
        }

        GameObject raiz = PrefabUtility.LoadPrefabContents(ruta);
        try
        {
            UIFilaRanking fila = raiz.GetComponentInChildren<UIFilaRanking>(true);
            if (fila == null)
            {
                EditorUtility.DisplayDialog("Poder en la fila del ranking",
                    "El prefab no tiene componente UIFilaRanking.", "Ok");
                return;
            }

            SerializedObject soFila = new SerializedObject(fila);
            var propPoder = soFila.FindProperty("textoPoder");
            if (propPoder.objectReferenceValue != null)
            {
                EditorUtility.DisplayDialog("Poder en la fila del ranking",
                    "El prefab ya tiene textoPoder cableado — nada que hacer.", "Ok");
                return;
            }

            // Geometría: bajo el nombre si existe; si no, mitad inferior de la fila.
            var propNombre = soFila.FindProperty("textoNombre");
            var nombre = propNombre != null ? propNombre.objectReferenceValue as TextMeshProUGUI : null;
            Transform padre = nombre != null ? nombre.transform.parent : fila.transform;

            TextMeshProUGUI tPoder;
            if (nombre != null)
            {
                RectTransform rN = nombre.rectTransform;
                tPoder = CrearTexto(NOMBRE_TEXTO_PODER, padre,
                    rN.anchorMin, new Vector2(rN.anchorMax.x, Mathf.Lerp(rN.anchorMin.y, rN.anchorMax.y, 0.45f)),
                    "Poder —", Mathf.Max(14f, nombre.fontSize * 0.6f), TextAlignmentOptions.TopLeft);
                RectTransform rP = tPoder.rectTransform;
                rP.offsetMin = rN.offsetMin;
                rP.offsetMax = new Vector2(rN.offsetMax.x, rN.offsetMin.y);
                // El nombre sube a la mitad alta para dejar sitio al poder.
                rN.anchorMin = new Vector2(rN.anchorMin.x, Mathf.Lerp(rN.anchorMin.y, rN.anchorMax.y, 0.45f));
                nombre.alignment = TextAlignmentOptions.BottomLeft;
            }
            else
            {
                tPoder = CrearTexto(NOMBRE_TEXTO_PODER, padre,
                    new Vector2(0.25f, 0f), new Vector2(0.8f, 0.45f),
                    "Poder —", 18f, TextAlignmentOptions.TopLeft);
            }
            tPoder.color = MORADO_CLARO;

            propPoder.objectReferenceValue = tPoder;
            soFila.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
            Debug.Log("[Arena] TextoPoder añadido y cableado en el prefab '" + ruta + "'. Ajusta tipografía a gusto.");
            EditorUtility.DisplayDialog("Poder en la fila del ranking",
                "TextoPoder añadido al prefab de fila y cableado.\nSe pinta solo si la entrada trae poder (snapshots nuevos).", "Ok");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(raiz);
        }
    }

    // ── Utilidades ────────────────────────────────────────────────────────────
    private static void AvisarSiRecablea(SerializedObject so, string campo, GameObject nuevo)
    {
        var prop = so.FindProperty(campo);
        Object viejo = prop != null ? prop.objectReferenceValue : null;
        if (viejo != null && !(viejo is Component c && c.gameObject == nuevo))
            Debug.LogWarning("[Arena] '" + campo + "' estaba cableado a '" + viejo.name +
                             "' y ahora apunta al nuevo widget. Borra el objeto viejo de la escena si sobra.");
    }

    private static GameObject CrearRect(string nombre, Transform padre, Vector2 aMin, Vector2 aMax)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.layer = padre.gameObject.layer;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go;
    }

    private static TextMeshProUGUI CrearTexto(string nombre, Transform padre, Vector2 aMin, Vector2 aMax,
                                              string texto, float tamano, TextAlignmentOptions alineado)
    {
        GameObject go = CrearRect(nombre, padre, aMin, aMax);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = texto;
        tmp.fontSize = tamano;
        tmp.enableAutoSizing = false;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = alineado;
        tmp.raycastTarget = false;
        return tmp;
    }

    // UIArena desde la selección (padre o hijos, incluye inactivos) o el único de la escena.
    private static UIArena BuscarUIArena()
    {
        GameObject sel = Selection.activeGameObject;
        if (sel != null)
        {
            UIArena ui = sel.GetComponentInParent<UIArena>(true);
            if (ui == null) ui = sel.GetComponentInChildren<UIArena>(true);
            if (ui != null) return ui;
        }
        return Object.FindAnyObjectByType<UIArena>(FindObjectsInactive.Include);
    }
}
