#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// CONSTRUCTOR DEL ÁRBOL DE INVESTIGACIÓN  (utilidad de EDITOR)
// · Con un clic genera lo tedioso de cablear a mano:
//     1) PREFAB de nodo (UINodoInvestigacion) con icono, nombre, nivel, coste,
//        botón (toda la tarjeta es el botón) y velo de "bloqueado", ya cableados.
//     2) PREFAB de línea (Image fino, anclas/pivote al centro).
//     3) ÁRBOL-DIAMANTE de ejemplo (6 nodos) escrito en el GestorInvestigacion.
//     4) Asigna prefabNodo/prefabLinea en todos los UIPanelInvestigacion de la escena
//        y rellena los valores de recompensa de la mazmorra de Núcleos si están a 0.
// · Los prefabs se guardan en Assets/Prefabs/Investigacion/.
// · Reejecutarlo sobrescribe los prefabs y REESCRIBE el árbol del gestor.
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorArbolInvestigacion
{
    private const string CARPETA = "Assets/Prefabs/Investigacion";
    private const string RUTA_NODO = CARPETA + "/NodoInvestigacion.prefab";
    private const string RUTA_LINEA = CARPETA + "/LineaInvestigacion.prefab";

    // ─── Datos del árbol de ejemplo (el diamante del boceto) ─────────────────────
    private struct NodoData
    {
        public string id, nombre, descripcion;
        public Vector2Int pos;
        public string[] prereqs;
        public TipoEfectoInvestigacion efecto;
        public ModoEfectoInvestigacion modo;
        public double valor;
        public int nivelMax;
        public long costeBase;
        public double factor;
        public double duracionBase;   // segundos del primer nivel
        public double factorDur;      // crecimiento de la duración por nivel
    }

    private static NodoData[] Diamante()
    {
        return new[]
        {
            new NodoData{ id="raiz", nombre="Núcleo Central", descripcion="Aumenta el DPS global de la campaña.",
                pos=new Vector2Int(0,0), prereqs=new string[0],
                efecto=TipoEfectoInvestigacion.MultiplicadorDpsGlobal, modo=ModoEfectoInvestigacion.Aditivo,
                valor=0.10, nivelMax=10, costeBase=10, factor=1.5, duracionBase=300, factorDur=3.0 },

            new NodoData{ id="izq_arriba", nombre="Botín Ampliado", descripcion="Aumenta el oro que sueltan los enemigos.",
                pos=new Vector2Int(-1,1), prereqs=new[]{"raiz"},
                efecto=TipoEfectoInvestigacion.MultiplicadorOroGlobal, modo=ModoEfectoInvestigacion.Aditivo,
                valor=0.08, nivelMax=10, costeBase=12, factor=1.5, duracionBase=600, factorDur=3.0 },

            new NodoData{ id="der_arriba", nombre="Golpe Crítico", descripcion="Aumenta el daño por clic.",
                pos=new Vector2Int(1,1), prereqs=new[]{"raiz"},
                efecto=TipoEfectoInvestigacion.MultiplicadorDpcGlobal, modo=ModoEfectoInvestigacion.Aditivo,
                valor=0.12, nivelMax=10, costeBase=12, factor=1.5, duracionBase=600, factorDur=3.0 },

            new NodoData{ id="izq_abajo", nombre="Reclutamiento", descripcion="Reduce el coste de los héroes.",
                pos=new Vector2Int(-1,2), prereqs=new[]{"izq_arriba"},
                efecto=TipoEfectoInvestigacion.ReduccionCosteHeroes, modo=ModoEfectoInvestigacion.Aditivo,
                valor=0.02, nivelMax=10, costeBase=20, factor=1.6, duracionBase=1200, factorDur=2.5 },

            new NodoData{ id="der_abajo", nombre="Caza de Jefes", descripcion="Reduce la vida máxima de los jefes.",
                pos=new Vector2Int(1,2), prereqs=new[]{"der_arriba"},
                efecto=TipoEfectoInvestigacion.ReduccionVidaJefe, modo=ModoEfectoInvestigacion.Aditivo,
                valor=0.02, nivelMax=10, costeBase=20, factor=1.6, duracionBase=1200, factorDur=2.5 },

            new NodoData{ id="inferior", nombre="Sobrecarga", descripcion="Gran impulso al DPS global (rama final).",
                pos=new Vector2Int(0,3), prereqs=new[]{"izq_abajo","der_abajo"},
                efecto=TipoEfectoInvestigacion.MultiplicadorDpsGlobal, modo=ModoEfectoInvestigacion.Aditivo,
                valor=0.20, nivelMax=5, costeBase=50, factor=1.7, duracionBase=1800, factorDur=2.5 },
        };
    }

    [MenuItem("Punk Slayer/Investigación/Generar prefabs + árbol de ejemplo")]
    public static void GenerarTodo()
    {
        AsegurarCarpetas();

        // Carga los prefabs si YA existen (respeta los que hayas personalizado).
        GameObject prefabNodo = CargarOCrear(RUTA_NODO, CrearPrefabNodo);
        GameObject prefabLinea = CargarOCrear(RUTA_LINEA, CrearPrefabLinea);

        int nodos = EscribirArbolEnGestor(Diamante());
        int paneles = CablearPaneles(prefabNodo, prefabLinea);
        bool mazmorra = AjustarRecompensaNucleos();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            "[ConstructorArbolInvestigacion] ✔ Listo.\n" +
            $"· Prefabs: {RUTA_NODO} y {RUTA_LINEA} (reutilizados si ya existían)\n" +
            $"· Árbol de ejemplo: {nodos} nodos (con duraciones) escritos en GestorInvestigacion.\n" +
            $"· Paneles cableados (prefabNodo/prefabLinea): {paneles}.\n" +
            $"· Recompensa de la mazmorra de Núcleos ajustada: {(mazmorra ? "sí (50 base, x1.18)" : "no encontrada/ya tenía valores")}.\n\n" +
            "RECUERDA: crea el popup de detalle (UIPopupDetalleInvestigacion) y asígnalo en " +
            "'popupDetalle' del UIPanelInvestigacion.");
    }

    // Reescribe SOLO el árbol del gestor (con sus duraciones). No toca prefabs ni paneles:
    // úsalo tras ajustar costes/duraciones sin perder tu prefab personalizado.
    [MenuItem("Punk Slayer/Investigación/Reescribir SOLO el árbol de ejemplo")]
    public static void ReescribirArbol()
    {
        int nodos = EscribirArbolEnGestor(Diamante());
        AssetDatabase.SaveAssets();
        Debug.Log($"[ConstructorArbolInvestigacion] ✔ Árbol reescrito: {nodos} nodos (no se han tocado prefabs).");
    }

    // Fuerza la regeneración de los prefabs por defecto (SOBRESCRIBE los actuales).
    [MenuItem("Punk Slayer/Investigación/Regenerar prefabs por defecto (SOBRESCRIBE)")]
    public static void RegenerarPrefabs()
    {
        AsegurarCarpetas();
        GameObject prefabNodo = CrearPrefabNodo();
        GameObject prefabLinea = CrearPrefabLinea();
        int paneles = CablearPaneles(prefabNodo, prefabLinea);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[ConstructorArbolInvestigacion] ✔ Prefabs regenerados y recableados en {paneles} panel(es).");
    }

    private static GameObject CargarOCrear(string ruta, System.Func<GameObject> crear)
    {
        GameObject existente = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        return existente != null ? existente : crear();
    }

    // Añade (si faltan) la barra de progreso y el contador al prefab de nodo que YA
    // usa el panel, SIN tocar el resto del prefab. Ideal si lo has personalizado.
    [MenuItem("Punk Slayer/Investigación/Añadir barra + contador al nodo actual")]
    public static void AnadirProgresoAlNodoActual()
    {
        UIPanelInvestigacion panel = Object.FindFirstObjectByType<UIPanelInvestigacion>(FindObjectsInactive.Include);
        if (panel == null)
        {
            Debug.LogWarning("[ConstructorArbolInvestigacion] No hay UIPanelInvestigacion en la escena.");
            return;
        }

        UINodoInvestigacion prefabComp = new SerializedObject(panel).FindProperty("prefabNodo").objectReferenceValue as UINodoInvestigacion;
        if (prefabComp == null)
        {
            Debug.LogWarning("[ConstructorArbolInvestigacion] El panel no tiene 'prefabNodo' asignado.");
            return;
        }

        string ruta = AssetDatabase.GetAssetPath(prefabComp);
        if (string.IsNullOrEmpty(ruta))
        {
            Debug.LogWarning("[ConstructorArbolInvestigacion] El prefabNodo no es un asset de prefab.");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(ruta);
        try
        {
            UINodoInvestigacion comp = root.GetComponent<UINodoInvestigacion>();
            RectTransform rt = (RectTransform)root.transform;
            SerializedObject so = new SerializedObject(comp);

            SerializedProperty pTemp = so.FindProperty("textoTemporizador");
            if (pTemp != null && pTemp.objectReferenceValue == null)
            {
                TextMeshProUGUI temp = CrearTexto(rt, "Temporizador", new Vector2(0.04f, 0.26f), new Vector2(0.96f, 0.44f), "", 13f, TextAlignmentOptions.Center);
                temp.color = new Color(0.31f, 0.78f, 1f, 1f);
                pTemp.objectReferenceValue = temp;
            }

            SerializedProperty pProg = so.FindProperty("imagenProgreso");
            if (pProg != null && pProg.objectReferenceValue == null)
            {
                Image bar = CrearImagen(rt, "BarraProgreso", new Vector2(0.06f, 0.0f), new Vector2(0.94f, 0.05f), new Color(0.31f, 0.78f, 1f, 1f));
                bar.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                bar.type = Image.Type.Filled;
                bar.fillMethod = Image.FillMethod.Horizontal;
                bar.fillAmount = 0f;
                pProg.objectReferenceValue = bar;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, ruta);
            Debug.Log($"[ConstructorArbolInvestigacion] ✔ Barra + contador añadidos a '{ruta}'. Reposiciónalos a tu gusto en el prefab.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ─── Popup de detalle ────────────────────────────────────────────────────────
    // Crea (si no existe) el UIPopupDetalleInvestigacion en el Canvas, cableado, y lo
    // asigna en 'popupDetalle' de todos los paneles. Si ya existe, solo lo recablea.
    [MenuItem("Punk Slayer/Investigación/Generar popup de detalle")]
    public static void GenerarPopupDetalle()
    {
        UIPopupDetalleInvestigacion existente = Object.FindFirstObjectByType<UIPopupDetalleInvestigacion>(FindObjectsInactive.Include);
        if (existente != null)
        {
            int rec = AsignarPopupAPaneles(existente);
            EditorSceneManager.MarkSceneDirty(existente.gameObject.scene);
            Selection.activeGameObject = existente.gameObject;
            Debug.Log($"[ConstructorArbolInvestigacion] Ya existía un popup de detalle; reasignado en {rec} panel(es).");
            return;
        }

        RectTransform padre = ParentParaPopup();
        if (padre == null)
        {
            Debug.LogWarning("[ConstructorArbolInvestigacion] No hay Canvas en la escena. Crea uno y reintenta.");
            return;
        }

        int grupoUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Generar popup de detalle de Investigación");

        // Raíz: telón a pantalla completa (bloquea clics detrás) + el componente.
        GameObject root = new GameObject("PopupDetalleInvestigacion",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UIPopupDetalleInvestigacion));
        Undo.RegisterCreatedObjectUndo(root, "Generar popup de detalle");
        RectTransform rrt = root.GetComponent<RectTransform>();
        rrt.SetParent(padre, false);
        rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
        rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
        root.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
        root.transform.SetAsLastSibling(); // por encima del resto

        // Tarjeta centrada.
        Image card = CrearImagen(rrt, "Card", new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.86f), new Color(0.12f, 0.14f, 0.2f, 0.99f));
        RectTransform crt = card.rectTransform;

        Image icono = CrearImagen(crt, "Icono", new Vector2(0.40f, 0.85f), new Vector2(0.60f, 0.97f), Color.white);
        TextMeshProUGUI nombre = CrearTexto(crt, "Nombre", new Vector2(0.05f, 0.77f), new Vector2(0.95f, 0.85f), "Nombre", 26f, TextAlignmentOptions.Center);
        TextMeshProUGUI nivel = CrearTexto(crt, "Nivel", new Vector2(0.05f, 0.71f), new Vector2(0.95f, 0.77f), "Nivel 0/10", 16f, TextAlignmentOptions.Center);
        TextMeshProUGUI efecto = CrearTexto(crt, "Efecto", new Vector2(0.05f, 0.63f), new Vector2(0.95f, 0.71f), "+0%", 18f, TextAlignmentOptions.Center);
        TextMeshProUGUI descripcion = CrearTexto(crt, "Descripcion", new Vector2(0.07f, 0.42f), new Vector2(0.93f, 0.63f), "Descripción de la mejora.", 16f, TextAlignmentOptions.Top);
        TextMeshProUGUI coste = CrearTexto(crt, "Coste", new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.42f), "Coste: 0 Núcleos", 17f, TextAlignmentOptions.Center);
        TextMeshProUGUI duracion = CrearTexto(crt, "Duracion", new Vector2(0.05f, 0.27f), new Vector2(0.95f, 0.34f), "Duración: 5m", 16f, TextAlignmentOptions.Center);
        TextMeshProUGUI estado = CrearTexto(crt, "Estado", new Vector2(0.05f, 0.20f), new Vector2(0.95f, 0.27f), "Disponible", 15f, TextAlignmentOptions.Center);
        estado.color = new Color(1f, 0.85f, 0.4f, 1f);

        Button bInvestigar = CrearBoton(crt, "BotonInvestigar", new Vector2(0.04f, 0.04f), new Vector2(0.36f, 0.16f), "Investigar", out TextMeshProUGUI tInvestigar, new Color(0.20f, 0.50f, 0.80f, 1f));
        Button bCancelar = CrearBoton(crt, "BotonCancelar", new Vector2(0.37f, 0.04f), new Vector2(0.63f, 0.16f), "Cancelar", out _, new Color(0.55f, 0.22f, 0.22f, 1f));
        Button bCerrar = CrearBoton(crt, "BotonCerrar", new Vector2(0.64f, 0.04f), new Vector2(0.96f, 0.16f), "Cerrar", out _, new Color(0.30f, 0.30f, 0.36f, 1f));

        // Cableado del UIPopupDetalleInvestigacion.
        UIPopupDetalleInvestigacion comp = root.GetComponent<UIPopupDetalleInvestigacion>();
        SerializedObject so = new SerializedObject(comp);
        SetRef(so, "gameManager", Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include));
        SetRef(so, "imagenIcono", icono);
        SetRef(so, "textoNombre", nombre);
        SetRef(so, "textoDescripcion", descripcion);
        SetRef(so, "textoNivel", nivel);
        SetRef(so, "textoEfecto", efecto);
        SetRef(so, "textoCoste", coste);
        SetRef(so, "textoDuracion", duracion);
        SetRef(so, "textoEstado", estado);
        SetRef(so, "botonInvestigar", bInvestigar);
        SetRef(so, "textoBotonInvestigar", tInvestigar);
        SetRef(so, "botonCancelar", bCancelar);
        SetRef(so, "botonCerrar", bCerrar);
        so.ApplyModifiedPropertiesWithoutUndo();

        int paneles = AsignarPopupAPaneles(comp);

        Undo.CollapseUndoOperations(grupoUndo);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;

        Debug.Log(
            $"[ConstructorArbolInvestigacion] ✔ Popup de detalle creado y asignado en {paneles} panel(es).\n" +
            "Queda activo en escena para que lo coloques/estilices; en Play se oculta solo " +
            "hasta que pulses un nodo.");
    }

    private static int AsignarPopupAPaneles(UIPopupDetalleInvestigacion popup)
    {
        UIPanelInvestigacion[] paneles = Object.FindObjectsByType<UIPanelInvestigacion>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int n = 0;
        foreach (UIPanelInvestigacion panel in paneles)
        {
            SerializedObject so = new SerializedObject(panel);
            SetRef(so, "popupDetalle", popup);
            so.ApplyModifiedProperties();
            n++;
        }
        return n;
    }

    private static RectTransform ParentParaPopup()
    {
        UIPanelInvestigacion panel = Object.FindFirstObjectByType<UIPanelInvestigacion>(FindObjectsInactive.Include);
        if (panel != null)
        {
            Canvas c = panel.GetComponentInParent<Canvas>(true);
            if (c != null) return c.GetComponent<RectTransform>();
        }
        Canvas canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
        return canvas != null ? canvas.GetComponent<RectTransform>() : null;
    }

    private static Button CrearBoton(Transform parent, string nombre, Vector2 aMin, Vector2 aMax, string etiqueta, out TextMeshProUGUI texto, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        Image img = go.GetComponent<Image>();
        img.color = color;
        Button b = go.GetComponent<Button>();
        b.targetGraphic = img;

        texto = CrearTexto(rt, "Texto", Vector2.zero, Vector2.one, etiqueta, 20f, TextAlignmentOptions.Center);
        return b;
    }

    // ─── 1) Prefab del nodo ──────────────────────────────────────────────────────
    private static GameObject CrearPrefabNodo()
    {
        GameObject root = new GameObject("NodoInvestigacion",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(UINodoInvestigacion));
        RectTransform rt = root.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(150f, 150f);

        Image fondo = root.GetComponent<Image>();
        fondo.color = new Color(0.12f, 0.14f, 0.2f, 0.96f);

        Button boton = root.GetComponent<Button>();
        boton.targetGraphic = fondo;

        // Nodo minimalista: ICONO grande arriba + NIVEL abajo. La info y el coste
        // van en el popup de detalle, no en la tarjeta.
        Image icono = CrearImagen(rt, "Icono", new Vector2(0.18f, 0.30f), new Vector2(0.82f, 0.88f), Color.white);
        TextMeshProUGUI nivel = CrearTexto(rt, "Nivel", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.26f), "Nv 0/10", 16f, TextAlignmentOptions.Center);

        // Cuenta atrás opcional cuando se está investigando (el script la enseña/oculta).
        TextMeshProUGUI temporizador = CrearTexto(rt, "Temporizador", new Vector2(0.04f, 0.26f), new Vector2(0.96f, 0.44f), "", 13f, TextAlignmentOptions.Center);
        temporizador.color = new Color(0.31f, 0.78f, 1f, 1f);

        // Barra de progreso (Image Filled) en el borde inferior; el script la rellena 0→1.
        Image progreso = CrearImagen(rt, "BarraProgreso", new Vector2(0.06f, 0.0f), new Vector2(0.94f, 0.05f), new Color(0.31f, 0.78f, 1f, 1f));
        progreso.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        progreso.type = Image.Type.Filled;
        progreso.fillMethod = Image.FillMethod.Horizontal;
        progreso.fillAmount = 0f;

        // Velo de bloqueado (cubre la tarjeta; el script lo activa/desactiva).
        Image overlay = CrearImagen(rt, "OverlayBloqueado", new Vector2(0f, 0f), new Vector2(1f, 1f), new Color(0f, 0f, 0f, 0.72f));
        CrearTexto(overlay.rectTransform, "Candado", new Vector2(0f, 0.35f), new Vector2(1f, 0.65f), "BLOQUEADO", 12f, TextAlignmentOptions.Center);

        // Cableado de los [SerializeField] del UINodoInvestigacion (nodo simplificado).
        UINodoInvestigacion comp = root.GetComponent<UINodoInvestigacion>();
        SerializedObject so = new SerializedObject(comp);
        SetRef(so, "imagenIcono", icono);
        SetRef(so, "textoNivel", nivel);
        SetRef(so, "botonComprar", boton);
        SetRef(so, "overlayBloqueado", overlay.gameObject);
        SetRef(so, "textoTemporizador", temporizador);
        SetRef(so, "imagenProgreso", progreso);
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, RUTA_NODO);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ─── 2) Prefab de la línea ───────────────────────────────────────────────────
    private static GameObject CrearPrefabLinea()
    {
        GameObject go = new GameObject("LineaInvestigacion",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(100f, 6f);

        Image img = go.GetComponent<Image>();
        img.color = Color.white;
        img.raycastTarget = false;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, RUTA_LINEA);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ─── 3) Escribir el árbol en el GestorInvestigacion ──────────────────────────
    private static int EscribirArbolEnGestor(NodoData[] datos)
    {
        GestorInvestigacion gestor = Object.FindFirstObjectByType<GestorInvestigacion>(FindObjectsInactive.Include);
        if (gestor == null)
        {
            Debug.LogWarning("[ConstructorArbolInvestigacion] No hay GestorInvestigacion en la escena; no se escribe el árbol.");
            return 0;
        }

        SerializedObject so = new SerializedObject(gestor);
        SerializedProperty lista = so.FindProperty("nodos");
        if (lista == null) { Debug.LogWarning("No se encontró el campo 'nodos'."); return 0; }

        lista.arraySize = datos.Length;
        for (int i = 0; i < datos.Length; i++)
            ConfigurarNodo(lista.GetArrayElementAtIndex(i), datos[i]);

        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(gestor.gameObject.scene);
        return datos.Length;
    }

    private static void ConfigurarNodo(SerializedProperty e, NodoData d)
    {
        e.FindPropertyRelative("id").stringValue = d.id;
        e.FindPropertyRelative("nombre").stringValue = d.nombre;
        e.FindPropertyRelative("descripcion").stringValue = d.descripcion;
        e.FindPropertyRelative("icono").objectReferenceValue = null;
        e.FindPropertyRelative("categoria").enumValueIndex = (int)CategoriaInvestigacion.Global;

        SerializedProperty pre = e.FindPropertyRelative("prerequisitos");
        pre.arraySize = d.prereqs.Length;
        for (int k = 0; k < d.prereqs.Length; k++)
            pre.GetArrayElementAtIndex(k).stringValue = d.prereqs[k];

        e.FindPropertyRelative("nivelRequeridoPrereq").intValue = 1;
        e.FindPropertyRelative("tipoEfecto").enumValueIndex = (int)d.efecto;
        e.FindPropertyRelative("modoEfecto").enumValueIndex = (int)d.modo;
        e.FindPropertyRelative("valorPorNivel").doubleValue = d.valor;
        e.FindPropertyRelative("habilidadObjetivo").enumValueIndex = 0;
        e.FindPropertyRelative("sinTope").boolValue = false;
        e.FindPropertyRelative("nivelMaximo").intValue = d.nivelMax;
        e.FindPropertyRelative("modoCoste").enumValueIndex = (int)ModoCosteInvestigacion.Exponencial;
        e.FindPropertyRelative("costeBase").longValue = d.costeBase;
        e.FindPropertyRelative("factorCoste").doubleValue = d.factor;
        e.FindPropertyRelative("exponenteCoste").doubleValue = 1.35;
        e.FindPropertyRelative("duracionBaseSegundos").doubleValue = d.duracionBase;
        e.FindPropertyRelative("factorDuracion").doubleValue = d.factorDur;
        e.FindPropertyRelative("posicion").vector2IntValue = d.pos;
    }

    // ─── 4a) Cablear prefabNodo/prefabLinea en los paneles ───────────────────────
    private static int CablearPaneles(GameObject prefabNodo, GameObject prefabLinea)
    {
        UIPanelInvestigacion[] paneles = Object.FindObjectsByType<UIPanelInvestigacion>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        UINodoInvestigacion compNodo = prefabNodo != null ? prefabNodo.GetComponent<UINodoInvestigacion>() : null;
        RectTransform rtLinea = prefabLinea != null ? prefabLinea.GetComponent<RectTransform>() : null;

        int n = 0;
        foreach (UIPanelInvestigacion panel in paneles)
        {
            SerializedObject so = new SerializedObject(panel);
            SetRef(so, "prefabNodo", compNodo);
            SetRef(so, "prefabLinea", rtLinea);
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
            n++;
        }
        return n;
    }

    // ─── 4b) Rellenar la recompensa de la mazmorra de Núcleos si está a 0 ─────────
    private static bool AjustarRecompensaNucleos()
    {
        ControladorMazmorra ctrl = Object.FindFirstObjectByType<ControladorMazmorra>(FindObjectsInactive.Include);
        if (ctrl == null) return false;

        SerializedObject so = new SerializedObject(ctrl);
        SerializedProperty lista = so.FindProperty("configsRecompensa");
        if (lista == null) return false;

        bool tocado = false;
        for (int i = 0; i < lista.arraySize; i++)
        {
            SerializedProperty cfg = lista.GetArrayElementAtIndex(i);
            if (cfg.FindPropertyRelative("id").stringValue != ControladorMazmorra.ID_NUCLEOS) continue;

            SerializedProperty baseN = cfg.FindPropertyRelative("nucleosBase");
            SerializedProperty factor = cfg.FindPropertyRelative("nucleosFactor");
            if (baseN.longValue <= 0) { baseN.longValue = 50; tocado = true; }
            if (factor.doubleValue <= 1.0) { factor.doubleValue = 1.18; tocado = true; }
        }

        if (tocado)
        {
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(ctrl.gameObject.scene);
        }
        return tocado;
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────────
    private static void AsegurarCarpetas()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder(CARPETA))
            AssetDatabase.CreateFolder("Assets/Prefabs", "Investigacion");
    }

    private static Image CrearImagen(Transform parent, string nombre, Vector2 aMin, Vector2 aMax, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        Image img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    private static TextMeshProUGUI CrearTexto(Transform parent, string nombre, Vector2 aMin, Vector2 aMax, string texto, float tamMax, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
        t.text = texto;
        t.alignment = align;
        t.enableAutoSizing = true;
        t.fontSizeMin = 8f;
        t.fontSizeMax = tamMax;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    private static void SetRef(SerializedObject so, string campo, Object valor)
    {
        SerializedProperty p = so.FindProperty(campo);
        if (p == null) { Debug.LogWarning($"[ConstructorArbolInvestigacion] Campo '{campo}' no encontrado."); return; }
        p.objectReferenceValue = valor;
    }
}
#endif
