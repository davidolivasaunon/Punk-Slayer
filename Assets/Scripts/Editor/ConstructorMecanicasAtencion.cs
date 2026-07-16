#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// ─────────────────────────────────────────────────────────────────────────────
// CONSTRUCTOR DE LAS "MECÁNICAS DE ATENCIÓN"  (utilidad de EDITOR)
// Crea, con un clic, los widgets como objetos REALES de la escena (persistentes,
// editables, con arte), ya cableados a su gestor:
//   · Cofre de sesión activa  → hijo de TopHUD (dentro del SafeArea), hueco derecho.
//   · Popup fugaz             → contenedor estirado sobre EnemyArea (los paneles lo tapan).
// Reejecutar cualquiera SUSTITUYE el widget anterior (idempotente). Tras crearlos,
// muévelos/ajústalos a mano y ponles el arte que quieras en el Inspector.
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorMecanicasAtencion
{
    private const string PADRE_COFRE = "TopHUD";
    private const string PADRE_POPUP = "EnemyArea";
    private const string NOMBRE_COFRE = "CofreActivo";
    private const string NOMBRE_POPUP = "GestorPopupFugaz";
    private const string NOMBRE_CHIPS = "ChipsBuffs";

    [MenuItem("Punk Slayer/Recompensas/Crear cofre (en TopHUD)")]
    public static void CrearCofre()
    {
        RectTransform padre = BuscarRect(PADRE_COFRE);
        if (padre == null)
        {
            Debug.LogError($"[MecánicasAtención] No encontré '{PADRE_COFRE}' en la escena.");
            return;
        }

        EliminarHijo(padre, NOMBRE_COFRE);

        GameObject go = new GameObject(NOMBRE_COFRE, typeof(RectTransform));
        go.layer = padre.gameObject.layer;
        Undo.RegisterCreatedObjectUndo(go, "Crear cofre");
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        // Hueco derecho de TopHUD (izq=engranaje, centro=oro). Ajústalo a mano.
        rt.anchorMin = rt.anchorMax = new Vector2(0.87f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(120f, 120f);
        rt.anchoredPosition = Vector2.zero;

        GestorCofresActivos mgr = go.AddComponent<GestorCofresActivos>();
        mgr.ConstruirUI();

        Finalizar(go, mgr, "Cofre creado en TopHUD. Muévelo/ponle arte a gusto.");
    }

    [MenuItem("Punk Slayer/Recompensas/Crear popup (en EnemyArea)")]
    public static void CrearPopup()
    {
        RectTransform padre = BuscarRect(PADRE_POPUP);
        if (padre == null)
        {
            Debug.LogError($"[MecánicasAtención] No encontré '{PADRE_POPUP}' en la escena.");
            return;
        }

        EliminarHijo(padre, NOMBRE_POPUP);

        GameObject go = new GameObject(NOMBRE_POPUP, typeof(RectTransform));
        go.layer = padre.gameObject.layer;
        Undo.RegisterCreatedObjectUndo(go, "Crear popup");
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        // Contenedor estirado sobre EnemyArea: define la zona de aparición.
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        GestorRecompensaFugaz mgr = go.AddComponent<GestorRecompensaFugaz>();
        mgr.ConstruirUI(225f);

        Finalizar(go, mgr, "Popup creado sobre EnemyArea. Aparecerá dentro de la zona del monstruo.");
    }

    [MenuItem("Punk Slayer/Recompensas/Crear ambos")]
    public static void CrearAmbos()
    {
        CrearCofre();
        CrearPopup();
    }

    // Chips de buffs activos ("×2 · 2:34"): arriba-izquierda de EnemyArea, en fila.
    // Ocultos sin buffs; UIBuffsActivos los enciende/apaga solo.
    [MenuItem("Punk Slayer/Recompensas/Crear chips de buffs (en EnemyArea)")]
    public static void CrearChipsBuffs()
    {
        RectTransform padre = BuscarRect(PADRE_POPUP);
        if (padre == null)
        {
            Debug.LogError($"[MecánicasAtención] No encontré '{PADRE_POPUP}' en la escena.");
            return;
        }

        EliminarHijo(padre, NOMBRE_CHIPS);

        GameObject go = new GameObject(NOMBRE_CHIPS, typeof(RectTransform));
        go.layer = padre.gameObject.layer;
        Undo.RegisterCreatedObjectUndo(go, "Crear chips de buffs");
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        // Esquina superior izquierda de EnemyArea. Ajústalo a mano.
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(12f, -10f);
        rt.sizeDelta = new Vector2(240f, 150f);

        // En columna: si solo hay un buff activo, su chip se pega arriba.
        VerticalLayoutGroup layout = go.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        UIBuffsActivos comp = go.AddComponent<UIBuffsActivos>();
        comp.ConstruirUI();

        Finalizar(go, comp, "Chips de buffs creados en EnemyArea (arriba-izq). Se encienden solos al activar un buff.");
    }

    // Asigna los iconos de premio (PNG de Assets/UI/Loot + los 2 ya existentes) al
    // mapeo 'iconos' del popup fugaz y del cofre de sesión. Reejecutable (idempotente):
    // vuelve a leer los PNG por ruta y sobrescribe las referencias.
    [MenuItem("Punk Slayer/Recompensas/Cablear iconos de loot (popup + cofre)")]
    public static void CablearIconosLoot()
    {
        int n = 0;
        n += CablearIconosEn(BuscarComponente<GestorRecompensaFugaz>());
        n += CablearIconosEn(BuscarComponente<GestorCofresActivos>());
        if (n == 0)
            Debug.LogError("[MecánicasAtención] No encontré GestorRecompensaFugaz ni GestorCofresActivos en la escena.");

        CablearIconosChipsBuffs(BuscarComponente<UIBuffsActivos>());
    }

    // Pone el arte de buff (oro_buff/dmg_buff) en el 'icono' de cada chip de buffs
    // activos, sustituyendo el placeholder de color sólido. No rebuilda los chips.
    private static void CablearIconosChipsBuffs(UIBuffsActivos comp)
    {
        if (comp == null) return;

        SerializedObject so = new SerializedObject(comp);
        SerializedProperty chips = so.FindProperty("chips");
        if (chips == null || !chips.isArray) return;

        int n = 0;
        for (int i = 0; i < chips.arraySize; i++)
        {
            SerializedProperty chip = chips.GetArrayElementAtIndex(i);
            bool esDano = chip.FindPropertyRelative("tipo").enumValueIndex == (int)TipoBuff.Dano;
            Image icono = chip.FindPropertyRelative("icono").objectReferenceValue as Image;
            if (icono == null) continue;

            string ruta = CARPETA_LOOT + (esDano ? "/dmg_buff.png" : "/oro_buff.png");
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
            if (s == null)
            {
                Debug.LogWarning($"[MecánicasAtención] No encontré sprite en '{ruta}' (chip de buff); lo dejo como está.");
                continue;
            }

            // El arte trae su propio color: el tinte del placeholder pasa a blanco.
            SerializedObject soImg = new SerializedObject(icono);
            soImg.FindProperty("m_Sprite").objectReferenceValue = s;
            soImg.FindProperty("m_Color").colorValue = Color.white;
            soImg.FindProperty("m_PreserveAspect").boolValue = true;
            soImg.ApplyModifiedProperties();
            EditorUtility.SetDirty(icono);
            n++;
        }

        if (n > 0)
        {
            EditorSceneManager.MarkSceneDirty(comp.gameObject.scene);
            Debug.Log($"[MecánicasAtención] Iconos de buff cableados en {n} chip(s).");
        }
    }

    private const string CARPETA_LOOT = "Assets/UI/Loot";

    private static int CablearIconosEn(Component mgr)
    {
        if (mgr == null) return 0;

        SerializedObject so = new SerializedObject(mgr);
        SerializedProperty iconos = so.FindProperty("iconos");
        if (iconos == null)
        {
            Debug.LogWarning($"[MecánicasAtención] '{mgr.GetType().Name}' no tiene campo 'iconos'.");
            return 0;
        }

        AsignarSprite(iconos, "oro",          CARPETA_LOOT + "/oro.png");
        AsignarSprite(iconos, "chatarra",     CARPETA_LOOT + "/chatarra.png");
        AsignarSprite(iconos, "nucleos",      CARPETA_LOOT + "/nucleos.png");
        AsignarSprite(iconos, "esquirlas",    CARPETA_LOOT + "/esquirlas.png");
        AsignarSprite(iconos, "buffOro",      CARPETA_LOOT + "/oro_buff.png");
        AsignarSprite(iconos, "buffDano",     CARPETA_LOOT + "/dmg_buff.png");
        AsignarSprite(iconos, "llaveEquipo",  CARPETA_LOOT + "/equipo_key.png");
        AsignarSprite(iconos, "llaveNucleos", CARPETA_LOOT + "/nexo_key.png");
        AsignarSprite(iconos, "ticketArena",  CARPETA_LOOT + "/ticketArena.png");
        AsignarSprite(iconos, "habilidad",    "Assets/UI/Frames/NuevaUI/IconoHabilidad.png");
        AsignarSprite(iconos, "equipo",       "Assets/UI/Frames/NuevaUI/Cofre_Equipo.png");

        // La baliza de misterio del popup (aspecto fijo; el premio se revela al reclamar).
        if (mgr is GestorRecompensaFugaz)
        {
            SerializedProperty baliza = so.FindProperty("spriteBaliza");
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(CARPETA_LOOT + "/baliza.png");
            if (baliza != null && s != null)
                baliza.objectReferenceValue = s;
            else if (s == null)
                Debug.LogWarning($"[MecánicasAtención] No encontré '{CARPETA_LOOT}/baliza.png' (baliza del popup); mientras tanto el popup usa color plano + '?'.");
        }

        so.ApplyModifiedProperties();

        // En el cofre, deja puesto ya el icono de la etapa 1 (oro) en la ImagenRecompensa:
        // se ve bien en el editor sin dar a Play y repara referencias rotas a sprites
        // borrados (en runtime el gestor lo va cambiando por etapa igualmente).
        if (mgr is GestorCofresActivos)
        {
            SerializedProperty imgProp = so.FindProperty("imagenRecompensa");
            Image img = imgProp != null ? imgProp.objectReferenceValue as Image : null;
            Sprite oro = AssetDatabase.LoadAssetAtPath<Sprite>(CARPETA_LOOT + "/oro.png");
            if (img != null && oro != null)
            {
                SerializedObject soImg = new SerializedObject(img);
                soImg.FindProperty("m_Sprite").objectReferenceValue = oro;
                soImg.ApplyModifiedProperties();
                EditorUtility.SetDirty(img);
            }
        }

        EditorUtility.SetDirty(mgr);
        EditorSceneManager.MarkSceneDirty(mgr.gameObject.scene);
        Debug.Log($"[MecánicasAtención] Iconos de loot cableados en {mgr.GetType().Name}.");
        return 1;
    }

    private static void AsignarSprite(SerializedProperty iconos, string campo, string ruta)
    {
        SerializedProperty p = iconos.FindPropertyRelative(campo);
        if (p == null)
        {
            Debug.LogWarning($"[MecánicasAtención] El mapeo de iconos no tiene el campo '{campo}'.");
            return;
        }

        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        if (s == null)
        {
            Debug.LogWarning($"[MecánicasAtención] No encontré sprite en '{ruta}' (campo '{campo}'); lo dejo como está.");
            return;
        }
        p.objectReferenceValue = s;
    }

    // Añade el latido (PulsadorUI) al icono de "botín nuevo" (el cofre de abajo-izq del
    // panel del monstruo), para que llame la atención cuando aparece. Se lo pone al
    // 'objetoVisible' del UIBotonNuevoEquipo (lo que se muestra/oculta con los drops).
    [MenuItem("Punk Slayer/Recompensas/Pulso al cofre de botín (equipo nuevo)")]
    public static void PulsoCofreBotin()
    {
        UIBotonNuevoEquipo comp = BuscarComponente<UIBotonNuevoEquipo>();
        if (comp == null)
        {
            Debug.LogError("[MecánicasAtención] No encontré un UIBotonNuevoEquipo en la escena.");
            return;
        }

        SerializedObject so = new SerializedObject(comp);
        SerializedProperty prop = so.FindProperty("objetoVisible");
        GameObject diana = (prop != null ? prop.objectReferenceValue as GameObject : null);
        if (diana == null) diana = comp.gameObject;

        if (diana.GetComponent<PulsadorUI>() == null)
        {
            Undo.AddComponent<PulsadorUI>(diana);
            EditorUtility.SetDirty(diana);
            EditorSceneManager.MarkSceneDirty(diana.scene);
            Debug.Log($"[MecánicasAtención] Pulso añadido al cofre de botín ('{diana.name}').");
        }
        else
        {
            Debug.Log($"[MecánicasAtención] '{diana.name}' ya tenía PulsadorUI.");
        }
        Selection.activeGameObject = diana;
    }

    // ── Utilidades ───────────────────────────────────────────────────────────────
    private static void Finalizar(GameObject go, Component mgr, string mensaje)
    {
        EditorUtility.SetDirty(mgr);
        EditorUtility.SetDirty(go);
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        Debug.Log("[MecánicasAtención] " + mensaje);
    }

    private static void EliminarHijo(RectTransform padre, string nombre)
    {
        for (int i = padre.childCount - 1; i >= 0; i--)
        {
            Transform h = padre.GetChild(i);
            if (h.name == nombre)
                Undo.DestroyObjectImmediate(h.gameObject);
        }
    }

    // Busca el primer componente T en la escena activa (incluye objetos inactivos).
    private static T BuscarComponente<T>() where T : Component
    {
        Scene escena = SceneManager.GetActiveScene();
        GameObject[] raices = escena.GetRootGameObjects();
        for (int i = 0; i < raices.Length; i++)
        {
            T c = raices[i].GetComponentInChildren<T>(true);
            if (c != null) return c;
        }
        return null;
    }

    // Busca por nombre en la escena activa (incluye objetos inactivos).
    private static RectTransform BuscarRect(string nombre)
    {
        Scene escena = SceneManager.GetActiveScene();
        GameObject[] raices = escena.GetRootGameObjects();
        for (int i = 0; i < raices.Length; i++)
        {
            Transform t = BuscarRecursivo(raices[i].transform, nombre);
            if (t != null) return t as RectTransform;
        }
        return null;
    }

    private static Transform BuscarRecursivo(Transform t, string nombre)
    {
        if (t.name == nombre) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            Transform r = BuscarRecursivo(t.GetChild(i), nombre);
            if (r != null) return r;
        }
        return null;
    }
}
#endif
