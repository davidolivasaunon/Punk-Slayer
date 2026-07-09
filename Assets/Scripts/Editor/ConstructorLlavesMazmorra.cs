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

    // ─────────────────────────────────────────────────────────────────────────
    // PILLS EN LAS TARJETAS de la pantalla de selección: crea una pill de llaves
    // junto al chip de intentos de CADA UIBotonMazmorra (copiando su geometría,
    // desplazada a la izquierda) y la cablea (raizLlaves/textoLlaves). Idempotente.
    // De paso corrige el texto del temporizador de reset si aún dice "llaves"
    // (lo que se renueva a diario son los INTENTOS; las Llaves son permanentes).
    // ─────────────────────────────────────────────────────────────────────────
    [MenuItem("Punk Slayer/Mazmorras/Crear pills de llaves en tarjetas (selección de mazmorras)")]
    public static void CrearPillsEnTarjetas()
    {
        int creadas = 0;
        foreach (UIBotonMazmorra tarjeta in Object.FindObjectsByType<UIBotonMazmorra>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject so = new SerializedObject(tarjeta);

            // Las tarjetas reales tienen botón; cualquier resto intruso, no.
            var propBoton = so.FindProperty("boton");
            if (propBoton == null || propBoton.objectReferenceValue == null) continue;

            // Referencia de geometría: el chip de intentos de la tarjeta.
            var propPillIntentos = so.FindProperty("objetoPill");
            GameObject pillIntentos = propPillIntentos != null ? propPillIntentos.objectReferenceValue as GameObject : null;
            RectTransform refRect = pillIntentos != null ? pillIntentos.GetComponent<RectTransform>() : null;
            Transform padre = refRect != null ? refRect.parent : tarjeta.transform;

            Transform previa = padre.Find(NOMBRE_PILL);
            if (previa != null) Object.DestroyImmediate(previa.gameObject);

            // A la IZQUIERDA del chip de intentos (a la derecha está el borde).
            Vector2 offset = refRect != null ? new Vector2(-(refRect.rect.width + 8f), 0f) : Vector2.zero;
            GameObject pill = ConstruirPill(padre, refRect, offset, out TextMeshProUGUI tmp);

            so.FindProperty("raizLlaves").objectReferenceValue = pill;
            so.FindProperty("textoLlaves").objectReferenceValue = tmp;
            so.ApplyModifiedProperties();

            Undo.RegisterCreatedObjectUndo(pill, "Crear pill de llaves (tarjeta)");
            EditorSceneManager.MarkSceneDirty(pill.scene);
            creadas++;
        }

        // Temporizador: "Las llaves se renuevan..." → "Los intentos se renuevan...".
        foreach (UITemporizadorResetMazmorras timer in Object.FindObjectsByType<UITemporizadorResetMazmorras>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject soT = new SerializedObject(timer);
            var propFormato = soT.FindProperty("formato");
            if (propFormato != null && propFormato.stringValue.ToLowerInvariant().Contains("llaves"))
            {
                propFormato.stringValue = "Los intentos se renuevan en {0}";
                soT.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(timer.gameObject.scene);
                Debug.Log("[Llaves] Texto del temporizador corregido: ahora habla de intentos, no de llaves.");
            }
        }

        EditorUtility.DisplayDialog("Pills de llaves en tarjetas",
            creadas + " pill(s) creadas y cableadas en las tarjetas. Ajusta posición/arte a gusto.", "Ok");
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

        // A la DERECHA de la pill de intentos (en la cabecera del detalle hay hueco).
        Vector2 offset = refRect != null ? new Vector2(refRect.rect.width + 12f, 0f) : Vector2.zero;
        GameObject pill = ConstruirPill(padre, refRect, offset, out TextMeshProUGUI tmp);

        // ── Cableado en UIMazmorra ──
        so.FindProperty("raizLlaves").objectReferenceValue = pill;
        so.FindProperty("textoLlaves").objectReferenceValue = tmp;
        so.ApplyModifiedProperties();

        Undo.RegisterCreatedObjectUndo(pill, "Crear pill de llaves");
        EditorSceneManager.MarkSceneDirty(pill.scene);
        Selection.activeGameObject = pill;
        Debug.Log("[Llaves] PillLlaves creada y cableada en UIMazmorra (padre: " + padre.name + "). Ajusta posición/arte a gusto.");
    }

    // Construye una pill de llaves (fondo + icono placeholder dorado + número TMP)
    // bajo 'padre'. Si hay 'refRect' (pill de intentos), copia su geometría y se
    // desplaza 'offset'; si no, esquina superior derecha por defecto. El número y
    // su color los pinta el componente cableado (UIMazmorra / UIBotonMazmorra).
    private static GameObject ConstruirPill(Transform padre, RectTransform refRect, Vector2 offset, out TextMeshProUGUI tmp)
    {
        GameObject pill = new GameObject(NOMBRE_PILL, typeof(RectTransform), typeof(Image));
        pill.layer = padre.gameObject.layer;
        pill.transform.SetParent(padre, false);
        Image fondo = pill.GetComponent<Image>();
        fondo.color = new Color(0f, 0f, 0f, 0.35f);
        fondo.raycastTarget = false;

        RectTransform rt = pill.GetComponent<RectTransform>();
        if (refRect != null)
        {
            rt.anchorMin = refRect.anchorMin;
            rt.anchorMax = refRect.anchorMax;
            rt.pivot = refRect.pivot;
            rt.sizeDelta = refRect.sizeDelta;
            rt.anchoredPosition = refRect.anchoredPosition + offset;
        }
        else
        {
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -24f);
            rt.sizeDelta = new Vector2(140f, 48f);
        }

        // Icono de llave (placeholder dorado; ponle el arte en el Inspector).
        GameObject icono = new GameObject("Icono", typeof(RectTransform), typeof(Image));
        icono.layer = pill.layer;
        icono.transform.SetParent(pill.transform, false);
        Image imgIcono = icono.GetComponent<Image>();
        imgIcono.color = new Color(1f, 0.85f, 0.3f);
        imgIcono.raycastTarget = false;
        RectTransform rtIcono = icono.GetComponent<RectTransform>();
        rtIcono.anchorMin = rtIcono.anchorMax = new Vector2(0f, 0.5f);
        rtIcono.pivot = new Vector2(0f, 0.5f);
        rtIcono.anchoredPosition = new Vector2(8f, 0f);
        rtIcono.sizeDelta = new Vector2(28f, 28f);

        // Número de llaves.
        GameObject texto = new GameObject("Texto", typeof(RectTransform));
        texto.layer = pill.layer;
        texto.transform.SetParent(pill.transform, false);
        tmp = texto.AddComponent<TextMeshProUGUI>();
        tmp.text = "0";
        tmp.fontSize = 28f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        RectTransform rtTexto = texto.GetComponent<RectTransform>();
        rtTexto.anchorMin = new Vector2(0f, 0f);
        rtTexto.anchorMax = new Vector2(1f, 1f);
        rtTexto.offsetMin = new Vector2(40f, 0f);   // hueco para el icono
        rtTexto.offsetMax = new Vector2(-8f, 0f);

        return pill;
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
