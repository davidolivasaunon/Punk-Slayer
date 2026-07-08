using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// CREADOR DE LA PILL DE LLAVES  (pantalla de detalle de mazmorra)
// · Selecciona en la jerarquía la pantalla de mazmorra (el objeto con UIMazmorra,
//   o cualquier hijo/padre suyo) y ejecuta el menú: crea la pill "PillLlaves"
//   (fondo + icono placeholder + número) y la cablea en UIMazmorra
//   (campos raizLlaves / textoLlaves).
// · La coloca como HERMANA de la pill de intentos ("3/3") si está cableada;
//   si no, arriba a la derecha del panel. Muévela/estílala a gusto: el número
//   y su color (dorado / apagado a 0) los pinta UIMazmorra en runtime.
// · El icono va con sprite=null (cuadrado dorado): ponle el arte de la llave.
// · Idempotente: si ya existe una PillLlaves previa bajo el mismo padre, la
//   borra y la recrea.
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorLlavesMazmorra
{
    private const string NOMBRE_PILL = "PillLlaves";

    // ─────────────────────────────────────────────────────────────────────────
    // SANEAR: quita los UIBotonMazmorra "intrusos" que se colaron DENTRO de las
    // pantallas de detalle al duplicar la tarjeta de selección para montar la
    // cabecera. Escribían su pill de intentos y su badge de tipo (con el id que
    // tuvieran, aunque fuera de OTRA mazmorra) en los mismos textos que pinta
    // UIMazmorra → valores pisados "a destiempo". Antes de borrar cada intruso,
    // transfiere su referencia del badge de tipo a UIMazmorra.textoTipoRecompensa
    // (que ahora lo pinta con el id CORRECTO). Solo borra el COMPONENTE (el
    // GameObject de la cabecera y sus textos se quedan). Por seguridad, solo se
    // consideran intrusos los que no tienen botón cableado (las tarjetas reales
    // de selección sí lo tienen).
    // ─────────────────────────────────────────────────────────────────────────
    [MenuItem("Punk Slayer/Mazmorras/Sanear pantallas (quitar tarjetas intrusas)")]
    public static void SanearPantallas()
    {
        int borrados = 0;
        foreach (UIMazmorra ui in Object.FindObjectsByType<UIMazmorra>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject soUI = new SerializedObject(ui);
            var propPanel = soUI.FindProperty("panelMazmorra");
            GameObject panel = propPanel != null ? propPanel.objectReferenceValue as GameObject : null;
            GameObject raiz = panel != null ? panel : ui.gameObject;

            foreach (UIBotonMazmorra intruso in raiz.GetComponentsInChildren<UIBotonMazmorra>(true))
            {
                SerializedObject soBtn = new SerializedObject(intruso);
                var propBoton = soBtn.FindProperty("boton");
                if (propBoton != null && propBoton.objectReferenceValue != null)
                {
                    Debug.LogWarning("[Mazmorras] UIBotonMazmorra con botón cableado dentro de '" + raiz.name +
                                     "' — parece una tarjeta real, NO se borra. Revísalo a mano: " + intruso.gameObject.name);
                    continue;
                }

                // Rescata el badge de tipo para que lo siga pintando UIMazmorra.
                var propTipoUI = soUI.FindProperty("textoTipoRecompensa");
                var propTipoBtn = soBtn.FindProperty("textoTipoRecompensa");
                if (propTipoUI != null && propTipoUI.objectReferenceValue == null
                    && propTipoBtn != null && propTipoBtn.objectReferenceValue != null)
                {
                    propTipoUI.objectReferenceValue = propTipoBtn.objectReferenceValue;
                    soUI.ApplyModifiedProperties();
                }

                Debug.Log("[Mazmorras] Borrado UIBotonMazmorra intruso en '" + intruso.gameObject.name +
                          "' (dentro de la pantalla '" + ui.name + "').");
                Undo.DestroyObjectImmediate(intruso);
                borrados++;
                EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            }
        }

        EditorUtility.DisplayDialog("Sanear pantallas de mazmorra",
            borrados > 0
                ? borrados + " componente(s) intruso(s) eliminados. Guarda la escena."
                : "No se encontraron tarjetas intrusas dentro de las pantallas.", "Ok");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // CABLEAR una pill de llaves YA EXISTENTE (hecha a mano por el usuario):
    // selecciona en la jerarquía el GameObject de TU pill (dentro de la pantalla
    // de la mazmorra) y ejecuta este menú. Asigna raizLlaves = el objeto
    // seleccionado y textoLlaves = el primer TMP de sus hijos, en el UIMazmorra
    // padre. A partir de ahí el número lo pinta el código (dorado / gris a 0).
    // ─────────────────────────────────────────────────────────────────────────
    [MenuItem("Punk Slayer/Mazmorras/Cablear pill de llaves (desde selección)")]
    public static void CablearPillExistente()
    {
        GameObject sel = Selection.activeGameObject;
        if (sel == null)
        {
            EditorUtility.DisplayDialog("Cablear pill de llaves",
                "Selecciona en la jerarquía el GameObject de tu pill de llaves (dentro de la pantalla de mazmorra).", "Ok");
            return;
        }

        UIMazmorra ui = sel.GetComponentInParent<UIMazmorra>(true);
        if (ui == null)
        {
            EditorUtility.DisplayDialog("Cablear pill de llaves",
                "El objeto seleccionado no cuelga de ninguna pantalla con UIMazmorra.", "Ok");
            return;
        }

        TextMeshProUGUI tmp = sel.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp == null)
        {
            EditorUtility.DisplayDialog("Cablear pill de llaves",
                "La pill seleccionada no tiene ningún TextMeshProUGUI para el número.", "Ok");
            return;
        }

        SerializedObject so = new SerializedObject(ui);
        so.FindProperty("raizLlaves").objectReferenceValue = sel;
        so.FindProperty("textoLlaves").objectReferenceValue = tmp;
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);

        Debug.Log("[Llaves] Pill '" + sel.name + "' cableada en UIMazmorra de '" + ui.name +
                  "' (texto: '" + tmp.gameObject.name + "'). El número ya lo pinta el código.");
    }

    [MenuItem("Punk Slayer/Mazmorras/Crear pill de llaves (selección)")]
    public static void CrearPill()
    {
        UIMazmorra ui = BuscarUIMazmorra();
        if (ui == null)
        {
            EditorUtility.DisplayDialog("Pill de llaves",
                "No encuentro UIMazmorra. Selecciona en la jerarquía la pantalla de mazmorra.", "Ok");
            return;
        }

        SerializedObject so = new SerializedObject(ui);

        // Padre y rect de referencia: la pill de intentos si está cableada.
        Transform padre = null;
        RectTransform refRect = null;
        var propIntentos = so.FindProperty("textoIntentos");
        var textoIntentos = propIntentos != null ? propIntentos.objectReferenceValue as TextMeshProUGUI : null;
        if (textoIntentos != null && textoIntentos.transform.parent is RectTransform pillIntentos
            && pillIntentos.parent != null)
        {
            padre = pillIntentos.parent;   // hermana de la pill "3/3"
            refRect = pillIntentos;
        }
        if (padre == null)
        {
            var propPanel = so.FindProperty("panelMazmorra");
            var panel = propPanel != null ? propPanel.objectReferenceValue as GameObject : null;
            padre = panel != null ? panel.transform : ui.transform;
        }

        // Idempotente: fuera la pill anterior bajo ese padre.
        Transform previa = padre.Find(NOMBRE_PILL);
        if (previa != null) Object.DestroyImmediate(previa.gameObject);

        // ── Pill: fondo redondeable (sprite null = color sólido) ──
        GameObject pill = new GameObject(NOMBRE_PILL, typeof(RectTransform), typeof(Image));
        pill.transform.SetParent(padre, false);
        Image fondo = pill.GetComponent<Image>();
        fondo.color = new Color(0f, 0f, 0f, 0.35f);
        fondo.raycastTarget = false;

        RectTransform rt = pill.GetComponent<RectTransform>();
        if (refRect != null)
        {
            // Copia la geometría de la pill de intentos y se pone a su derecha.
            rt.anchorMin = refRect.anchorMin;
            rt.anchorMax = refRect.anchorMax;
            rt.pivot = refRect.pivot;
            rt.sizeDelta = refRect.sizeDelta;
            rt.anchoredPosition = refRect.anchoredPosition + new Vector2(refRect.rect.width + 12f, 0f);
        }
        else
        {
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -24f);
            rt.sizeDelta = new Vector2(140f, 48f);
        }

        // ── Icono de llave (placeholder dorado; el usuario le pone el arte) ──
        GameObject icono = new GameObject("Icono", typeof(RectTransform), typeof(Image));
        icono.transform.SetParent(pill.transform, false);
        Image imgIcono = icono.GetComponent<Image>();
        imgIcono.color = new Color(1f, 0.85f, 0.3f);
        imgIcono.raycastTarget = false;
        RectTransform rtIcono = icono.GetComponent<RectTransform>();
        rtIcono.anchorMin = rtIcono.anchorMax = new Vector2(0f, 0.5f);
        rtIcono.pivot = new Vector2(0f, 0.5f);
        rtIcono.anchoredPosition = new Vector2(8f, 0f);
        rtIcono.sizeDelta = new Vector2(28f, 28f);

        // ── Número de llaves (lo pinta UIMazmorra) ──
        GameObject texto = new GameObject("Texto", typeof(RectTransform));
        texto.transform.SetParent(pill.transform, false);
        TextMeshProUGUI tmp = texto.AddComponent<TextMeshProUGUI>();
        tmp.text = "0";
        tmp.fontSize = 28f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        RectTransform rtTexto = texto.GetComponent<RectTransform>();
        rtTexto.anchorMin = new Vector2(0f, 0f);
        rtTexto.anchorMax = new Vector2(1f, 1f);
        rtTexto.offsetMin = new Vector2(40f, 0f);   // hueco para el icono
        rtTexto.offsetMax = new Vector2(-8f, 0f);

        // ── Cableado en UIMazmorra ──
        so.FindProperty("raizLlaves").objectReferenceValue = pill;
        so.FindProperty("textoLlaves").objectReferenceValue = tmp;
        so.ApplyModifiedProperties();

        Undo.RegisterCreatedObjectUndo(pill, "Crear pill de llaves");
        EditorSceneManager.MarkSceneDirty(pill.scene);
        Selection.activeGameObject = pill;
        Debug.Log("[Llaves] PillLlaves creada y cableada en UIMazmorra (padre: " + padre.name + "). Ajusta posición/arte a gusto.");
    }

    // UIMazmorra desde la selección (padre o hijos, incluye inactivos) o, si no
    // hay selección útil, el único de la escena.
    private static UIMazmorra BuscarUIMazmorra()
    {
        GameObject sel = Selection.activeGameObject;
        if (sel != null)
        {
            UIMazmorra ui = sel.GetComponentInParent<UIMazmorra>(true);
            if (ui == null) ui = sel.GetComponentInChildren<UIMazmorra>(true);
            if (ui != null) return ui;
        }
        return Object.FindAnyObjectByType<UIMazmorra>(FindObjectsInactive.Include);
    }
}
