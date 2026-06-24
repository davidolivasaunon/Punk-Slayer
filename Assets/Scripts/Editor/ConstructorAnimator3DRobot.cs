#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// CONSTRUCTOR DEL ANIMATOR 3D DEL ROBOT/MONSTRUO (Mixamo)
//
// Igual que el del héroe pero para el monstruo (lado B). Crea Robot3D.controller
// con los triggers/estados que espera el AnimadorCombate (Idle/Atacar/Recibir/Morir).
// Requisitos: los 4 FBX importados con Rig = Humanoid.
// Menú: «Punk Slayer ▸ Robot 3D - Crear Animator».
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorAnimator3DRobot
{
    private const string CARPETA    = "Assets/3D/Robot/";
    private const string CONTROLLER = CARPETA + "Robot3D.controller";

    // El Idle vive dentro del FBX del personaje riggeado (Sad Idle).
    private const string FBX_IDLE    = CARPETA + "Sad Idle.fbx";
    private const string FBX_ATACAR  = CARPETA + "Mutant Punch.fbx";
    private const string FBX_RECIBIR = CARPETA + "Hit Reaction.fbx";
    private const string FBX_MORIR   = CARPETA + "Death.fbx";

    [MenuItem("Punk Slayer/Robot 3D - Crear Animator")]
    public static void Crear()
    {
        AnimationClip cIdle    = ClipDe(FBX_IDLE);
        AnimationClip cAtacar  = ClipDe(FBX_ATACAR);
        AnimationClip cRecibir = ClipDe(FBX_RECIBIR);
        AnimationClip cMorir   = ClipDe(FBX_MORIR);

        if (cIdle == null || cAtacar == null || cRecibir == null || cMorir == null)
        {
            Debug.LogError("[Robot3D] No encuentro alguno de los clips dentro de los FBX. " +
                "Revisa que existen en Assets/3D/Robot/ con esos nombres y que están importados como Humanoid.\n" +
                $"Idle={cIdle} Atacar={cAtacar} Recibir={cRecibir} Morir={cMorir}");
            return;
        }

        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER);
        if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(CONTROLLER);

        foreach (string p in new[] { "Atacar", "Recibir", "Morir" })
            if (!ctrl.parameters.Any(x => x.name == p))
                ctrl.AddParameter(p, AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState eIdle    = Estado(sm, "Idle",    cIdle);
        AnimatorState eAtacar  = Estado(sm, "Atacar",  cAtacar);
        AnimatorState eRecibir = Estado(sm, "Recibir", cRecibir);
        AnimatorState eMorir   = Estado(sm, "Morir",   cMorir);
        sm.defaultState = eIdle;

        AnyState(sm, eAtacar,  "Atacar");
        AnyState(sm, eRecibir, "Recibir");
        AnyState(sm, eMorir,   "Morir");
        VolverAIdle(eAtacar,  eIdle);
        VolverAIdle(eRecibir, eIdle);
        // Morir se queda (sin salida).

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        Debug.Log("[Robot3D] ✔ Robot3D.controller creado en " + CARPETA + "\n" +
            "Asígnalo al Animator del robot y en el AnimadorCombate pon " +
            "'Monstruo Animator' = ese Animator (y 'Monstruo Rect' = MonstruoRig).\n" +
            "Marca 'Loop Time' en el FBX 'Sad Idle' ▸ Animation para que el idle vaya en bucle.");
    }

    private static AnimationClip ClipDe(string fbxPath)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            if (o is AnimationClip c && !c.name.StartsWith("__preview"))
                return c;
        return null;
    }

    private static AnimatorState Estado(AnimatorStateMachine sm, string nombre, AnimationClip clip)
    {
        AnimatorState s = sm.states.FirstOrDefault(x => x.state.name == nombre).state;
        if (s == null) s = sm.AddState(nombre);
        s.motion = clip;
        s.writeDefaultValues = true;
        return s;
    }

    private static void AnyState(AnimatorStateMachine sm, AnimatorState destino, string trigger)
    {
        if (sm.anyStateTransitions.Any(tr => tr.destinationState == destino)) return;
        AnimatorStateTransition t = sm.AddAnyStateTransition(destino);
        t.hasExitTime = false; t.duration = 0.05f; t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0f, trigger);
    }

    private static void VolverAIdle(AnimatorState origen, AnimatorState idle)
    {
        if (origen.transitions.Any(tr => tr.destinationState == idle)) return;
        AnimatorStateTransition t = origen.AddTransition(idle);
        t.hasExitTime = true; t.exitTime = 0.9f; t.duration = 0.1f;
    }
}
#endif
