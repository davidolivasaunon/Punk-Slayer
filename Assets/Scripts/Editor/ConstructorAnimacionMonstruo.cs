#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// CONSTRUCTOR DE ANIMACIÓN DEL MONSTRUO  (utilidad de EDITOR)
// · Arregla el Animator Controller del monstruo: añade los 3 trigger params
//   (Atacar/Recibir/Morir) y las transiciones que faltaban.
// · Regenera el clip "Atacar" con 4 huesos, timing correcto (impacto ~0.18 s)
//   y keyframes con anticipación → golpe → hitstop → recuperación.
//
// Uso: menú «Punk Slayer ▸ Arreglar Animator + Atacar del monstruo».
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorAnimacionMonstruo
{
    private const string MENU = "Punk Slayer/Arreglar Animator + Atacar del monstruo";
    private const string RUTA_CONTROLLER = "Assets/UI/PruebasMazmorra/MonstruoAnimator.controller";
    private const string RUTA_CLIP_ATACAR = "Assets/UI/PruebasMazmorra/Atacar.anim";

    // Timing sincronizado con AnimadorCombate.cs
    private const float T_REPOSO     = 0.00f;
    private const float T_ANTICIPA   = 0.06f; // DURACION_ANTICIPACION
    private const float T_IMPACTO    = 0.18f; // ANTICIPACION + EMBESTIDA
    private const float T_HITSTOP    = 0.23f; // + DURACION_HITSTOP
    private const float T_RECOVERY   = 0.40f; // vuelta completa

    [MenuItem(MENU)]
    public static void ArreglarTodo()
    {
        ArreglarController();
        RegenerarClipAtacar();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ConstructorAnimacionMonstruo] ✔ Controller y clip Atacar actualizados. " +
                  "Pulsa Play y prueba la pelea.");
    }

    // ─── 1. Añadir triggers y transiciones al controller ─────────────────────
    private static void ArreglarController()
    {
        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(RUTA_CONTROLLER);
        if (ctrl == null) { Debug.LogError($"[ConstructorAnimacionMonstruo] No encuentro '{RUTA_CONTROLLER}'."); return; }

        // Parámetros trigger (solo añade los que falten).
        AnadirTriggerSiFalta(ctrl, "Atacar");
        AnadirTriggerSiFalta(ctrl, "Recibir");
        AnadirTriggerSiFalta(ctrl, "Morir");

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        // Estados existentes.
        AnimatorState estadoIdle    = BuscarEstado(sm, "Idle");
        AnimatorState estadoAtacar  = BuscarEstado(sm, "Atacar");
        AnimatorState estadoRecibir = BuscarEstado(sm, "Recibir");
        AnimatorState estadoMorir   = BuscarEstado(sm, "Morir");

        if (estadoIdle == null)   { Debug.LogWarning("[ConstructorAnimacionMonstruo] No hay estado 'Idle' en el controller."); return; }
        if (estadoAtacar == null) { Debug.LogWarning("[ConstructorAnimacionMonstruo] No hay estado 'Atacar' en el controller."); return; }

        // AnyState → Atacar (si no existe ya).
        if (!ExisteTransicionDesdeAnyState(sm, estadoAtacar))
        {
            AnimatorStateTransition t = sm.AddAnyStateTransition(estadoAtacar);
            t.hasExitTime = false;
            t.duration = 0.02f;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0f, "Atacar");
        }

        // Atacar → Idle (vuelta automática al acabar el clip).
        AnadirTransicionConExitTime(estadoAtacar, estadoIdle);

        // AnyState → Recibir (si existe el estado).
        if (estadoRecibir != null && !ExisteTransicionDesdeAnyState(sm, estadoRecibir))
        {
            AnimatorStateTransition t = sm.AddAnyStateTransition(estadoRecibir);
            t.hasExitTime = false;
            t.duration = 0.02f;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0f, "Recibir");
        }
        if (estadoRecibir != null) AnadirTransicionConExitTime(estadoRecibir, estadoIdle);

        // AnyState → Morir (sin retorno).
        if (estadoMorir != null && !ExisteTransicionDesdeAnyState(sm, estadoMorir))
        {
            AnimatorStateTransition t = sm.AddAnyStateTransition(estadoMorir);
            t.hasExitTime = false;
            t.duration = 0.02f;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0f, "Morir");
        }

        EditorUtility.SetDirty(ctrl);
    }

    // ─── 2. Regenerar clip Atacar con 4 huesos y timing correcto ─────────────
    // Pose de reposo calculada de las rotaciones quaternion del rig del monstruo
    // (MonstruoRigged.png): bone_12/bone_13/bone_14 ≈ 175°, bone_18 ≈ -155°, etc.
    private static void RegenerarClipAtacar()
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(RUTA_CLIP_ATACAR);
        if (clip == null) { Debug.LogError($"[ConstructorAnimacionMonstruo] No encuentro '{RUTA_CLIP_ATACAR}'."); return; }

        Undo.RecordObject(clip, "Regenerar clip Atacar monstruo");
        clip.ClearCurves();

        // Torso (bone_13, hijo directo de bone_12).
        // Reposo ≈ 5°. Se inclina atrás en anticipa, lanza en impacto.
        AnadirCurvaRotacion(clip, "bone_12/bone_13",
            new[] { T_REPOSO, T_ANTICIPA, T_IMPACTO, T_HITSTOP, T_RECOVERY },
            new[] {      5f,      -12f,       22f,       20f,        5f });

        // Brazo/garra superior (bone_14, hijo de bone_13).
        // Reposo ≈ 175°. Retrocede en anticipa, descarga en impacto, recupera.
        AnadirCurvaRotacion(clip, "bone_12/bone_13/bone_14",
            new[] { T_REPOSO, T_ANTICIPA, T_IMPACTO, T_HITSTOP, T_RECOVERY },
            new[] {    175f,      200f,      105f,      100f,      175f });

        // Antebrazo/garra inferior (bone_15, hijo de bone_14).
        // Reposo ≈ -46°. Se extiende/curva en el golpe.
        AnadirCurvaRotacion(clip, "bone_12/bone_13/bone_14/bone_15",
            new[] { T_REPOSO, T_ANTICIPA, T_IMPACTO, T_HITSTOP, T_RECOVERY },
            new[] {    -46f,      -25f,      -75f,      -78f,      -46f });

        // Pata trasera/contrapeso (bone_18, hijo de bone_13).
        // Reposo ≈ -155°. Empuja hacia atrás cuando el torso lanza.
        AnadirCurvaRotacion(clip, "bone_12/bone_13/bone_18",
            new[] { T_REPOSO, T_ANTICIPA, T_IMPACTO, T_HITSTOP, T_RECOVERY },
            new[] {   -155f,    -135f,     -185f,     -188f,     -155f });

        // Duración del clip = T_RECOVERY. Sin loop (es un disparo único).
        AnimationClipSettings cfg = AnimationUtility.GetAnimationClipSettings(clip);
        cfg.loopTime  = false;
        cfg.stopTime  = T_RECOVERY;
        AnimationUtility.SetAnimationClipSettings(clip, cfg);

        EditorUtility.SetDirty(clip);
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private static void AnadirCurvaRotacion(AnimationClip clip, string path,
                                             float[] tiempos, float[] grados)
    {
        Keyframe[] keys = new Keyframe[tiempos.Length];
        for (int i = 0; i < tiempos.Length; i++)
            keys[i] = new Keyframe(tiempos[i], grados[i]);

        // Impacto y hitstop con tangente = 0 (plana) para que "congelen" el golpe.
        int idxImpacto = System.Array.IndexOf(tiempos, T_IMPACTO);
        int idxHitstop = System.Array.IndexOf(tiempos, T_HITSTOP);
        if (idxImpacto >= 0) { keys[idxImpacto].inTangent = 0f; keys[idxImpacto].outTangent = 0f; }
        if (idxHitstop >= 0) { keys[idxHitstop].inTangent = 0f; keys[idxHitstop].outTangent = 0f; }

        AnimationCurve curva = new AnimationCurve(keys);
        // Suavizado automático en el resto de keyframes.
        for (int i = 0; i < curva.keys.Length; i++)
        {
            if (i == idxImpacto || i == idxHitstop) continue;
            AnimationUtility.SetKeyLeftTangentMode(curva, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(curva, i, AnimationUtility.TangentMode.ClampedAuto);
        }

        EditorCurveBinding binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAngles.z");
        AnimationUtility.SetEditorCurve(clip, binding, curva);
    }

    private static void AnadirTriggerSiFalta(AnimatorController ctrl, string nombre)
    {
        if (ctrl.parameters.Any(p => p.name == nombre)) return;
        ctrl.AddParameter(nombre, AnimatorControllerParameterType.Trigger);
    }

    private static AnimatorState BuscarEstado(AnimatorStateMachine sm, string nombre)
    {
        foreach (var cs in sm.states)
            if (cs.state.name == nombre) return cs.state;
        return null;
    }

    private static bool ExisteTransicionDesdeAnyState(AnimatorStateMachine sm, AnimatorState destino)
    {
        return sm.anyStateTransitions.Any(t => t.destinationState == destino);
    }

    private static void AnadirTransicionConExitTime(AnimatorState origen, AnimatorState destino)
    {
        if (origen.transitions.Any(t => t.destinationState == destino)) return;
        AnimatorStateTransition t2 = origen.AddTransition(destino);
        t2.hasExitTime = true;
        t2.exitTime = 1f;   // vuelve al acabar el clip completo
        t2.duration = 0.05f;
    }
}
#endif
