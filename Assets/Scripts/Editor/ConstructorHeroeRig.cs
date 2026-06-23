#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

// ─────────────────────────────────────────────────────────────────────────────
// CONSTRUCTOR DE HeroeRig DE PRUEBA  (utilidad de EDITOR · Ruta A · recortes UI)
// · Crea con un clic una jerarquía de "muñeco articulado" en UI (Image hijas con
//   los PÍVOTS ya colocados en las articulaciones: hombros, codos, caderas,
//   rodillas), lista para animar con un Animator.
// · Son CAJAS de color de placeholder: anima ya el clip "Atacar"/triggers y, cuando
//   tengas el arte recortado, sustituye en cada pieza el Image ▸ Source Image por
//   tu sprite y ajusta tamaño/pívot. Los NOMBRES coinciden con la lista de recorte.
// · No toca nada del juego: solo crea objetos en la escena (con Undo).
//
// Uso: selecciona tu Canvas (o un RectTransform donde colgarlo) y menú
//      «Punk Slayer ▸ Crear HeroeRig de prueba (Ruta A · UI)».
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorHeroeRig
{
    private const string MENU = "Punk Slayer/Crear HeroeRig de prueba (Ruta A · UI)";

    [MenuItem(MENU)]
    public static void Crear()
    {
        // Padre: el RectTransform seleccionado o, si no, el primer Canvas de la escena.
        RectTransform padre = null;
        if (Selection.activeGameObject != null)
            padre = Selection.activeGameObject.GetComponent<RectTransform>();
        if (padre == null)
        {
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning("[ConstructorHeroeRig] No hay Canvas en la escena. " +
                                 "Crea un Canvas (GameObject ▸ UI ▸ Canvas) y vuelve a intentarlo.");
                return;
            }
            padre = canvas.GetComponent<RectTransform>();
        }

        // ─── Raíz: este RectTransform es el que asignarás a 'Heroe Rect'. El motor
        //     lo mueve (embestida/retroceso); los clips animan SUS hijos, no la raíz.
        GameObject rootGO = new GameObject("HeroeRig", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(rootGO, "Crear HeroeRig");
        RectTransform root = rootGO.GetComponent<RectTransform>();
        root.SetParent(padre, false);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.sizeDelta = new Vector2(320f, 580f);
        root.anchoredPosition = Vector2.zero;
        root.localScale = Vector3.one;
        Undo.AddComponent<Animator>(rootGO); // listo para asignarle un Animator Controller

        // Colores de placeholder (para distinguir las piezas mientras animas).
        Color cPiel    = new Color(0.98f, 0.82f, 0.62f, 0.95f);
        Color cTorso   = new Color(0.22f, 0.22f, 0.26f, 0.95f);
        Color cCadera  = new Color(0.16f, 0.16f, 0.20f, 0.95f);
        Color cBrazoS  = new Color(0.80f, 0.52f, 0.42f, 0.95f);
        Color cBrazoI  = new Color(0.70f, 0.44f, 0.36f, 0.95f);
        Color cMuslo   = new Color(0.30f, 0.30f, 0.40f, 0.95f);
        Color cEspin   = new Color(0.22f, 0.22f, 0.30f, 0.95f);

        // ─── Cuerpo (pívot de cada pieza = su articulación) ───────────────────
        // offset = posición de la articulación de la pieza respecto a la del padre.
        RectTransform cadera = Hueso("Cadera", root, new Vector2(150f, 70f),
                                     new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), cCadera);

        RectTransform torso = Hueso("Torso", cadera, new Vector2(150f, 185f),
                                    new Vector2(0.5f, 0f), new Vector2(0f, 30f), cTorso);

        Hueso("Cabeza", torso, new Vector2(95f, 115f),
              new Vector2(0.5f, 0f), new Vector2(0f, 190f), cPiel);

        // Brazo a la IZQUIERDA de la imagen.
        RectTransform brazoIzqSup = Hueso("BrazoIzqSuperior", torso, new Vector2(48f, 115f),
                                          new Vector2(0.5f, 1f), new Vector2(-92f, 165f), cBrazoS);
        Hueso("BrazoIzqInferior", brazoIzqSup, new Vector2(46f, 125f),
              new Vector2(0.5f, 1f), new Vector2(0f, -115f), cBrazoI);

        // Brazo a la DERECHA de la imagen.
        RectTransform brazoDerSup = Hueso("BrazoDerSuperior", torso, new Vector2(48f, 115f),
                                          new Vector2(0.5f, 1f), new Vector2(92f, 165f), cBrazoS);
        Hueso("BrazoDerInferior", brazoDerSup, new Vector2(46f, 125f),
              new Vector2(0.5f, 1f), new Vector2(0f, -115f), cBrazoI);

        // Pierna a la IZQUIERDA de la imagen.
        RectTransform piernaIzqMuslo = Hueso("PiernaIzqMuslo", cadera, new Vector2(62f, 155f),
                                             new Vector2(0.5f, 1f), new Vector2(-40f, -30f), cMuslo);
        Hueso("PiernaIzqEspinilla", piernaIzqMuslo, new Vector2(60f, 175f),
              new Vector2(0.5f, 1f), new Vector2(0f, -155f), cEspin);

        // Pierna a la DERECHA de la imagen.
        RectTransform piernaDerMuslo = Hueso("PiernaDerMuslo", cadera, new Vector2(62f, 155f),
                                             new Vector2(0.5f, 1f), new Vector2(40f, -30f), cMuslo);
        Hueso("PiernaDerEspinilla", piernaDerMuslo, new Vector2(60f, 175f),
              new Vector2(0.5f, 1f), new Vector2(0f, -155f), cEspin);

        Selection.activeGameObject = rootGO;
        Debug.Log("[ConstructorHeroeRig] ✔ HeroeRig creado.\n" +
                  "1) En el AnimadorCombate: 'Heroe Rect' = HeroeRig (RectTransform) y " +
                  "'Heroe Animator' = el Animator de HeroeRig.\n" +
                  "2) Crea un Animator Controller con Idle/Atacar/Recibir/Morir y los triggers " +
                  "Atacar/Recibir/Morir (ver Docs/Animacion_Personajes_Huesos.md).\n" +
                  "3) Cuando tengas el arte: en cada pieza, Image ▸ Source Image = tu sprite, " +
                  "y ajusta tamaño/pívot. Anima SIEMPRE las piezas hijas, nunca la raíz.");
    }

    // Crea una "pieza/hueso": Image hija anclada a la articulación del padre, con su
    // propio pívot en la articulación por la que rota.
    private static RectTransform Hueso(string nombre, RectTransform parent, Vector2 size,
                                       Vector2 pivot, Vector2 offsetDesdeArticulacion, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(go, "Crear HeroeRig");
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        // Anclar a la articulación del padre (su pívot) → offset = junta a junta.
        rt.anchorMin = rt.anchorMax = parent.pivot;
        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = offsetDesdeArticulacion;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;

        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }
}
#endif
