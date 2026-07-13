#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// CABLEAR BOTÓN CERRAR SESIÓN  (utilidad de EDITOR, un clic; idempotente; Undo)
// Crea el botón "CERRAR SESIÓN" en el panel de cuenta del UIPopupOpciones:
//   · Clona el BotonRecuperarCuenta que ya existe (hereda estilo y tamaño).
//   · Lo coloca justo debajo (o al final del LayoutGroup si el padre tiene uno).
//   · Le pone el texto "CERRAR SESIÓN" y un tinte rojizo para distinguirlo.
//   · Limpia listeners persistentes heredados del clon (el popup cablea el
//     onClick por código en runtime, en Cablear()).
//   · Asigna los campos serializados botonCerrarSesion y textoBotonCerrarSesion.
// Ejecutar con la escena abierta, revisar y Ctrl+S (o Ctrl+Z para deshacer).
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorBotonCerrarSesion
{
    [MenuItem("Tools/Idle/Cablear Boton Cerrar Sesion")]
    public static void Cablear()
    {
        UIPopupOpciones popup = Buscar<UIPopupOpciones>();
        if (popup == null)
        {
            Debug.LogError("[CerrarSesion] No hay UIPopupOpciones en la escena abierta.");
            return;
        }

        SerializedObject so = new SerializedObject(popup);
        Button recuperar = so.FindProperty("botonRecuperarCuenta").objectReferenceValue as Button;
        if (recuperar == null)
        {
            Debug.LogError("[CerrarSesion] El campo 'botonRecuperarCuenta' del popup está vacío: " +
                           "asígnalo en el Inspector y vuelve a ejecutar.");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Cablear Boton Cerrar Sesion");
        int grupo = Undo.GetCurrentGroup();

        // Reutiliza el botón si ya existe (idempotente); si no, clona el de recuperar.
        Transform padre = recuperar.transform.parent;
        Transform existente = DeepFind(popup.transform, "BotonCerrarSesion");
        GameObject go;
        if (existente != null)
        {
            go = existente.gameObject;
            Undo.RegisterFullObjectHierarchyUndo(go, "boton cerrar sesion");
        }
        else
        {
            go = Object.Instantiate(recuperar.gameObject, padre);
            go.name = "BotonCerrarSesion";
            Undo.RegisterCreatedObjectUndo(go, "BotonCerrarSesion");
            go.transform.SetSiblingIndex(recuperar.transform.GetSiblingIndex() + 1);

            // Sin LayoutGroup en el padre, lo bajamos a mano bajo el original.
            if (padre.GetComponent<LayoutGroup>() == null)
            {
                RectTransform rt = (RectTransform)go.transform;
                RectTransform rtRef = (RectTransform)recuperar.transform;
                rt.anchoredPosition = rtRef.anchoredPosition - new Vector2(0f, rtRef.rect.height + 12f);
            }
        }

        Button boton = go.GetComponent<Button>();
        if (boton == null)
        {
            Debug.LogError("[CerrarSesion] El objeto clonado no tiene Button. Revisa el BotonRecuperarCuenta.");
            return;
        }

        // El onClick se cablea por código en runtime: fuera lo heredado del clon.
        for (int i = boton.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(boton.onClick, i);

        // Texto y tinte rojizo (acción "de salida").
        TextMeshProUGUI texto = go.GetComponentInChildren<TextMeshProUGUI>(true);
        if (texto != null)
        {
            Undo.RecordObject(texto, "texto cerrar sesion");
            texto.text = "CERRAR SESIÓN";
            EditorUtility.SetDirty(texto);
        }
        Image img = boton.targetGraphic as Image;
        if (img == null) img = boton.GetComponent<Image>();
        if (img != null)
        {
            Undo.RecordObject(img, "tinte cerrar sesion");
            img.color = new Color(0.85f, 0.30f, 0.35f);
            EditorUtility.SetDirty(img);
        }

        SetRef(so, "botonCerrarSesion", boton);
        SetRef(so, "textoBotonCerrarSesion", texto);
        so.ApplyModifiedProperties();

        Undo.CollapseUndoOperations(grupo);
        EditorSceneManager.MarkSceneDirty(popup.gameObject.scene);
        Debug.Log("[CerrarSesion] ✔ Botón creado y cableado. Revisa en el editor y guarda (Ctrl+S) o deshaz (Ctrl+Z).");
    }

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

    private static void SetRef(SerializedObject so, string campo, Object valor)
    {
        SerializedProperty p = so.FindProperty(campo);
        if (p != null) p.objectReferenceValue = valor;
        else Debug.LogWarning($"[CerrarSesion] Campo '{campo}' no encontrado en {so.targetObject.GetType().Name}.");
    }
}
#endif
