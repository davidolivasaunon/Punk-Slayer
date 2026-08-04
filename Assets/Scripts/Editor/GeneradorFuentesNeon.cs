#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// GENERADOR DE FUENTES SDF — TIPOGRAFÍA NEÓN (#55, utilidad de EDITOR)
// Crea los TMP Font Asset (SDF, atlas dinámico) para las 3 fuentes elegidas:
//   Orbitron Bold (títulos/botones) · Bebas Neue Regular (números grandes)
//   · Rajdhani Medium (texto/descripciones).
// Selecciona cada .ttf y dispara el mismo comando de menú que usa Unity
// ("Assets/Create/TextMeshPro/Font Asset/SDF"), para quedar 100% coherente
// con las fuentes SDF que ya tiene el proyecto (Oswald, Cinzel).
// Idempotente: si el asset SDF ya existe lo deja tal cual.
// ─────────────────────────────────────────────────────────────────────────────
public static class GeneradorFuentesNeon
{
    private const string Carpeta = "Assets/TextMesh Pro/Resources/Fonts & Materials";
    private const string MenuSDF = "Assets/Create/TextMeshPro/Font Asset/SDF";

    private static readonly (string ttf, string sdfName)[] Fuentes =
    {
        ("Orbitron-Bold.ttf", "Orbitron-Bold SDF"),
        ("BebasNeue-Regular.ttf", "BebasNeue-Regular SDF"),
        ("Rajdhani-Medium.ttf", "Rajdhani-Medium SDF"),
        ("Rajdhani-SemiBold.ttf", "Rajdhani-SemiBold SDF"),
    };

    [MenuItem("Tools/Idle/Generar Fuentes Neon (#55)")]
    public static void Generar()
    {
        int creadas = 0;
        foreach (var (ttf, sdfName) in Fuentes)
        {
            string sdfPath = Carpeta + "/" + sdfName + ".asset";
            if (File.Exists(sdfPath))
            {
                Debug.Log("[GeneradorFuentesNeon] Ya existe, se omite: " + sdfPath);
                continue;
            }

            string ttfPath = Carpeta + "/" + ttf;
            Font font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                Debug.LogError("[GeneradorFuentesNeon] No encuentro la fuente TTF: " + ttfPath);
                continue;
            }

            Selection.activeObject = font;
            Selection.objects = new Object[] { font };
            EditorApplication.ExecuteMenuItem(MenuSDF);

            if (File.Exists(sdfPath))
            {
                Debug.Log("[GeneradorFuentesNeon] Creado: " + sdfPath);
                creadas++;
            }
            else
            {
                Debug.LogError("[GeneradorFuentesNeon] No se generó el asset esperado (revisa 'Include Font Data' en el importador): " + sdfPath);
            }
        }

        Selection.activeObject = null;
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[GeneradorFuentesNeon] Listo. Font assets nuevos creados: " + creadas);
    }
}
#endif
