#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// CONSTRUCTOR DE ANIMACIONES DEL HÉROE (Javilin · Ruta B · huesos 2D)
//
// Crea los 4 clips (Idle/Atacar/Recibir/Morir) y un Animator Controller con sus
// estados, triggers y transiciones. Binding correcto: "localEulerAnglesRaw.z".
//
// Mapa de huesos del rig de Javilin (5 cadenas independientes):
//   Columna  bone_1 (reposo 91.6)  → Cabeza bone_10 (0)
//   Brazo R  bone_6 (-81.1)        → antebrazo bone_7 (4.81)
//   Brazo L  bone_8 (-105.16)      → antebrazo bone_9 (9.48)
//   Pierna R bone_4 (-85.06)       → espinilla bone_5 (-2.13)
//   Pierna L bone_2 (-103.4)       → espinilla bone_3 (7.31)
//
// El brazo del PUÑETAZO es bone_6. Si tras el Flip X pega hacia atrás (lejos del
// monstruo), cambia BRAZO_GOLPE por "bone_8"/"bone_8/bone_9" y relanza el menú.
//
// Menú: «Punk Slayer ▸ Heroe - Crear animaciones de huesos».
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorAnimacionHeroe
{
    private const string CARPETA    = "Assets/UI/Heroes/Javilin/Animaciones/";
    private const string CONTROLLER = CARPETA + "HeroeHuesos.controller";

    private const string ROT_Z = "localEulerAnglesRaw.z";
    private const string ROT_X = "localEulerAnglesRaw.x";
    private const string ROT_Y = "localEulerAnglesRaw.y";

    // Rutas de hueso (relativas al GameObject del rig = Animator).
    private const string ESPINA  = "bone_1";
    private const string CABEZA  = "bone_1/bone_10";
    private const string BRAZO_GOLPE     = "bone_6";        // brazo del puñetazo (cámbialo a bone_8 si pega al revés)
    private const string BRAZO_GOLPE_INF = "bone_6/bone_7";
    private const string BRAZO_GUARDIA     = "bone_8";      // brazo de guardia / contrapeso
    private const string BRAZO_GUARDIA_INF = "bone_8/bone_9";
    private const string PIERNA_L = "bone_2";
    private const string PIERNA_L_INF = "bone_2/bone_3";
    private const string PIERNA_R = "bone_4";
    private const string PIERNA_R_INF = "bone_4/bone_5";

    [MenuItem("Punk Slayer/Heroe - Crear animaciones de huesos")]
    public static void CrearTodo()
    {
        if (!AssetDatabase.IsValidFolder(CARPETA.TrimEnd('/')))
            AssetDatabase.CreateFolder("Assets/UI/Heroes/Javilin", "Animaciones");

        AnimationClip idle    = ClipIdle();
        AnimationClip atacar  = ClipAtacar();
        AnimationClip recibir = ClipRecibir();
        AnimationClip morir   = ClipMorir();

        // Controller con estados + triggers + transiciones.
        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER);
        if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(CONTROLLER);

        foreach (string p in new[] { "Atacar", "Recibir", "Morir" })
            if (!ctrl.parameters.Any(x => x.name == p))
                ctrl.AddParameter(p, AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState eIdle    = Estado(sm, "Idle",    idle);
        AnimatorState eAtacar  = Estado(sm, "Atacar",  atacar);
        AnimatorState eRecibir = Estado(sm, "Recibir", recibir);
        AnimatorState eMorir   = Estado(sm, "Morir",   morir);
        sm.defaultState = eIdle;

        AnyState(sm, eAtacar,  "Atacar");
        AnyState(sm, eRecibir, "Recibir");
        AnyState(sm, eMorir,   "Morir");
        VolverAIdle(eAtacar,  eIdle);
        VolverAIdle(eRecibir, eIdle);
        // Morir no vuelve (se queda en el suelo).

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AnimHeroe] ✔ Clips + HeroeHuesos.controller creados en " + CARPETA + "\n" +
                  "Asigna 'HeroeHuesos' al Animator del Javilin riggeado y en el AnimadorCombate " +
                  "pon 'Heroe Rect' = HeroeRig (RawImage) y 'Heroe Animator' = ese Animator.");
    }

    // ─── IDLE: respiración sutil en bucle (1.2 s) ────────────────────────────
    private static AnimationClip ClipIdle()
    {
        AnimationClip c = CargarOCrear(CARPETA + "Idle.anim");
        c.ClearCurves(); c.frameRate = 60;
        float[] t = { 0f, 0.6f, 1.2f };
        Rot(c, ESPINA, t, new[] { 91.6f, 90.0f, 91.6f });
        Rot(c, CABEZA, t, new[] {  0f,    2.5f,  0f });
        Rot(c, BRAZO_GOLPE,   t, new[] { -81.1f,  -78.5f, -81.1f });
        Rot(c, BRAZO_GUARDIA, t, new[] { -105.16f,-107.5f,-105.16f });
        Ajustes(c, loop: true, stopTime: 1.2f);
        EditorUtility.SetDirty(c); return c;
    }

    // ─── ATACAR: GANCHO ASCENDENTE (uppercut). El puño sube desde abajo y el
    // torso se lanza con fuerza hacia el monstruo. Impacto ~0.18 s. Sin loop. ──
    private static AnimationClip ClipAtacar()
    {
        AnimationClip c = CargarOCrear(CARPETA + "Atacar.anim");
        c.ClearCurves(); c.frameRate = 60;
        float[] t = { 0f, 0.06f, 0.18f, 0.23f, 0.40f };
        Rot(c, ESPINA,           t, new[] {  91.6f,  98f,   76f,   79f,   91.6f }); // coila atrás → se echa HACIA EL ENEMIGO
        Rot(c, BRAZO_GOLPE,      t, new[] { -81.1f, -102f, -16f,  -20f,  -81.1f }); // cocea atrás → lanza el brazo al frente
        Rot(c, BRAZO_GOLPE_INF,  t, new[] {  4.81f,  30f,   -8f,   -6f,   4.81f }); // antebrazo SE ESTIRA (jab), no se curva
        Rot(c, BRAZO_GUARDIA,    t, new[] {-105.16f,-100f,-112f, -110f, -105.16f }); // brazo contrario en guardia
        Rot(c, CABEZA,           t, new[] {  0f,     5f,   -7f,   -5f,    0f });
        Ajustes(c, loop: false, stopTime: 0.40f);
        EditorUtility.SetDirty(c); return c;
    }

    // ─── RECIBIR: flinch corto (0.22 s). Golpe llega de la derecha ───────────
    private static AnimationClip ClipRecibir()
    {
        AnimationClip c = CargarOCrear(CARPETA + "Recibir.anim");
        c.ClearCurves(); c.frameRate = 60;
        float[] t = { 0f, 0.05f, 0.12f, 0.22f };
        Rot(c, ESPINA, t, new[] {  91.6f,  99f,   87f,   91.6f });
        Rot(c, CABEZA, t, new[] {  0f,     9f,   -4f,    0f });
        Rot(c, BRAZO_GOLPE,   t, new[] { -81.1f, -70f,  -86f,  -81.1f });
        Rot(c, BRAZO_GUARDIA, t, new[] {-105.16f,-95f, -111f, -105.16f });
        Ajustes(c, loop: false, stopTime: 0.22f);
        EditorUtility.SetDirty(c); return c;
    }

    // ─── MORIR: desplome/crumple. Se dobla, rodillas ceden, ovillo en el suelo.
    // Se queda (sin desvanecido). stopTime 1.3 s (el resto es "cadáver quieto").
    private static AnimationClip ClipMorir()
    {
        AnimationClip c = CargarOCrear(CARPETA + "Morir.anim");
        c.ClearCurves(); c.frameRate = 60;
        // Desplome de rodillas: knees ceden, torso cae al frente, cabeza y brazos
        // cuelgan. Magnitudes contenidas para que NO haga el "puente" hacia atrás.
        float[] t = { 0f, 0.15f, 0.50f, 0.85f };
        Rot(c, ESPINA, t, new[] {  91.6f,  96f,   70f,   58f });  // torso se dobla HACIA DELANTE (decrece = al frente)
        Rot(c, CABEZA, t, new[] {  0f,    -3f,   18f,   32f });   // cabeza cuelga
        Rot(c, BRAZO_GOLPE,      t, new[] { -81.1f, -80f, -70f, -62f });  // brazos cuelgan sin vida
        Rot(c, BRAZO_GOLPE_INF,  t, new[] {  4.81f,  5f,   22f,  38f });
        Rot(c, BRAZO_GUARDIA,    t, new[] {-105.16f,-104f,-116f,-126f });
        Rot(c, BRAZO_GUARDIA_INF,t, new[] {  9.48f,  10f,  30f,  50f });
        Rot(c, PIERNA_L,     t, new[] {-103.4f,-103f,-120f,-130f });  // rodilla izquierda se dobla
        Rot(c, PIERNA_L_INF, t, new[] {  7.31f,  8f,   45f,  65f });
        Rot(c, PIERNA_R,     t, new[] { -85.06f,-85f, -68f, -58f });  // rodilla derecha se dobla
        Rot(c, PIERNA_R_INF, t, new[] {  -2.13f,-2f,  -40f, -60f });
        Ajustes(c, loop: false, stopTime: 1.40f);
        EditorUtility.SetDirty(c); return c;
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private static void Rot(AnimationClip clip, string path, float[] t, float[] z)
    {
        Keyframe[] keys = new Keyframe[t.Length];
        for (int i = 0; i < t.Length; i++) keys[i] = new Keyframe(t[i], z[i]);
        AnimationCurve cz = new AnimationCurve(keys);
        for (int i = 0; i < cz.keys.Length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(cz, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(cz, i, AnimationUtility.TangentMode.ClampedAuto);
        }
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), ROT_Z), cz);
        float a = t[0], b = t[t.Length - 1];
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), ROT_X), AnimationCurve.Constant(a, b, 0f));
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), ROT_Y), AnimationCurve.Constant(a, b, 0f));
    }

    private static void Ajustes(AnimationClip clip, bool loop, float stopTime)
    {
        AnimationClipSettings cfg = AnimationUtility.GetAnimationClipSettings(clip);
        cfg.loopTime = loop; cfg.startTime = 0f; cfg.stopTime = stopTime;
        AnimationUtility.SetAnimationClipSettings(clip, cfg);
    }

    private static AnimationClip CargarOCrear(string ruta)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);
        if (clip == null)
        {
            clip = new AnimationClip { name = System.IO.Path.GetFileNameWithoutExtension(ruta) };
            AssetDatabase.CreateAsset(clip, ruta);
        }
        return clip;
    }

    private static AnimatorState Estado(AnimatorStateMachine sm, string nombre, AnimationClip clip)
    {
        AnimatorState s = sm.states.FirstOrDefault(x => x.state.name == nombre).state;
        if (s == null) s = sm.AddState(nombre);
        s.motion = clip;
        s.writeDefaultValues = true; // restaura huesos no animados a su reposo
        return s;
    }

    private static void AnyState(AnimatorStateMachine sm, AnimatorState destino, string trigger)
    {
        if (sm.anyStateTransitions.Any(tr => tr.destinationState == destino)) return;
        AnimatorStateTransition t = sm.AddAnyStateTransition(destino);
        t.hasExitTime = false; t.duration = 0.02f; t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0f, trigger);
    }

    private static void VolverAIdle(AnimatorState origen, AnimatorState idle)
    {
        if (origen.transitions.Any(tr => tr.destinationState == idle)) return;
        AnimatorStateTransition t = origen.AddTransition(idle);
        t.hasExitTime = true; t.exitTime = 1f; t.duration = 0.05f;
    }
}
#endif
