#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

// ─────────────────────────────────────────────────────────────────────────────
// CONSTRUCTOR DEL SET "Ruta B (mundo → UI)"  (utilidad de EDITOR)
// · Con un clic monta TODO el andamiaje para enseñar en el Canvas un personaje
//   riggeado con huesos 2D (que vive en el mundo):
//     1) Una CÁMARA ortográfica dedicada, con fondo transparente, apartada del
//        resto de la escena (y de los demás rigs) para que solo "vea" a su rig.
//     2) Un ANCLA en el mundo (objeto vacío) donde sueltas tu sprite riggeado.
//     3) Un RAWIMAGE en el Canvas con el componente RigMundoEnUI ya cableado a la
//        cámara: el motor de combate moverá este RawImage como antes movía la Image.
// · Lo único que NO puede hacerse por código es el rigging en sí (crear huesos,
//   malla y pesos en el Skinning Editor): eso es manual. Guía: Docs/Animacion_
//   Personajes_Huesos.md (sección "Piloto: monstruo por Ruta B").
//
// Cada personaje se coloca en una ZONA distinta del mundo para que las cámaras
// no capten rigs ajenos: Monstruo en (0,0), Héroe en (50,0).
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorRigMundoUI
{
    [MenuItem("Punk Slayer/Crear set Ruta B (mundo→UI) para Monstruo")]
    public static void CrearMonstruo() => CrearSet("Monstruo", new Vector3(0f, 0f, 0f), 3.3f);

    [MenuItem("Punk Slayer/Crear set Ruta B (mundo→UI) para Heroe")]
    public static void CrearHeroe() => CrearSet("Heroe", new Vector3(50f, 0f, 0f), 3.3f);

    // Monta cámara + ancla + RawImage para un personaje, en una zona del mundo.
    private static void CrearSet(string nombre, Vector3 sitio, float orthoSize)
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
        Undo.SetCurrentGroupName($"Crear set Ruta B {nombre}");

        // ─── 1) Cámara dedicada, ortográfica, fondo transparente ───────────────
        GameObject camGO = new GameObject($"CamaraRig_{nombre}", typeof(Camera));
        Undo.RegisterCreatedObjectUndo(camGO, "Crear set Ruta B");
        camGO.transform.position = sitio + new Vector3(0f, 0f, -10f); // detrás del rig (Z negativa)
        Camera cam = camGO.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = orthoSize;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f); // transparente
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 100f;
        cam.allowHDR = false;
        cam.allowMSAA = false;
        // No la marcamos como MainCamera; renderiza a un RenderTexture, no a pantalla.

        // ─── 2) Ancla en el mundo donde soltar el rig riggeado ─────────────────
        GameObject anclaGO = new GameObject($"Rig{nombre} (suelta aquí tu {nombre} riggeado)");
        Undo.RegisterCreatedObjectUndo(anclaGO, "Crear set Ruta B");
        anclaGO.transform.position = sitio;

        // ─── 3) RawImage en el Canvas con el puente RigMundoEnUI ───────────────
        GameObject riGO = new GameObject($"{nombre}Rig",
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

        Debug.Log($"[ConstructorRigMundoUI] ✔ Set Ruta B de '{nombre}' creado en el mundo en {sitio}.\n" +
            "SIGUIENTE (manual, ver Docs/Animacion_Personajes_Huesos.md):\n" +
            $"1) Riggea el sprite en el Skinning Editor (huesos + Auto Geometry + Auto Weights).\n" +
            $"2) Arrástralo como HIJO de 'Rig{nombre}…' (el ancla) y ponle Position LOCAL (0,0,0).\n" +
            $"3) Añádele un Animator con su controlador (Idle/Atacar/Recibir/Morir + triggers).\n" +
            $"4) Ajusta el Orthographic Size de 'CamaraRig_{nombre}' hasta que llene el RawImage.\n" +
            $"5) En el AnimadorCombate: '{nombre} Rect' = {nombre}Rig (RawImage) y '{nombre} Animator' = su Animator.", riGO);
    }
}
#endif
