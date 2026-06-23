#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

// ─────────────────────────────────────────────────────────────────────────────
// CONSTRUCTOR DEL SET "Ruta B (mundo → UI)"  (utilidad de EDITOR)
// · Con un clic monta TODO el andamiaje para enseñar en el Canvas un personaje
//   riggeado con huesos 2D (que vive en el mundo):
//     1) Una CÁMARA ortográfica dedicada, con fondo transparente, apartada del
//        resto de la escena para que solo "vea" al rig.
//     2) Un ANCLA en el mundo (objeto vacío) donde soltarás tu monstruo riggeado.
//     3) Un RAWIMAGE en el Canvas con el componente RigMundoEnUI ya cableado a la
//        cámara: el motor de combate moverá este RawImage como antes movía la Image.
// · Lo único que NO puede hacerse por código es el rigging en sí (crear huesos,
//   malla y pesos en el Skinning Editor): eso es manual. Guía paso a paso en
//   Docs/Animacion_Personajes_Huesos.md (sección "Piloto: monstruo por Ruta B").
//
// Uso: selecciona el RectTransform del Canvas (o un panel dentro de él) y menú
//      «Punk Slayer ▸ Crear set Ruta B (mundo→UI) para Monstruo».
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorRigMundoUI
{
    private const string MENU = "Punk Slayer/Crear set Ruta B (mundo→UI) para Monstruo";

    // Apartamos el set del origen para que la cámara no capte nada de la escena real.
    private static readonly Vector3 SITIO_MUNDO = new Vector3(2000f, 2000f, 0f);

    [MenuItem(MENU)]
    public static void Crear()
    {
        // ─── Padre en UI: el RectTransform seleccionado o el primer Canvas ─────
        RectTransform padre = null;
        if (Selection.activeGameObject != null)
            padre = Selection.activeGameObject.GetComponent<RectTransform>();
        if (padre == null)
        {
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning("[ConstructorRigMundoUI] No hay Canvas en la escena. " +
                                 "Crea uno (GameObject ▸ UI ▸ Canvas) y reintenta.");
                return;
            }
            padre = canvas.GetComponent<RectTransform>();
        }

        int grupoUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Crear set Ruta B (mundo→UI)");

        // ─── 1) Cámara dedicada, ortográfica, fondo transparente ───────────────
        GameObject camGO = new GameObject("CamaraRig_Monstruo", typeof(Camera));
        Undo.RegisterCreatedObjectUndo(camGO, "Crear set Ruta B");
        camGO.transform.position = SITIO_MUNDO + new Vector3(0f, 0f, -10f);
        Camera cam = camGO.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 3f;                       // muestra 6 unidades de alto (~600 px)
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f); // transparente
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 100f;
        cam.allowHDR = false;
        cam.allowMSAA = false;
        // No la marcamos como MainCamera; renderiza a un RenderTexture, no a pantalla.

        // ─── 2) Ancla en el mundo donde soltar el rig riggeado ─────────────────
        GameObject anclaGO = new GameObject("RigMonstruo (suelta aquí tu monstruo riggeado)");
        Undo.RegisterCreatedObjectUndo(anclaGO, "Crear set Ruta B");
        anclaGO.transform.position = SITIO_MUNDO;

        // ─── 3) RawImage en el Canvas con el puente RigMundoEnUI ───────────────
        GameObject riGO = new GameObject("MonstruoRig",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(RigMundoEnUI));
        Undo.RegisterCreatedObjectUndo(riGO, "Crear set Ruta B");
        RectTransform rt = riGO.GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(320f, 480f);
        rt.anchoredPosition = Vector2.zero;

        RawImage ri = riGO.GetComponent<RawImage>();
        ri.color = Color.white;
        ri.raycastTarget = false;

        // Cableamos la cámara en el campo privado serializado del puente.
        RigMundoEnUI puente = riGO.GetComponent<RigMundoEnUI>();
        SerializedObject so = new SerializedObject(puente);
        SerializedProperty propCam = so.FindProperty("camaraRig");
        if (propCam != null) propCam.objectReferenceValue = cam;
        so.ApplyModifiedProperties();

        Undo.CollapseUndoOperations(grupoUndo);
        Selection.activeGameObject = riGO;

        Debug.Log("[ConstructorRigMundoUI] ✔ Set Ruta B creado.\n" +
            "SIGUIENTE (manual, ver Docs/Animacion_Personajes_Huesos.md ▸ 'Piloto: monstruo por Ruta B'):\n" +
            "1) Importa/riggea el monstruo en el Skinning Editor (huesos + Auto Geometry + Auto Weights).\n" +
            "2) Arrastra el sprite riggeado como HIJO de 'RigMonstruo…' (el ancla en el mundo) y céntralo.\n" +
            "3) Añádele un Animator con Idle/Atacar/Recibir/Morir y los triggers Atacar/Recibir/Morir.\n" +
            "4) Encuadra la cámara 'CamaraRig_Monstruo' (orthographic size) hasta que el monstruo llene el RawImage.\n" +
            "5) En el AnimadorCombate: 'Monstruo Rect' = MonstruoRig (RawImage) y 'Monstruo Animator' = el Animator del rig.\n" +
            "   Deja 'Monstruo Imagen' vacío (la reacción la pone el clip 'Recibir'/'Morir').", riGO);
    }
}
#endif
