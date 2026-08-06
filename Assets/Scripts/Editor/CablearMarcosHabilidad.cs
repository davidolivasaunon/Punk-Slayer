#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// BOTONES CIRCULARES DE HABILIDAD (#44, utilidad de EDITOR)
// Monta en cada UIBotonHabilidadRadial de la escena la estructura definitiva:
//
//   BotonHabilidadN (Button + UIBotonHabilidadRadial, SIN máscara en el raíz)
//   ├── Marco            ← anillo neón, sin recortar, tintado por estado
//   ├── ContenedorIcono  ← círculo con Mask: recorta la imagen y el quesito
//   │   ├── ImagenIcono  ← arte de la habilidad (el sprite lo pone el manager en runtime)
//   │   └── Quesito      ← sombra radial de cooldown
//   ├── Tiempo           ← contador
//   └── Candado          ← solo bloqueada
//
// Reaprovecha los objetos que ya existan (ImagenIcono, Quesito, Tiempo, Candado,
// Marco) — solo los recoloca, reconfigura y recablea. Idempotente: se puede
// ejecutar tantas veces como haga falta.
// También quita la Mask del raíz (recortaba el marco), deja la Image del raíz
// invisible pero con raycast (para que el Button siga recibiendo el toque) y
// apaga el rectángulo de fondo de PanelHabilidades.
// ─────────────────────────────────────────────────────────────────────────────
public static class CablearMarcosHabilidad
{
    private const string RUTA_MARCO = "Assets/UI/Frames/NuevaUI/MarcoHabilidadActiva_transparente.png";
    private const string RUTA_CIRCULO = "Assets/UI/Comunes/CirculoMascara.png";

    // El hueco interior del anillo mide ~66,8% del sprite recortado; el contenedor
    // del icono se estira a ese porcentaje para encajar justo dentro del marco.
    private const float ANCLA_ICONO_MIN = 0.16f;
    private const float ANCLA_ICONO_MAX = 0.84f;

    [MenuItem("Tools/Idle/Cablear marcos de habilidad (#44)")]
    public static void Cablear()
    {
        Sprite marco = AssetDatabase.LoadAssetAtPath<Sprite>(RUTA_MARCO);
        Sprite circulo = AssetDatabase.LoadAssetAtPath<Sprite>(RUTA_CIRCULO);
        if (marco == null || circulo == null)
        {
            EditorUtility.DisplayDialog("Marcos de habilidad",
                "No encuentro alguno de los sprites:\n" +
                (marco == null ? $"- {RUTA_MARCO}\n" : "") +
                (circulo == null ? $"- {RUTA_CIRCULO}\n" : "") +
                "(¿importados como Sprite (2D and UI)?)", "Ok");
            return;
        }

        UIBotonHabilidadRadial[] botones = Buscar<UIBotonHabilidadRadial>();
        if (botones.Length == 0)
        {
            EditorUtility.DisplayDialog("Marcos de habilidad",
                "No encontré ningún UIBotonHabilidadRadial en la escena (¿está abierta SampleScene?).", "Ok");
            return;
        }

        int montados = 0;
        Transform panel = null;

        foreach (UIBotonHabilidadRadial boton in botones)
        {
            RectTransform rectBoton = boton.transform as RectTransform;
            if (rectBoton == null) continue;

            if (panel == null) panel = rectBoton.parent;

            Undo.RegisterFullObjectHierarchyUndo(boton.gameObject, "Montar botón de habilidad");

            // ── Raíz: fuera la máscara (recortaba el marco); la Image se queda
            //    invisible pero con raycast para que el Button reciba el toque.
            Mask mascaraVieja = boton.GetComponent<Mask>();
            if (mascaraVieja != null) Undo.DestroyObjectImmediate(mascaraVieja);

            Image imagenRaiz = boton.GetComponent<Image>();
            if (imagenRaiz != null)
            {
                imagenRaiz.enabled = true;
                imagenRaiz.color = new Color(1f, 1f, 1f, 0f); // invisible, solo raycast
                imagenRaiz.raycastTarget = true;
                EditorUtility.SetDirty(imagenRaiz);
            }

            // ── Marco (anillo exterior, primer hijo, sin recortar).
            Image imgMarco = AsegurarHijoConImage(rectBoton, "Marco", Vector2.zero, Vector2.one);
            imgMarco.sprite = marco;
            imgMarco.color = Color.white;
            imgMarco.raycastTarget = false;
            imgMarco.preserveAspect = true;
            EditorUtility.SetDirty(imgMarco);

            // ── ContenedorIcono (círculo enmascarador, dentro del hueco del marco).
            Image imgContenedor = AsegurarHijoConImage(rectBoton, "ContenedorIcono",
                new Vector2(ANCLA_ICONO_MIN, ANCLA_ICONO_MIN), new Vector2(ANCLA_ICONO_MAX, ANCLA_ICONO_MAX));
            imgContenedor.sprite = circulo;
            imgContenedor.color = Color.white;
            imgContenedor.raycastTarget = false;
            Mask mascara = imgContenedor.GetComponent<Mask>();
            if (mascara == null) mascara = imgContenedor.gameObject.AddComponent<Mask>();
            mascara.showMaskGraphic = false;
            EditorUtility.SetDirty(imgContenedor);

            // ── ImagenIcono y Quesito, recolocados DENTRO del contenedor.
            Image imgIcono = ReparentarImage(rectBoton, imgContenedor.rectTransform, "ImagenIcono");
            if (imgIcono != null)
            {
                imgIcono.enabled = true;
                imgIcono.color = Color.white;
                imgIcono.raycastTarget = false;
                imgIcono.preserveAspect = true;
                EditorUtility.SetDirty(imgIcono);
            }

            Image imgQuesito = ReparentarImage(rectBoton, imgContenedor.rectTransform, "Quesito");
            if (imgQuesito != null)
            {
                imgQuesito.enabled = true;
                imgQuesito.raycastTarget = false;
                imgQuesito.type = Image.Type.Filled;
                imgQuesito.fillMethod = Image.FillMethod.Radial360;
                EditorUtility.SetDirty(imgQuesito);
            }

            // ── Tiempo y Candado se quedan colgando del raíz, por encima del icono.
            Transform tiempo = rectBoton.Find("Tiempo");
            Transform candado = rectBoton.Find("Candado");

            // Orden final: Marco(0), ContenedorIcono(1), Tiempo(2), Candado(3).
            imgMarco.rectTransform.SetSiblingIndex(0);
            imgContenedor.rectTransform.SetSiblingIndex(1);
            if (tiempo != null) tiempo.SetSiblingIndex(2);
            if (candado != null) candado.SetSiblingIndex(3);

            // ── Cableado del componente.
            SerializedObject so = new SerializedObject(boton);
            Asignar(so, "imagenMarco", imgMarco);
            Asignar(so, "imagenIcono", imgIcono);
            Asignar(so, "imagenQuesito", imgQuesito);
            Asignar(so, "candado", candado != null ? candado.gameObject : null);
            Asignar(so, "textoTiempo", tiempo != null ? tiempo.GetComponent<TextMeshProUGUI>() : null);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(boton);

            montados++;
        }

        // El rectángulo compartido del panel ya no hace falta.
        bool panelApagado = false;
        if (panel != null)
        {
            Image imagenPanel = panel.GetComponent<Image>();
            if (imagenPanel != null && imagenPanel.enabled)
            {
                Undo.RecordObject(imagenPanel, "Apagar rectángulo de PanelHabilidades");
                imagenPanel.enabled = false;
                EditorUtility.SetDirty(imagenPanel);
                panelApagado = true;
            }
        }

        EditorSceneManager.MarkSceneDirty(botones[0].gameObject.scene);
        EditorUtility.DisplayDialog("Marcos de habilidad",
            $"{montados} botón(es) montados con la estructura nueva." +
            (panelApagado ? "\nRectángulo de fondo de PanelHabilidades apagado." : "") +
            "\nGuarda la escena.", "Ok");
    }

    // Busca un hijo directo por nombre; si no existe lo crea. Lo deja estirado a las
    // anclas pedidas y con Image. Devuelve la Image.
    private static Image AsegurarHijoConImage(RectTransform padre, string nombre, Vector2 anclaMin, Vector2 anclaMax)
    {
        Transform hijo = padre.Find(nombre);
        GameObject go;
        if (hijo != null)
        {
            go = hijo.gameObject;
        }
        else
        {
            go = new GameObject(nombre, typeof(RectTransform));
            go.layer = padre.gameObject.layer;
            go.transform.SetParent(padre, false);
            Undo.RegisterCreatedObjectUndo(go, "Crear " + nombre);
        }

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anclaMin;
        rt.anchorMax = anclaMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;

        Image img = go.GetComponent<Image>();
        if (img == null) img = go.AddComponent<Image>();
        return img;
    }

    // Busca 'nombre' primero como hijo directo del botón y después en cualquier nivel
    // (por si ya se recolocó en una pasada anterior); lo cuelga del nuevo padre
    // estirado a toda su caja. Devuelve su Image (o null si no existe).
    private static Image ReparentarImage(RectTransform raiz, RectTransform nuevoPadre, string nombre)
    {
        Transform t = raiz.Find(nombre);
        if (t == null)
        {
            foreach (RectTransform rt in raiz.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == nombre) { t = rt; break; }
        }
        if (t == null)
        {
            Debug.LogWarning($"[MarcosHabilidad] '{raiz.name}' no tiene hijo '{nombre}'; me lo salto.");
            return null;
        }

        RectTransform rtHijo = t as RectTransform;
        if (t.parent != nuevoPadre)
            t.SetParent(nuevoPadre, false);

        rtHijo.anchorMin = Vector2.zero;
        rtHijo.anchorMax = Vector2.one;
        rtHijo.offsetMin = Vector2.zero;
        rtHijo.offsetMax = Vector2.zero;
        rtHijo.localScale = Vector3.one;

        return t.GetComponent<Image>();
    }

    private static void Asignar(SerializedObject so, string campo, Object valor)
    {
        SerializedProperty p = so.FindProperty(campo);
        if (p == null)
        {
            Debug.LogError($"[MarcosHabilidad] UIBotonHabilidadRadial no tiene el campo '{campo}' (¿código sin recompilar?).");
            return;
        }
        p.objectReferenceValue = valor;
    }

    // Todos los componentes T de la escena cargada (incluye inactivos, excluye prefabs).
    private static T[] Buscar<T>() where T : Component
    {
        var lista = new List<T>();
        foreach (T c in Resources.FindObjectsOfTypeAll<T>())
            if (c.gameObject.scene.isLoaded && !EditorUtility.IsPersistent(c))
                lista.Add(c);
        return lista.ToArray();
    }
}
#endif
