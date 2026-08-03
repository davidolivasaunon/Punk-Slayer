#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// BOTONES DE RAREZA EN LA VENTA MÚLTIPLE (#42, utilidad de EDITOR)
// En los dos menús de venta (popup de slot y bandeja de equipo nuevo):
//   1. Crea el contenedor "BotonesRareza" (con layout horizontal) en el sitio
//      exacto del viejo desplegable "Marcar hasta rareza…", copiando su rect.
//   2. Lo cablea al campo 'botonesRareza' del componente.
//   3. BORRA el desplegable de la escena (los chips los pinta el código).
// Idempotente: si el desplegable ya no está, recoloca/recablea el contenedor.
// ─────────────────────────────────────────────────────────────────────────────
public static class CrearBotonesRarezaVenta
{
    private const string NOMBRE = "BotonesRareza";

    [MenuItem("Tools/Idle/Botones de rareza en venta (quitar desplegable)")]
    public static void Crear()
    {
        int hechos = 0;
        hechos += Migrar(Buscar<UIPopupInventarioSlot>());
        hechos += Migrar(Buscar<UIBandejaNuevoEquipo>());

        EditorUtility.DisplayDialog("Botones de rareza",
            hechos > 0
                ? hechos + " menú(s) migrados: fila de botones creada y desplegable eliminado.\nGuarda la escena."
                : "No encontré los menús de venta en la escena (¿está abierta SampleScene?).", "Ok");
    }

    // Devuelve 1 si migró el componente, 0 si no lo encontró.
    private static int Migrar(Component menu)
    {
        if (menu == null) return 0;

        SerializedObject so = new SerializedObject(menu);
        SerializedProperty propFila = so.FindProperty("botonesRareza");
        if (propFila == null)
        {
            Debug.LogError($"[BotonesRareza] '{menu.GetType().Name}' no tiene el campo 'botonesRareza' (¿código sin recompilar?).");
            return 0;
        }

        TMP_Dropdown dropdown = menu.GetComponentInChildren<TMP_Dropdown>(true);
        bool habiaDropdown = dropdown != null;

        // Sitio y geometría: los del desplegable si sigue ahí; si no, los del
        // contenedor ya creado en una pasada anterior (solo recablea).
        Transform padre;
        GameObject fila;
        if (dropdown != null)
        {
            RectTransform rectDropdown = dropdown.transform as RectTransform;
            padre = dropdown.transform.parent;

            Transform previa = padre.Find(NOMBRE);
            if (previa != null) Object.DestroyImmediate(previa.gameObject);

            fila = new GameObject(NOMBRE, typeof(RectTransform));
            fila.layer = padre.gameObject.layer;
            RectTransform rt = fila.GetComponent<RectTransform>();
            rt.SetParent(padre, false);
            rt.SetSiblingIndex(dropdown.transform.GetSiblingIndex());
            rt.anchorMin = rectDropdown.anchorMin;
            rt.anchorMax = rectDropdown.anchorMax;
            rt.pivot = rectDropdown.pivot;
            rt.anchoredPosition = rectDropdown.anchoredPosition;
            rt.sizeDelta = rectDropdown.sizeDelta;

            Undo.RegisterCreatedObjectUndo(fila, "Crear botones de rareza");
            Undo.DestroyObjectImmediate(dropdown.gameObject); // adiós, desplegable
        }
        else
        {
            UIBotonesRarezaVenta existente = menu.GetComponentInChildren<UIBotonesRarezaVenta>(true);
            if (existente == null)
            {
                Debug.LogWarning($"[BotonesRareza] '{menu.GetType().Name}': ni desplegable ni fila previa; nada que hacer.");
                return 0;
            }
            fila = existente.gameObject;
        }

        // El reparto (cuadrícula 5×2 de las 10 rarezas) lo monta el propio
        // componente en runtime; aquí solo se limpia el layout horizontal que
        // dejaban las pasadas antiguas de este menú.
        HorizontalLayoutGroup layoutViejo = fila.GetComponent<HorizontalLayoutGroup>();
        if (layoutViejo != null) Object.DestroyImmediate(layoutViejo);

        UIBotonesRarezaVenta comp = fila.GetComponent<UIBotonesRarezaVenta>();
        if (comp == null) comp = fila.AddComponent<UIBotonesRarezaVenta>();

        // Arte: socket tintable y su gemelo con el check integrado (ambos en
        // blanco; el código los tinta del color del tier). Reejecutable.
        SerializedObject soFila = new SerializedObject(comp);
        AsignarSprite(soFila, "spriteSocket", "Assets/UI/Frames/Inventario/SocketRareza.png");
        AsignarSprite(soFila, "spriteSocketCheck", "Assets/UI/Frames/Inventario/SocketRarezaCheck.png");
        soFila.ApplyModifiedProperties();

        // Arte del RESTO de la banda (concepto troceado 2026-07-16): marco con
        // rayas divisorias en la Image del panel de venta, y botón Vender con
        // sprite por estado (SpriteSwap: encendido normal, apagado disabled).
        Image marcoVenta = so.FindProperty("marcoVenta").objectReferenceValue as Image;
        Sprite marcoSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Frames/Inventario/MarcoVenta.png");
        if (marcoVenta != null && marcoSprite != null)
        {
            SerializedObject soMarco = new SerializedObject(marcoVenta);
            soMarco.FindProperty("m_Sprite").objectReferenceValue = marcoSprite;
            soMarco.FindProperty("m_Color").colorValue = Color.white;
            soMarco.ApplyModifiedProperties();
            EditorUtility.SetDirty(marcoVenta);
        }

        // Posición del Vender EN MODO SELECCIÓN (pedida por David 2026-07-16):
        // hueco derecho del marco nuevo, X 0.76–0.95 · Y 0.60–0.85.
        SerializedProperty propAnclas = so.FindProperty("anchorVenderSeleccion");
        if (propAnclas != null)
            propAnclas.vector4Value = new Vector4(0.76f, 0.60f, 0.95f, 0.85f);

        Button botonVender = so.FindProperty("botonVender").objectReferenceValue as Button;
        Sprite venderOn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Frames/Inventario/BotonVender(Activado).png");
        Sprite venderOff = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Frames/Inventario/BotonVender(Desactivado).png");
        if (botonVender != null && venderOn != null && venderOff != null)
        {
            Image imgVender = botonVender.image != null ? botonVender.image : botonVender.GetComponent<Image>();
            if (imgVender != null)
            {
                SerializedObject soImg = new SerializedObject(imgVender);
                soImg.FindProperty("m_Sprite").objectReferenceValue = venderOn;
                soImg.FindProperty("m_Color").colorValue = Color.white;
                soImg.ApplyModifiedProperties();
                EditorUtility.SetDirty(imgVender);
            }

            SerializedObject soBoton = new SerializedObject(botonVender);
            soBoton.FindProperty("m_Transition").enumValueIndex = (int)Selectable.Transition.SpriteSwap;
            soBoton.FindProperty("m_SpriteState.m_DisabledSprite").objectReferenceValue = venderOff;
            soBoton.FindProperty("m_SpriteState.m_PressedSprite").objectReferenceValue = venderOff;
            soBoton.ApplyModifiedProperties();
            EditorUtility.SetDirty(botonVender);
        }

        propFila.objectReferenceValue = comp;
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(menu);
        EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        Debug.Log($"[BotonesRareza] '{menu.GetType().Name}': fila lista y cableada" +
                  (habiaDropdown ? " (desplegable eliminado)." : " (recableada)."));
        return 1;
    }

    // Carga el PNG como Sprite y lo asigna al campo; si el asset no existe aún
    // (p. ej. el check todavía sin recortar), avisa y deja el campo como esté.
    private static void AsignarSprite(SerializedObject so, string campo, string ruta)
    {
        SerializedProperty p = so.FindProperty(campo);
        if (p == null) return;

        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        if (s == null)
        {
            Debug.LogWarning($"[BotonesRareza] Sin sprite en '{ruta}' (campo '{campo}'); se queda como está.");
            return;
        }
        p.objectReferenceValue = s;
    }

    // Primer componente T de la escena cargada (incluye inactivos, excluye prefabs).
    private static T Buscar<T>() where T : Component
    {
        foreach (T c in Resources.FindObjectsOfTypeAll<T>())
            if (c.gameObject.scene.isLoaded && !EditorUtility.IsPersistent(c))
                return c;
        return null;
    }
}
#endif
