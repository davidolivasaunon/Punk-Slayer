#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// MARCADOR DE IMPACTO  (utilidad de EDITOR)
// · Pone un Animation Event llamado "Impacto" en el frame de CONTACTO de cada clip
//   de ataque. Ese evento llama a EventoImpacto.Impacto() en el rig, y el
//   AnimadorCombate sincroniza el daño/retroceso a ese momento exacto.
// · El instante va NORMALIZADO (0..1 del clip). Ajusta los valores de abajo con
//   vídeos hasta clavar el frame del puñetazo/garra de cada personaje.
//
// Menú: «Punk Slayer ▸ Marcar frame de Impacto en ataques».
// ─────────────────────────────────────────────────────────────────────────────
public static class MarcadorImpacto
{
    // (FBX del ataque, instante de contacto normalizado 0..1)
    private static readonly (string fbx, float t)[] ATAQUES =
    {
        ("Assets/3D/Javilin/Cross Punch.fbx", 0.38f),
        ("Assets/3D/Robot/Mutant Punch.fbx",  0.35f),
    };

    [MenuItem("Punk Slayer/Marcar frame de Impacto en ataques")]
    public static void Marcar()
    {
        foreach ((string fbx, float t) in ATAQUES) SetImpacto(fbx, t);
        AssetDatabase.Refresh();
        Debug.Log("[MarcadorImpacto] ✔ Evento 'Impacto' colocado en los clips de ataque.\n" +
                  "Recuerda añadir el componente EventoImpacto al GameObject del Animator de cada personaje.");
    }

    private static void SetImpacto(string fbx, float tNorm)
    {
        ModelImporter imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (imp == null) { Debug.LogError($"[MarcadorImpacto] No encuentro el modelo: {fbx}"); return; }

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(fbx);
        float dur = (clip != null && clip.length > 0f) ? clip.length : 1f;
        float tiempo = dur * Mathf.Clamp01(tNorm);

        ModelImporterClipAnimation[] clips = imp.clipAnimations;
        if (clips == null || clips.Length == 0) clips = imp.defaultClipAnimations;
        if (clips == null || clips.Length == 0)
        {
            Debug.LogWarning($"[MarcadorImpacto] {fbx} no tiene clips de animación.");
            return;
        }

        foreach (ModelImporterClipAnimation ca in clips)
            ca.events = new[] { new AnimationEvent { functionName = "Impacto", time = tiempo } };

        imp.clipAnimations = clips;
        EditorUtility.SetDirty(imp);
        imp.SaveAndReimport();
        Debug.Log($"[MarcadorImpacto] {fbx} → 'Impacto' en {tiempo:0.000}s ({tNorm:P0} del clip).");
    }
}
#endif
