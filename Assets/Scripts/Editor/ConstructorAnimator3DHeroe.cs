#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// CONSTRUCTOR DEL ANIMATOR 3D DEL HÉROE (Mixamo)
//
// Crea un Animator Controller que usa las animaciones humanoides de los FBX de
// Mixamo, con los triggers/estados que espera el AnimadorCombate
// (Idle/Atacar/Recibir/Morir). No toca el resto del juego.
//
// Requisitos: los 4 FBX importados con Rig = Humanoid (Inspector ▸ Rig).
// Menú: «Punk Slayer ▸ Heroe 3D - Crear Animator».
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorAnimator3DHeroe
{
    private const string CARPETA    = "Assets/3D/Javilin/";
    private const string CONTROLLER = CARPETA + "Javilin3D.controller";

    // FBX → estado. El Idle vive dentro del FBX del personaje riggeado (@Idle).
    private const string FBX_IDLE    = CARPETA + "Meshy_AI_Punk_Warrior_0624005000_texture_fbx@Idle.fbx";
    private const string FBX_ATACAR  = CARPETA + "Cross Punch.fbx";
    private const string FBX_RECIBIR = CARPETA + "Hit Reaction.fbx";
    private const string FBX_MORIR   = CARPETA + "Death.fbx";

    [MenuItem("Punk Slayer/Heroe 3D - Crear Animator")]
    public static void Crear()
    {
        AnimationClip cIdle    = ClipDe(FBX_IDLE);
        AnimationClip cAtacar  = ClipDe(FBX_ATACAR);
        AnimationClip cRecibir = ClipDe(FBX_RECIBIR);
        AnimationClip cMorir   = ClipDe(FBX_MORIR);

        if (cIdle == null || cAtacar == null || cRecibir == null || cMorir == null)
        {
            Debug.LogError("[Heroe3D] No encuentro alguno de los clips dentro de los FBX. " +
                "Revisa que existen en Assets/3D/ con esos nombres y que están importados como Humanoid.\n" +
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
        Debug.Log("[Heroe3D] ✔ Heroe3D.controller creado en " + CARPETA + "\n" +
            "Asígnalo al Animator del personaje 3D y enchúfalo en el AnimadorCombate " +
            "(Heroe Rect = HeroeRigB, Heroe Animator = el del personaje 3D).\n" +
            "Recuerda marcar 'Loop Time' en el clip Idle (FBX Breathing Idle ▸ Animation) para que respire en bucle.");
    }

    // Primer AnimationClip "real" dentro del FBX (Mixamo lo llama 'mixamo.com').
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
