// ─────────────────────────────────────────────────────────────────────────────
// Etiquetas <sprite> de las monedas para textos de TMP.
//
// Los iconos viven en el Sprite Asset "IconosMonedas" (Assets/TextMesh Pro/
// Resources/Sprite Assets/), que está puesto como Sprite Asset por defecto de
// TMP — por eso basta con name="..." sin indicar el asset. Lo genera el menú
// Punk Slayer/Monedas/Crear Sprite Asset de monedas.
//
// Al ser un glifo más dentro del texto, el icono hereda el tamaño de la fuente:
// escala solo con el auto-size y se mueve pegado al número. El tamaño y la
// altura sobre la línea base se ajustan UNA vez, en ConstructorSpriteAssetMonedas.
// ─────────────────────────────────────────────────────────────────────────────
public static class IconosMoneda
{
    public const string Oro       = "<sprite name=\"oro\">";
    public const string Esquirlas = "<sprite name=\"esquirlas\">";
    public const string Chatarra  = "<sprite name=\"chatarra\">";
    public const string Nucleos   = "<sprite name=\"nucleos\">";
}
