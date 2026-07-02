#if UNITY_EDITOR
using System.Text;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// VOLCAR JERARQUÍA INVENTARIO  (utilidad de EDITOR de SOLO LECTURA)
// No toca nada: escribe a DumpInventario.txt (en la raíz del proyecto) el árbol
// bajo PanelCentral de UIPopupInventarioSlot y UIBandejaNuevoEquipo, con los
// componentes relevantes, el destino de cada OnClick y el mapa de campos
// serializados. Sirve para diagnosticar el cableado sin adivinar.
// ─────────────────────────────────────────────────────────────────────────────
public static class VolcarInventario
{
    [MenuItem("Tools/Idle/Volcar Jerarquía Inventario")]
    public static void Volcar()
    {
        StringBuilder sb = new StringBuilder();
        Dump<UIPopupInventarioSlot>(sb, "UIPopupInventarioSlot (PopupInventario)");
        Dump<UIBandejaNuevoEquipo>(sb, "UIBandejaNuevoEquipo (PopupInventarioEquipoNuevo)");

        string ruta = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "DumpInventario.txt");
        File.WriteAllText(ruta, sb.ToString());
        Debug.Log("[Volcar] Escrito en: " + ruta + "\n\n" + sb.ToString());
    }

    private static void Dump<T>(StringBuilder sb, string titulo) where T : Component
    {
        T comp = Buscar<T>();
        sb.AppendLine("==== " + titulo + " ====");
        if (comp == null) { sb.AppendLine("  (no encontrado en escena)"); sb.AppendLine(); return; }

        Transform panel = comp.transform.Find("PanelCentral");
        DumpTree(sb, panel != null ? panel : comp.transform, 0);

        sb.AppendLine("  -- campos serializados --");
        SerializedObject so = new SerializedObject(comp);
        SerializedProperty p = so.GetIterator();
        while (p.NextVisible(true))
        {
            if (p.propertyType == SerializedPropertyType.ObjectReference)
            {
                Object o = p.objectReferenceValue;
                sb.AppendLine("    " + p.name + " = " + (o != null ? o.name + " (" + o.GetType().Name + ")" : "NULL"));
            }
        }
        sb.AppendLine();
    }

    private static void DumpTree(StringBuilder sb, Transform t, int nivel)
    {
        string ind = new string(' ', nivel * 2);
        string comps = "";
        Button b = t.GetComponent<Button>();
        if (b != null) comps += " [Button→" + OnClickInfo(b) + "]";
        if (t.GetComponent<TMP_Dropdown>() != null) comps += " [Dropdown]";
        if (t.GetComponent<Image>() != null) comps += " [Image]";
        TextMeshProUGUI tmp = t.GetComponent<TextMeshProUGUI>();
        if (tmp != null) comps += " [TMP=\"" + Corto(tmp.text) + "\"]";
        sb.AppendLine(ind + t.name + (t.gameObject.activeSelf ? "" : " (inactivo)") + comps);
        foreach (Transform h in t) DumpTree(sb, h, nivel + 1);
    }

    private static string OnClickInfo(Button b)
    {
        int n = b.onClick.GetPersistentEventCount();
        if (n == 0) return "sin OnClick";
        var partes = new List<string>();
        for (int i = 0; i < n; i++)
        {
            Object tgt = b.onClick.GetPersistentTarget(i);
            partes.Add((tgt != null ? tgt.GetType().Name : "?") + "." + b.onClick.GetPersistentMethodName(i));
        }
        return string.Join(",", partes);
    }

    private static string Corto(string s) => string.IsNullOrEmpty(s) ? "" : (s.Length > 20 ? s.Substring(0, 20) : s).Replace("\n", " ");

    private static T Buscar<T>() where T : Component
    {
        foreach (T c in Resources.FindObjectsOfTypeAll<T>())
            if (c.gameObject.scene.isLoaded && !EditorUtility.IsPersistent(c))
                return c;
        return null;
    }
}
#endif
