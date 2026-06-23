#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// CONSTRUCTOR DE ANIMACIONES DEL MONSTRUO  (utilidad de EDITOR)
//
// Crea por codigo las animaciones de huesos 2D del monstruo y cablea su Animator.
// IMPORTANTE: el binding correcto para rotar un hueso es "localEulerAnglesRaw.z"
// (el que mueve de verdad). "localEulerAngles.z" va a una curva secundaria que NO
// deforma; por eso un primer intento puede "no pillar".
//
// Poses de REPOSO (localEulerAngles.z) leidas del rig MonstruoRigged:
//   bone_13 (torso)            =   5      bone_18 (pata tras. sup)  = -155
//   bone_14 (brazo/garra sup)  = 175      bone_19 (pata tras. med)  = -32.6
//   bone_15 (garra inf)        = -45.7    bone_20 (pata tras. pie)  = -67.8
//   bone_21 (miembro lateral)  = -3.24    bone_30 (punta garra)     =  56.6
//
// Menus (Punk Slayer):
//   · "Monstruo - Crear Recibir + Morir"  → crea ambos clips + estados + transiciones.
//   · "Monstruo - Arreglar Animator"      → solo triggers y transiciones (idempotente).
//   · "Monstruo - Regenerar Atacar"       → SOBRESCRIBE el Atacar (usar con cuidado).
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorAnimacionMonstruo
{
    private const string CARPETA        = "Assets/UI/PruebasMazmorra/";
    private const string RUTA_CONTROLLER = CARPETA + "MonstruoAnimator.controller";
    private const string RUTA_RECIBIR    = CARPETA + "Recibir.anim";
    private const string RUTA_MORIR      = CARPETA + "Morir.anim";
    private const string RUTA_ATACAR     = CARPETA + "Atacar.anim";

    // Atributo que SI mueve el hueso (rotacion local en Z).
    private const string ROT_Z = "localEulerAnglesRaw.z";
    private const string ROT_X = "localEulerAnglesRaw.x";
    private const string ROT_Y = "localEulerAnglesRaw.y";

    // ════════════════════════════════════════════════════════════════════════
    // MENU PRINCIPAL: Recibir + Morir
    // ════════════════════════════════════════════════════════════════════════
    [MenuItem("Punk Slayer/Monstruo - Crear Recibir + Morir")]
    public static void CrearRecibirYMorir()
    {
        AnimationClip recibir = CrearClipRecibir();
        AnimationClip morir   = CrearClipMorir();

        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(RUTA_CONTROLLER);
        if (ctrl == null) { Debug.LogError($"[AnimMonstruo] No encuentro '{RUTA_CONTROLLER}'."); return; }

        AsegurarTriggers(ctrl);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = BuscarEstado(sm, "Idle");

        // Estados (los crea si faltan) y les asigna su clip.
        AnimatorState estRecibir = AsegurarEstado(sm, "Recibir", recibir);
        AnimatorState estMorir   = AsegurarEstado(sm, "Morir",   morir);

        // Transiciones desde AnyState con su trigger (disparo instantaneo).
        AsegurarAnyState(sm, estRecibir, "Recibir");
        AsegurarAnyState(sm, estMorir,   "Morir");
        // Recibir vuelve a Idle al acabar; Morir se queda (sin salida).
        if (idle != null) AsegurarTransicionExitTime(estRecibir, idle);

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AnimMonstruo] ✔ Recibir y Morir creados y cableados. Play + Probar pelea.\n" +
                  "Si la caida de 'Morir' dobla el cuerpo hacia el lado raro, avisa y le cambio el signo.");
    }

    // ════════════════════════════════════════════════════════════════════════
    // RECIBIR: flinch corto (~0.22s). Golpe llega de la IZQUIERDA (heroe).
    // El torso da un latigazo atras, la garra flota y vuelve. Sin loop.
    // ════════════════════════════════════════════════════════════════════════
    private static AnimationClip CrearClipRecibir()
    {
        AnimationClip clip = CargarOCrear(RUTA_RECIBIR);
        clip.ClearCurves();
        clip.frameRate = 60;

        float[] t = { 0f, 0.05f, 0.12f, 0.22f };
        Rot(clip, "bone_12/bone_13",                t, new[] {    5f,   24f,   -3f,    5f }); // torso recula
        Rot(clip, "bone_12/bone_13/bone_14",        t, new[] {  175f,  156f,  184f,  175f }); // brazo flota
        Rot(clip, "bone_12/bone_13/bone_14/bone_15",t, new[] {  -45.7f,-66f,  -36f, -45.7f }); // garra latiguea
        Rot(clip, "bone_12/bone_13/bone_18",        t, new[] { -155f, -144f, -160f, -155f }); // pata frena
        Rot(clip, "bone_12/bone_13/bone_14/bone_15/bone_30",
                                                    t, new[] {  56.6f, 38f,   64f,  56.6f }); // punta garra

        Ajustes(clip, loop: false, stopTime: 0.22f);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    // ════════════════════════════════════════════════════════════════════════
    // MORIR: DERRIBO de cuerpo entero (tipo "tronco"). En vez de doblar
    // articulaciones (que se ve en espiral), rotamos el HUESO RAIZ (bone_12) ~90°
    // para tumbar toda la figura en el suelo, con peso (anticipa → cae acelerando
    // → rebote/asentamiento). El cadaver SE QUEDA tumbado (sin desvanecido).
    //
    // bone_12 en REPOSO = 93.25°. Para que caiga al lado contrario, cambia el signo
    // de CAIDA (p. ej. -88 en vez de +88) y vuelve a lanzar el menu.
    // ════════════════════════════════════════════════════════════════════════
    private static AnimationClip CrearClipMorir()
    {
        AnimationClip clip = CargarOCrear(RUTA_MORIR);
        clip.ClearCurves();
        clip.frameRate = 60;

        const float REPOSO_RAIZ = 93.25f;  // rotacion local Z de bone_12 en reposo
        const float CAIDA       = 88f;     // grados que se tumba (signo = lado de caida)
        float suelo  = REPOSO_RAIZ + CAIDA;          // pose final tumbado
        float pico   = REPOSO_RAIZ + CAIDA + 6f;     // pequeno sobrepaso (golpe contra el suelo)
        float previo = REPOSO_RAIZ - 7f;             // anticipacion: se yergue un pelin antes de caer

        // DERRIBO: toda la figura gira como un bloque alrededor de la cadera.
        // Espaciado de keys = aceleracion (apenas se mueve al principio, cae de golpe).
        float[] t = { 0f, 0.16f, 0.42f, 0.56f, 0.68f };
        Rot(clip, "bone_12", t, new[] { REPOSO_RAIZ, previo, REPOSO_RAIZ + 40f, pico, suelo });

        // Toque de vida (sutil, NO crea espiral): cabeza/garra ceden al golpear el suelo.
        float[] ts = { 0f, 0.42f, 0.68f };
        Rot(clip, "bone_12/bone_13",                 ts, new[] {   5f,   2f, -14f }); // torso afloja al caer
        Rot(clip, "bone_12/bone_13/bone_14",         ts, new[] { 175f, 172f, 160f }); // brazo cuelga
        Rot(clip, "bone_12/bone_13/bone_14/bone_15", ts, new[] { -45.7f,-40f, -26f }); // garra sin vida

        // Sin desvanecido: el cadaver permanece tumbado en el suelo.
        Ajustes(clip, loop: false, stopTime: 1.20f);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    // ════════════════════════════════════════════════════════════════════════
    // MENU: solo arreglar Animator (triggers + transiciones), idempotente.
    // ════════════════════════════════════════════════════════════════════════
    [MenuItem("Punk Slayer/Monstruo - Arreglar Animator")]
    public static void ArreglarAnimator()
    {
        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(RUTA_CONTROLLER);
        if (ctrl == null) { Debug.LogError($"[AnimMonstruo] No encuentro '{RUTA_CONTROLLER}'."); return; }

        AsegurarTriggers(ctrl);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idle    = BuscarEstado(sm, "Idle");
        AnimatorState atacar  = BuscarEstado(sm, "Atacar");
        AnimatorState recibir = BuscarEstado(sm, "Recibir");
        AnimatorState morir   = BuscarEstado(sm, "Morir");

        if (atacar  != null) { AsegurarAnyState(sm, atacar,  "Atacar");  if (idle != null) AsegurarTransicionExitTime(atacar,  idle); }
        if (recibir != null) { AsegurarAnyState(sm, recibir, "Recibir"); if (idle != null) AsegurarTransicionExitTime(recibir, idle); }
        if (morir   != null) AsegurarAnyState(sm, morir, "Morir");

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        Debug.Log("[AnimMonstruo] ✔ Animator revisado (triggers + transiciones).");
    }

    // ════════════════════════════════════════════════════════════════════════
    // MENU: regenerar Atacar (SOBRESCRIBE el clip). Binding correcto.
    // ════════════════════════════════════════════════════════════════════════
    [MenuItem("Punk Slayer/Monstruo - Regenerar Atacar (sobrescribe)")]
    public static void RegenerarAtacar()
    {
        if (!EditorUtility.DisplayDialog("Regenerar Atacar",
            "Esto SOBRESCRIBE el clip Atacar del monstruo con una version por codigo. " +
            "Perderas los retoques manuales. ¿Seguir?", "Sobrescribir", "Cancelar")) return;

        AnimationClip clip = CargarOCrear(RUTA_ATACAR);
        clip.ClearCurves();
        clip.frameRate = 60;

        // Impacto a ~0.18s para cuadrar con AnimadorCombate.
        float[] t = { 0f, 0.06f, 0.18f, 0.23f, 0.40f };
        Rot(clip, "bone_12/bone_13",                 t, new[] {   5f,  -12f,  22f,  20f,   5f });
        Rot(clip, "bone_12/bone_13/bone_14",         t, new[] { 175f,  200f, 105f, 100f, 175f });
        Rot(clip, "bone_12/bone_13/bone_14/bone_15", t, new[] { -45.7f,-25f, -75f, -78f,-45.7f });
        Rot(clip, "bone_12/bone_13/bone_18",         t, new[] {-155f, -135f,-185f,-188f,-155f });

        Ajustes(clip, loop: false, stopTime: 0.40f);
        EditorUtility.SetDirty(clip);

        ArreglarAnimator();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AnimMonstruo] ✔ Atacar regenerado con binding correcto.");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // HELPERS de curvas
    // ─────────────────────────────────────────────────────────────────────────

    // Curva de rotacion en Z (con X e Y constantes a 0: los huesos solo giran en Z).
    private static void Rot(AnimationClip clip, string path, float[] tiempos, float[] grados)
    {
        Keyframe[] keys = new Keyframe[tiempos.Length];
        for (int i = 0; i < tiempos.Length; i++) keys[i] = new Keyframe(tiempos[i], grados[i]);
        AnimationCurve cz = new AnimationCurve(keys);
        for (int i = 0; i < cz.keys.Length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(cz, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(cz, i, AnimationUtility.TangentMode.ClampedAuto);
        }
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), ROT_Z), cz);

        float tIni = tiempos[0], tFin = tiempos[tiempos.Length - 1];
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), ROT_X),
                                        AnimationCurve.Constant(tIni, tFin, 0f));
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), ROT_Y),
                                        AnimationCurve.Constant(tIni, tFin, 0f));
    }

    // Curva de alfa del SpriteRenderer (para el desvanecido de muerte).
    private static void Alpha(AnimationClip clip, float[] tiempos, float[] valores)
    {
        Keyframe[] keys = new Keyframe[tiempos.Length];
        for (int i = 0; i < tiempos.Length; i++) keys[i] = new Keyframe(tiempos[i], valores[i]);
        AnimationCurve c = new AnimationCurve(keys);
        for (int i = 0; i < c.keys.Length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto);
        }
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(SpriteRenderer), "m_Color.a"), c);
    }

    private static void Ajustes(AnimationClip clip, bool loop, float stopTime)
    {
        AnimationClipSettings cfg = AnimationUtility.GetAnimationClipSettings(clip);
        cfg.loopTime = loop;
        cfg.startTime = 0f;
        cfg.stopTime = stopTime;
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

    // ─────────────────────────────────────────────────────────────────────────
    // HELPERS de Animator
    // ─────────────────────────────────────────────────────────────────────────

    private static void AsegurarTriggers(AnimatorController ctrl)
    {
        foreach (string n in new[] { "Atacar", "Recibir", "Morir" })
            if (!ctrl.parameters.Any(p => p.name == n))
                ctrl.AddParameter(n, AnimatorControllerParameterType.Trigger);
    }

    private static AnimatorState BuscarEstado(AnimatorStateMachine sm, string nombre)
    {
        foreach (var cs in sm.states) if (cs.state.name == nombre) return cs.state;
        return null;
    }

    private static AnimatorState AsegurarEstado(AnimatorStateMachine sm, string nombre, AnimationClip clip)
    {
        AnimatorState s = BuscarEstado(sm, nombre);
        if (s == null) s = sm.AddState(nombre);
        s.motion = clip;
        s.writeDefaultValues = true; // restaura huesos/alfa no animados al salir del estado
        return s;
    }

    private static void AsegurarAnyState(AnimatorStateMachine sm, AnimatorState destino, string trigger)
    {
        if (sm.anyStateTransitions.Any(tr => tr.destinationState == destino)) return;
        AnimatorStateTransition t = sm.AddAnyStateTransition(destino);
        t.hasExitTime = false;
        t.duration = 0.02f;
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0f, trigger);
    }

    private static void AsegurarTransicionExitTime(AnimatorState origen, AnimatorState destino)
    {
        if (origen.transitions.Any(tr => tr.destinationState == destino)) return;
        AnimatorStateTransition t = origen.AddTransition(destino);
        t.hasExitTime = true;
        t.exitTime = 1f;
        t.duration = 0.05f;
    }
}
#endif
