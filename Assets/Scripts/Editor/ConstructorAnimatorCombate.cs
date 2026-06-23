#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
// CONSTRUCTOR DE ANIMATOR DE COMBATE  (utilidad de EDITOR)
// · Crea un AnimatorController con los estados Idle/Atacar/Recibir/Morir, los 3
//   triggers (Atacar/Recibir/Morir) y las transiciones ya cableadas, MÁS cuatro
//   clips .anim vacíos listos para que solo abras y pongas keyframes.
// · Lo construye con la API de Unity (UnityEditor.Animations), no escribiendo YAML
//   a mano: sale bien formado.
// · Si tienes seleccionado el HeroeRig (o cualquier objeto con Animator), le asigna
//   el controller automáticamente.
//
// Uso: selecciona tu HeroeRig y menú
//      «Punk Slayer ▸ Crear Animator de combate (Idle·Atacar·Recibir·Morir)».
//
// Triggers/contrato: coinciden con AnimadorCombate (Atacar al iniciar el golpe,
// Recibir/Morir en el objetivo al impactar). Anima SIEMPRE las piezas hijas.
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorAnimatorCombate
{
    private const string MENU = "Punk Slayer/Crear Animator de combate (Idle·Atacar·Recibir·Morir)";
    private const string CARPETA = "Assets/Animacion/Heroe";

    [MenuItem(MENU)]
    public static void Crear()
    {
        AsegurarCarpeta(CARPETA);

        // Controller con su capa y máquina de estados por defecto.
        string rutaCtrl = AssetDatabase.GenerateUniqueAssetPath(CARPETA + "/HeroeCombate.controller");
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(rutaCtrl);

        // Triggers (mismos nombres que espera el AnimadorCombate).
        ctrl.AddParameter("Atacar", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Recibir", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Morir", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        // Clips vacíos (los rellenas tú con keyframes). Idle en bucle.
        AnimationClip clipIdle    = CrearClip("Idle", true);
        AnimationClip clipAtacar  = CrearClip("Atacar", false);
        AnimationClip clipRecibir = CrearClip("Recibir", false);
        AnimationClip clipMorir   = CrearClip("Morir", false);

        // Estados.
        AnimatorState stIdle    = sm.AddState("Idle");    stIdle.motion = clipIdle;
        AnimatorState stAtacar  = sm.AddState("Atacar");  stAtacar.motion = clipAtacar;
        AnimatorState stRecibir = sm.AddState("Recibir"); stRecibir.motion = clipRecibir;
        AnimatorState stMorir   = sm.AddState("Morir");   stMorir.motion = clipMorir;
        sm.defaultState = stIdle;

        // Disparo INMEDIATO desde cualquier estado (sin exit time).
        DesdeAnyState(sm, stAtacar, "Atacar");
        DesdeAnyState(sm, stRecibir, "Recibir");
        DesdeAnyState(sm, stMorir, "Morir");

        // Vuelta automática a Idle al terminar (Morir se queda).
        AVolverIdle(stAtacar, stIdle);
        AVolverIdle(stRecibir, stIdle);

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();

        // Si hay un Animator seleccionado, le enchufamos el controller.
        string asignadoA = "(ningún Animator seleccionado: asígnalo a mano)";
        if (Selection.activeGameObject != null)
        {
            Animator anim = Selection.activeGameObject.GetComponent<Animator>();
            if (anim != null)
            {
                Undo.RecordObject(anim, "Asignar Animator de combate");
                anim.runtimeAnimatorController = ctrl;
                EditorUtility.SetDirty(anim);
                EditorSceneManager.MarkSceneDirty(anim.gameObject.scene);
                asignadoA = "asignado a '" + anim.gameObject.name + "'";
            }
        }

        EditorGUIUtility.PingObject(ctrl);
        Debug.Log("[ConstructorAnimatorCombate] ✔ Controller creado en " + rutaCtrl + " — " + asignadoA + ".\n" +
                  "Abre Window ▸ Animation ▸ Animation, selecciona el HeroeRig y rellena los clips:\n" +
                  "· Idle: respiración sutil en bucle.\n" +
                  "· Atacar (~0.3-0.4s): gira el brazo que pega; el CONTACTO ~0.18s.\n" +
                  "· Recibir (~0.2s): encogerse al recibir.\n" +
                  "· Morir (~0.5s): desplomarse.\n" +
                  "Anima SIEMPRE las piezas hijas (Brazo/Pierna/Torso…), nunca la raíz HeroeRig.");
    }

    // Crea un AnimationClip vacío como asset (con loopTime si procede).
    private static AnimationClip CrearClip(string nombre, bool loop)
    {
        AnimationClip clip = new AnimationClip { name = nombre };
        AnimationClipSettings ajustes = AnimationUtility.GetAnimationClipSettings(clip);
        ajustes.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, ajustes);

        string ruta = AssetDatabase.GenerateUniqueAssetPath(CARPETA + "/" + nombre + ".anim");
        AssetDatabase.CreateAsset(clip, ruta);
        return clip;
    }

    // Transición AnyState → destino, disparada por un trigger, al instante.
    private static void DesdeAnyState(AnimatorStateMachine sm, AnimatorState destino, string trigger)
    {
        AnimatorStateTransition t = sm.AddAnyStateTransition(destino);
        t.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        t.hasExitTime = false;
        t.duration = 0.03f;
        t.canTransitionToSelf = true; // un nuevo golpe reinicia la animación
    }

    // Transición estado → Idle automática al terminar el clip.
    private static void AVolverIdle(AnimatorState desde, AnimatorState idle)
    {
        AnimatorStateTransition t = desde.AddTransition(idle);
        t.hasExitTime = true;
        t.exitTime = 0.9f;
        t.duration = 0.05f;
    }

    // Crea recursivamente la carpeta de assets si no existe.
    private static void AsegurarCarpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        string padre = Path.GetDirectoryName(ruta).Replace("\\", "/");
        string nombre = Path.GetFileName(ruta);
        if (!AssetDatabase.IsValidFolder(padre)) AsegurarCarpeta(padre);
        AssetDatabase.CreateFolder(padre, nombre);
    }
}
#endif
