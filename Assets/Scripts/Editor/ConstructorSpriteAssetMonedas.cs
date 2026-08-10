#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// PREPARADOR DEL ATLAS DE MONEDAS  (utilidad de EDITOR)
//
// Deja Assets/UI/Comunes/IconosMonedas.png listo para que TMP genere su Sprite
// Asset: lo importa como sprite sheet y lo trocea en 4 sprites ya nombrados
// (oro, esquirlas, chatarra, nucleos). Esos nombres son los que acaban en
// <sprite name="..."> — de ahí que se corten aquí y no a ojo en el Sprite Editor.
//
// El TMP_SpriteAsset NO se construye desde código a propósito: los setters de
// faceInfo / spriteCharacterTable / spriteGlyphTable son internal en TMP, así
// que montarlo a mano obliga a reflexión frágil. Lo genera TMP con su propio
// menú, que además rellena bien las métricas. Pasos, en orden:
//
//   1. Punk Slayer/Monedas/Preparar atlas de monedas   ← este script
//   2. Seleccionar IconosMonedas.png en el Project
//   3. Botón derecho > Create > Text > Sprite Asset
//      (en algunas versiones: Create > TextMeshPro > Sprite Asset)
//   4. Mover el .asset resultante a Assets/TextMesh Pro/Resources/Sprite Assets/
//   5. Punk Slayer/Monedas/Poner Sprite Asset por defecto  ← con el .asset seleccionado
//
// Reejecutar el paso 1 es idempotente.
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorSpriteAssetMonedas
{
    private const string RUTA_ATLAS = "Assets/UI/Comunes/IconosMonedas.png";
    private const string RUTA_TMP_SETTINGS = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

    private const int CELDA_W = 320;
    private const int CELDA_H = 256;
    private const int COLS    = 2;

    // Orden = orden de las celdas del atlas (izq→dcha, arriba→abajo), tal y como
    // lo monta el script de Python que genera el PNG.
    private static readonly string[] NOMBRES = { "oro", "esquirlas", "chatarra", "nucleos" };

    [MenuItem("Punk Slayer/Monedas/1 · Preparar atlas de monedas")]
    public static void PrepararAtlas()
    {
        var importer = AssetImporter.GetAtPath(RUTA_ATLAS) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"[Monedas] No encuentro la textura en '{RUTA_ATLAS}'.");
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;          // los mipmaps emborronan el trazo neón
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 1024;          // el atlas es 640x512: que no lo baje
        importer.textureCompression = TextureImporterCompression.Uncompressed;

        int filas = (NOMBRES.Length + COLS - 1) / COLS;
        int altoAtlas = CELDA_H * filas;

        var celdas = new SpriteMetaData[NOMBRES.Length];
        for (int i = 0; i < NOMBRES.Length; i++)
        {
            int col = i % COLS;
            int fila = i / COLS;

            // El PNG se genera con el origen arriba-izquierda (PIL); Unity lo lee
            // abajo-izquierda, así que la fila hay que darle la vuelta.
            celdas[i] = new SpriteMetaData
            {
                name = NOMBRES[i],
                rect = new Rect(col * CELDA_W, altoAtlas - (fila + 1) * CELDA_H, CELDA_W, CELDA_H),
                alignment = (int)SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f)
            };
        }

#pragma warning disable CS0618 // spritesheet sigue siendo la vía simple para trocear por código
        importer.spritesheet = celdas;
#pragma warning restore CS0618

        importer.SaveAndReimport();
        AssetDatabase.Refresh();

        Debug.Log($"[Monedas] Atlas troceado en {NOMBRES.Length} sprites: {string.Join(", ", NOMBRES)}.\n" +
                  "Ahora: selecciona IconosMonedas.png > botón derecho > Create > Text (o TextMeshPro) > Sprite Asset, " +
                  "muévelo a 'Assets/TextMesh Pro/Resources/Sprite Assets/' y ejecuta el paso 2 con él seleccionado.");
    }

    [MenuItem("Punk Slayer/Monedas/2 · Poner Sprite Asset por defecto")]
    public static void PonerPorDefecto()
    {
        var spriteAsset = Selection.activeObject as TMP_SpriteAsset;
        if (spriteAsset == null)
        {
            Debug.LogError("[Monedas] Selecciona primero el TMP_SpriteAsset en el Project.");
            return;
        }

        var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(RUTA_TMP_SETTINGS);
        if (settings == null)
        {
            Debug.LogError($"[Monedas] No encuentro '{RUTA_TMP_SETTINGS}'.");
            return;
        }

        var so = new SerializedObject(settings);
        var prop = so.FindProperty("m_defaultSpriteAsset");
        if (prop == null)
        {
            Debug.LogError("[Monedas] No encuentro el campo 'm_defaultSpriteAsset' en TMP Settings.");
            return;
        }

        prop.objectReferenceValue = spriteAsset;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();

        Debug.Log($"[Monedas] '{spriteAsset.name}' puesto como Default Sprite Asset de TMP " +
                  "(sustituye a EmojiOne, que no se usaba en ningún texto del juego). " +
                  "Ya funciona <sprite name=\"oro\"> en cualquier TextMeshPro.");
    }

    // ── Ajuste fino ──────────────────────────────────────────────────────────
    // TMP genera las métricas a partir del rect del sprite, y salen pequeñas,
    // pegadas al número y apoyadas en la línea base. Estos cuatro mandos las
    // corrigen de golpe en los cuatro iconos. Se escriben por SerializedObject
    // porque los setters de las tablas son internal en TMP.
    //
    // Todo va en unidades de la celda del atlas (320 x 256):
    //   ESCALA     tamaño del icono. Súbelo si sigue pequeño.
    //   BEARING_Y  altura sobre la línea base. Súbelo para levantarlo.
    //   BEARING_X  hueco ANTES del icono (separación respecto al número).
    //   AVANCE     hueco total que ocupa; súbelo si se come lo que va detrás.
    // Los rects están recortados al arte, y cada icono tiene su propio tamaño
    // (el de chatarra es ancho y bajo, el de esquirlas estrecho y alto). Por eso
    // los huecos y la altura se calculan COMO PROPORCIÓN de cada glifo y no como
    // números fijos: con valores absolutos, el mismo avance dejaba medio icono
    // de hueco muerto detrás del más estrecho.
    //
    // ESCALA es el único mando de tamaño. Referencia con m_PointSize = 256 y un
    // glifo de ~214 de alto: el icono ocupa 0,836 x ESCALA em. Las cifras llegan
    // a ~0,72 em de altura de mayúscula, así que ESCALA 0,86 = igual de alto que
    // los números (se vio pequeño) y ESCALA 1,15 ≈ 0,96 em, algo por encima.
    // ESCALA es el ÚNICO mando de tamaño. El resto se deduce.
    //
    // Combinaciones ya validadas a ojo por David:
    //   ESCALA 1.15 → bien de tamaño, centrado correcto (bearingY salía 0,875 del glifo)
    //   ESCALA 1.30 → un pelín más grande, sobresaliendo algo más arriba y abajo
    //   ESCALA 1.42 → el que quedó
    private const float ESCALA = 1.42f;

    // Altura de mayúscula de la fuente, en em. Es la referencia contra la que se
    // centra el icono. Si en algún menú se ve descentrado, es que esa fuente tiene
    // otra altura de mayúscula: el reparto exacto solo puede serlo para una.
    private const float ALTURA_MAYUSCULA = 0.72f;

    private const float RATIO_HUECO = 0.15f;  // hueco antes y después, en proporción al ancho

    // Altura del borde SUPERIOR del icono sobre la línea base, en unidades de glifo.
    // Se resuelve imponiendo que sobresalga LO MISMO por arriba de las mayúsculas
    // que por debajo de la línea base:
    //     techo - C = 0 - suelo   →   techo = (C + alto) / 2
    // Al calcularse por glifo, los cuatro iconos quedan igual de centrados aunque
    // midan distinto (chatarra es ancho y bajo, esquirlas estrecho y alto).
    private static float AlturaSobreLinea(float altoGlifo)
    {
        float altoEm = altoGlifo / CELDA_H * ESCALA;
        float techoEm = (ALTURA_MAYUSCULA + altoEm) * 0.5f;
        return techoEm * CELDA_H / ESCALA;
    }

    [MenuItem("Punk Slayer/Monedas/3 · Ajustar tamaño y altura de los iconos")]
    public static void AjustarMetricas()
    {
        var spriteAsset = Selection.activeObject as TMP_SpriteAsset;
        if (spriteAsset == null)
        {
            Debug.LogError("[Monedas] Selecciona primero el TMP_SpriteAsset en el Project.");
            return;
        }

        var so = new SerializedObject(spriteAsset);

        // TMP deja el faceInfo del sprite asset a CERO al generarlo desde el menú.
        // Sin pointSize no hay escala de referencia y los iconos salen diminutos:
        // esto es lo que de verdad arregla el tamaño, más que ESCALA.
        var face = so.FindProperty("m_FaceInfo");
        if (face != null)
        {
            EscribirNumero(face, "m_PointSize",   CELDA_H);
            EscribirNumero(face, "m_Scale",       1f);
            EscribirNumero(face, "m_UnitsPerEM",  CELDA_H);   // es int: por eso antes se quedaba a 0
            EscribirNumero(face, "m_LineHeight",  CELDA_H);
            EscribirNumero(face, "m_AscentLine",  CELDA_H);
            EscribirNumero(face, "m_CapLine",     CELDA_H * ALTURA_MAYUSCULA);
            EscribirNumero(face, "m_MeanLine",    CELDA_H * 0.5f);
            EscribirNumero(face, "m_Baseline",    0f);
            EscribirNumero(face, "m_DescentLine", 0f);
        }

        // Ojo: el campo se llama 'm_GlyphTable', NO 'm_SpriteGlyphTable'.
        var glifos = so.FindProperty("m_GlyphTable");
        if (glifos == null || !glifos.isArray)
        {
            Debug.LogError("[Monedas] No encuentro 'm_GlyphTable' en el asset.");
            return;
        }

        int tocados = 0;
        for (int i = 0; i < glifos.arraySize; i++)
        {
            var glifo = glifos.GetArrayElementAtIndex(i);
            var metricas = glifo.FindPropertyRelative("m_Metrics");
            if (metricas == null) continue;

            // El rect manda: las métricas se derivan del tamaño real recortado,
            // así que da igual si algún icono se vuelve a recortar más ajustado.
            var rect = glifo.FindPropertyRelative("m_GlyphRect");
            float ancho = rect != null ? LeerNumero(rect, "m_Width")  : LeerNumero(metricas, "m_Width");
            float alto  = rect != null ? LeerNumero(rect, "m_Height") : LeerNumero(metricas, "m_Height");
            if (ancho <= 0f || alto <= 0f) continue;

            float hueco = ancho * RATIO_HUECO;

            EscribirNumero(metricas, "m_Width",             ancho);
            EscribirNumero(metricas, "m_Height",            alto);
            EscribirNumero(metricas, "m_HorizontalBearingX", hueco);
            EscribirNumero(metricas, "m_HorizontalBearingY", AlturaSobreLinea(alto));
            EscribirNumero(metricas, "m_HorizontalAdvance",  ancho + hueco * 2f);
            tocados++;
        }

        // La escala vive en la tabla de caracteres, no en la de glifos.
        var caracteres = so.FindProperty("m_SpriteCharacterTable");
        if (caracteres != null && caracteres.isArray)
        {
            for (int i = 0; i < caracteres.arraySize; i++)
            {
                var escala = caracteres.GetArrayElementAtIndex(i).FindPropertyRelative("m_Scale");
                if (escala != null) escala.floatValue = ESCALA;
            }
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(spriteAsset);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[Monedas] Métricas aplicadas a {tocados} iconos " +
                  $"(escala {ESCALA}, centrado sobre mayúscula {ALTURA_MAYUSCULA} em, " +
                  $"hueco {RATIO_HUECO} del ancho).\n" +
                  "Si aún no cuadra, cambia las constantes de ConstructorSpriteAssetMonedas y vuelve a ejecutar. " +
                  "Puede hacer falta reabrir el menú para que TMP repinte los textos ya dibujados.");
    }

    // En FaceInfo/GlyphMetrics/GlyphRect conviven campos float e int (m_UnitsPerEM
    // y los del rect son int). Escribir un int con floatValue no hace nada y se
    // queda a cero sin avisar, así que hay que mirar el tipo.
    private static void EscribirNumero(SerializedProperty padre, string campo, float valor)
    {
        var p = padre.FindPropertyRelative(campo);
        if (p == null) return;

        if (p.propertyType == SerializedPropertyType.Integer)
            p.intValue = Mathf.RoundToInt(valor);
        else if (p.propertyType == SerializedPropertyType.Float)
            p.floatValue = valor;
    }

    private static float LeerNumero(SerializedProperty padre, string campo)
    {
        var p = padre.FindPropertyRelative(campo);
        if (p == null) return 0f;

        if (p.propertyType == SerializedPropertyType.Integer) return p.intValue;
        if (p.propertyType == SerializedPropertyType.Float)   return p.floatValue;
        return 0f;
    }
}
#endif
