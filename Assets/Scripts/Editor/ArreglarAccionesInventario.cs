#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// ARREGLAR ACCIONES INVENTARIO  (utilidad de EDITOR, un clic; idempotente; Undo)
// Ajusta la escena viva al diseño nuevo de UIPopupInventarioSlot y
// UIBandejaNuevoEquipo SIN clonar ni recolocar (preserva el layout que ya hay):
//   · Usa los BotonForjar que YA existen en cada ficha → ForjarActual / ForjarSeleccionado.
//   · Deja el Vender SIEMPRE visible dentro del panel de venta y mete los "extras"
//     (dropdown + conteo + total + Limpiar) en un subgrupo "Extras" que es lo único
//     que el código enciende/apaga (campo barraVentaMultiple → Extras). Así Vender
//     no se esconde al salir del modo selección.
//   · Recablea Vender→AccionVender, Limpiar→LimpiarOSalir y el diálogo de confirmación.
//   · Borra lo muerto: GrupoAccionesNormales, BotonVenderVarios, BotonSalir, BotonVenderTodo.
//   · En la bandeja, además, mueve su BotonVender al panel de venta (en el hueco del
//     viejo "Vender todo").
// Reasigna todos los campos serializados. Ejecutar, revisar y Ctrl+S (o Ctrl+Z).
// ─────────────────────────────────────────────────────────────────────────────
public static class ArreglarAccionesInventario
{
    [MenuItem("Tools/Idle/Arreglar Acciones Inventario")]
    public static void Arreglar()
    {
        UIPopupInventarioSlot popup = Buscar<UIPopupInventarioSlot>();
        UIBandejaNuevoEquipo bandeja = Buscar<UIBandejaNuevoEquipo>();
        if (popup == null) { Debug.LogError("[AccionesInv] No hay UIPopupInventarioSlot en la escena abierta."); return; }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Arreglar Acciones Inventario");
        int grupo = Undo.GetCurrentGroup();

        ArreglarPopup(popup);
        if (bandeja != null) ArreglarBandeja(bandeja);
        else Debug.LogWarning("[AccionesInv] No hay UIBandejaNuevoEquipo en la escena: se arregla sólo el popup.");

        Undo.CollapseUndoOperations(grupo);
        EditorSceneManager.MarkSceneDirty(popup.gameObject.scene);
        Debug.Log("[AccionesInv] ✔ Hecho. Revisa en el editor y guarda (Ctrl+S) o deshaz (Ctrl+Z).");
    }

    // ─── Popup por slot ───────────────────────────────────────────────────────
    private static void ArreglarPopup(UIPopupInventarioSlot popup)
    {
        Transform panel = popup.transform.Find("PanelCentral");
        if (panel == null) { Debug.LogError("[AccionesInv] Popup sin PanelCentral."); return; }
        Undo.RegisterFullObjectHierarchyUndo(panel.gameObject, "acciones popup");

        Transform barra = DeepFind(panel, "GrupoVentaMultiple") ?? DeepFind(panel, "BarraVentaMultiple");
        Transform panelConf = DeepFind(panel, "PanelConfirmarVenta");
        if (barra == null) { Debug.LogError("[AccionesInv] Popup sin banda de venta (GrupoVentaMultiple)."); return; }

        // 1) Forja: los BotonForjar que YA existen en cada ficha.
        Button forjaActual = Comp<Button>(DeepFind(DeepFind(panel, "EquipoActual"), "BotonForjar"));
        Button forjaSel = Comp<Button>(DeepFind(DeepFind(panel, "EquipoSeleccionado"), "BotonForjar"));
        if (forjaActual != null) CablearClick(forjaActual, popup.ForjarActual);
        if (forjaSel != null) CablearClick(forjaSel, popup.ForjarSeleccionado);

        // 2) Fuera el grupo de acciones viejo (inactivo, botones muertos).
        DestruirSiExiste(panel, "GrupoAccionesNormales");

        // 3) Panel de venta: Vender fijo + subgrupo Extras conmutable.
        Button botonVender = Comp<Button>(DeepFind(barra, "BotonVender"));
        Button limpiar = Comp<Button>(DeepFind(barra, "BotonLimpiar") ?? DeepFind(barra, "BotonNinguno"));
        TextMeshProUGUI conteo = Comp<TextMeshProUGUI>(DeepFind(barra, "TextoConteoVenta"));
        TextMeshProUGUI total = Comp<TextMeshProUGUI>(DeepFind(barra, "TextoTotalVenta"));
        TMP_Dropdown dropdown = barra.GetComponentInChildren<TMP_Dropdown>(true);

        Transform extras = PrepararExtras(barra, dropdown, limpiar, conteo, total);
        RematarVenta(barra, extras, botonVender, limpiar, popup.AccionVender, popup.LimpiarOSalir);
        CablearConfirmacion(panelConf, popup.ConfirmarVentaMultiple, popup.CancelarConfirmacionVenta);

        SerializedObject so = new SerializedObject(popup);
        SetRef(so, "botonForjarActual", forjaActual);
        SetRef(so, "botonForjarSel", forjaSel);
        SetRef(so, "marcoVenta", ApagarMarco(barra));
        AsignarCamposVenta(so, botonVender, limpiar, extras, conteo, total, dropdown, panelConf);
        so.ApplyModifiedProperties();
    }

    // ─── Bandeja de equipo nuevo (sin forja) ──────────────────────────────────
    private static void ArreglarBandeja(UIBandejaNuevoEquipo bandeja)
    {
        Transform panel = bandeja.transform.Find("PanelCentral");
        if (panel == null) { Debug.LogWarning("[AccionesInv] Bandeja sin PanelCentral; se omite."); return; }
        Undo.RegisterFullObjectHierarchyUndo(panel.gameObject, "acciones bandeja");

        Transform barra = DeepFind(panel, "BarraVentaMultiple") ?? DeepFind(panel, "GrupoVentaMultiple");
        Transform panelConf = DeepFind(panel, "PanelConfirmarVenta");
        if (barra == null) { Debug.LogWarning("[AccionesInv] Bandeja sin banda de venta; se omite."); return; }

        Button botonVender = Comp<Button>(DeepFind(panel, "BotonVender"));

        // Mueve el Vender al panel de venta, al hueco del viejo "Vender todo".
        if (botonVender != null && botonVender.transform.parent != barra)
        {
            RectTransform rectVenderTodo = Rt(DeepFind(barra, "BotonVenderTodo"));
            botonVender.transform.SetParent(barra, false);
            if (rectVenderTodo != null) CopiarRect(rectVenderTodo, Rt(botonVender));
        }
        DestruirSiExiste(barra, "BotonVenderTodo");
        DestruirSiExiste(barra, "BotonSalir");
        DestruirSiExiste(panel, "GrupoAccionesNormales");   // queda vacío tras mover Vender

        Button limpiar = Comp<Button>(DeepFind(barra, "BotonLimpiar") ?? DeepFind(barra, "BotonNinguno"));
        TextMeshProUGUI conteo = Comp<TextMeshProUGUI>(DeepFind(barra, "TextoConteoVenta"));
        TextMeshProUGUI total = Comp<TextMeshProUGUI>(DeepFind(barra, "TextoTotalVenta"));
        TMP_Dropdown dropdown = barra.GetComponentInChildren<TMP_Dropdown>(true);

        Transform extras = PrepararExtras(barra, dropdown, limpiar, conteo, total);
        RematarVenta(barra, extras, botonVender, limpiar, bandeja.AccionVender, bandeja.LimpiarOSalir);
        CablearConfirmacion(panelConf, bandeja.ConfirmarVentaMultiple, bandeja.CancelarConfirmacionVenta);

        SerializedObject so = new SerializedObject(bandeja);
        SetRef(so, "marcoVenta", ApagarMarco(barra));
        AsignarCamposVenta(so, botonVender, limpiar, extras, conteo, total, dropdown, panelConf);
        so.ApplyModifiedProperties();
    }

    // ─── Piezas compartidas ───────────────────────────────────────────────────
    // Crea (o reutiliza) el subgrupo "Extras" (0-1 dentro de la banda) y mete ahí
    // los elementos que sólo aparecen en modo selección, preservando su posición.
    private static Transform PrepararExtras(Transform barra, params Component[] hijos)
    {
        Transform extras = DeepFind(barra, "Extras");
        if (extras == null)
        {
            GameObject go = new GameObject("Extras", typeof(RectTransform));
            go.layer = barra.gameObject.layer;
            Undo.RegisterCreatedObjectUndo(go, "Extras");
            extras = go.transform;
            extras.SetParent(barra, false);
            Anclar((RectTransform)extras, 0f, 0f, 1f, 1f);
        }
        extras.SetAsFirstSibling();                         // debajo del Vender
        foreach (Component c in hijos)
            if (c != null && c.transform.parent != extras) c.transform.SetParent(extras, false);
        return extras;
    }

    // Deja Vender siempre visible (encima), Limpiar renombrado/cableado y la banda
    // activa con los extras apagados (el código los enciende al seleccionar).
    private static void RematarVenta(Transform barra, Transform extras, Button botonVender, Button limpiar,
                                     UnityAction accionVender, UnityAction accionLimpiar)
    {
        if (botonVender != null)
        {
            botonVender.transform.SetAsLastSibling();
            CablearClick(botonVender, accionVender);
            PonerTextoBoton(botonVender, "Vender");
        }
        if (limpiar != null)
        {
            limpiar.gameObject.name = "BotonLimpiar";
            CablearClick(limpiar, accionLimpiar);
            PonerTextoBoton(limpiar, "Limpiar");
        }
        barra.gameObject.SetActive(true);
        extras.gameObject.SetActive(false);
    }

    private static void CablearConfirmacion(Transform panelConf, UnityAction si, UnityAction no)
    {
        if (panelConf == null) return;
        panelConf.SetAsLastSibling();
        panelConf.gameObject.SetActive(false);
        CablearClick(Comp<Button>(DeepFind(panelConf, "BotonSiVender")), si);
        CablearClick(Comp<Button>(DeepFind(panelConf, "BotonNo")), no);
    }

    private static void AsignarCamposVenta(SerializedObject so, Button botonVender, Button limpiar, Transform extras,
                                           TextMeshProUGUI conteo, TextMeshProUGUI total, TMP_Dropdown dropdown, Transform panelConf)
    {
        SetRef(so, "botonVender", botonVender);
        SetRef(so, "textoBotonVender", TextoDe(botonVender));
        SetRef(so, "barraVentaMultiple", extras.gameObject);
        SetRef(so, "botonLimpiar", limpiar);
        SetRef(so, "textoBotonLimpiar", TextoDe(limpiar));
        SetRef(so, "textoConteoVenta", conteo);
        SetRef(so, "textoTotalVenta", total);
        SetRef(so, "dropdownMarcarHasta", dropdown);
        if (panelConf != null)
        {
            SetRef(so, "panelConfirmarVenta", panelConf.gameObject);
            SetRef(so, "textoConfirmarVenta", Comp<TextMeshProUGUI>(DeepFind(panelConf, "TextoConfirmar")));
        }

        // "Vender grande": deja fijadas las anclas de reposo (grande) y de selección
        // (esquina), y aplica la de reposo en vivo para previsualizarla en el editor.
        // El código conmuta entre ambas según el modo. Idempotente (valores fijos).
        if (botonVender != null)
        {
            SetVec4(so, "anchorVenderReposo", ReposoGrande);
            SetVec4(so, "anchorVenderSeleccion", SeleccionEsquina);
            Anclar(Rt(botonVender), ReposoGrande.x, ReposoGrande.y, ReposoGrande.z, ReposoGrande.w);
        }
    }

    private static readonly Vector4 ReposoGrande = new Vector4(0.06f, 0.20f, 0.94f, 0.80f);
    private static readonly Vector4 SeleccionEsquina = new Vector4(0.75f, 0.6f, 0.95f, 0.9f);

    // ─── Utilidades ───────────────────────────────────────────────────────────
    private static T Buscar<T>() where T : Component
    {
        foreach (T c in Resources.FindObjectsOfTypeAll<T>())
            if (c.gameObject.scene.isLoaded && !EditorUtility.IsPersistent(c))
                return c;
        return null;
    }

    private static Transform DeepFind(Transform root, string nombre)
    {
        if (root == null) return null;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == nombre) return t;
        return null;
    }

    private static T Comp<T>(Transform t) where T : Component => t != null ? t.GetComponent<T>() : null;
    private static RectTransform Rt(Component c) => c != null ? c.GetComponent<RectTransform>() : null;
    private static TextMeshProUGUI TextoDe(Component c) => c != null ? c.GetComponentInChildren<TextMeshProUGUI>(true) : null;

    private static void DestruirSiExiste(Transform padre, string nombre)
    {
        Transform t = DeepFind(padre, nombre);
        if (t != null) Undo.DestroyObjectImmediate(t.gameObject);
    }

    // Apaga la Image (marco/fondo) de la banda para el estado de reposo y la devuelve.
    private static Image ApagarMarco(Transform barra)
    {
        Image marco = Comp<Image>(barra);
        if (marco != null) { Undo.RecordObject(marco, "marco"); marco.enabled = false; EditorUtility.SetDirty(marco); }
        return marco;
    }

    private static void CablearClick(Button boton, UnityAction accion)
    {
        if (boton == null) return;
        Undo.RecordObject(boton, "cablear");
        for (int i = boton.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(boton.onClick, i);
        UnityEventTools.AddVoidPersistentListener(boton.onClick, accion);
        EditorUtility.SetDirty(boton);
    }

    private static void PonerTextoBoton(Button boton, string texto)
    {
        TextMeshProUGUI t = TextoDe(boton);
        if (t != null) { Undo.RecordObject(t, "texto"); t.text = texto; t.enableAutoSizing = true; t.fontSizeMin = 10; EditorUtility.SetDirty(t); }
    }

    private static void Anclar(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        if (rt == null) return;
        Undo.RecordObject(rt, "anclar");
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        EditorUtility.SetDirty(rt);
    }

    private static void CopiarRect(RectTransform de, RectTransform a)
    {
        if (de == null || a == null) return;
        Undo.RecordObject(a, "rect");
        a.anchorMin = de.anchorMin; a.anchorMax = de.anchorMax; a.pivot = de.pivot;
        a.anchoredPosition = de.anchoredPosition; a.sizeDelta = de.sizeDelta;
        EditorUtility.SetDirty(a);
    }

    private static void SetRef(SerializedObject so, string campo, Object valor)
    {
        SerializedProperty p = so.FindProperty(campo);
        if (p != null) p.objectReferenceValue = valor;
        else Debug.LogWarning($"[AccionesInv] Campo '{campo}' no encontrado en {so.targetObject.GetType().Name}.");
    }

    private static void SetVec4(SerializedObject so, string campo, Vector4 v)
    {
        SerializedProperty p = so.FindProperty(campo);
        if (p != null) p.vector4Value = v;
        else Debug.LogWarning($"[AccionesInv] Campo '{campo}' no encontrado en {so.targetObject.GetType().Name}.");
    }
}
#endif
