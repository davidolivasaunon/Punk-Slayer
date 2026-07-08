# Prompts IA — Iconos "Mecánicas de Atención" (popup fugaz + recompensas por tiempo)

Mismo estilo que los iconos de Investigación: **line-art neón, un color por icono, trazo
fino con glow, centrado, fondo negro (o transparente), look HUD cyberpunk**. Cada bloque
está completo: cópialo tal cual.

**Formato:** cuadrado 1:1, 1024×1024. **Fondo:** transparente si el modelo lo permite (van
DENTRO de un marco / sobre el monstruo); si no, negro puro. **Consistencia:** genera todo el
set con la misma seed/estilo; en Midjourney misma `--sref` + `--style raw`.

**Prompt NEGATIVO de los ICONOS** (campo *Negative*; en Midjourney `--no ...`):
```
text, letters, numbers, watermark, signature, realistic photo, 3d render, heavy drop shadow, busy background, gradient background, multiple colors, clutter, low contrast, blur, jpeg artifacts, tile, frame, border, ui panel
```
> Ojo: el MARCO y la BALIZA (secciones al final) SÍ son un marco/orbe → NO uses ese negativo con ellos (quita "frame, border, ui panel").

Se usan así en el juego: el **popup fugaz** muestra el icono del premio que ha salido, y la
**imagen de recompensa** de los cofres por tiempo muestra el icono del premio de esa etapa
(oro casi siempre, Núcleos el último). Por eso los 4 iconos de recompensa deben leerse bien
a tamaño pequeño (~60–120 px).

---

## Recompensas

### Oro / Créditos — dorado ámbar
```
minimalist neon line icon of a small stack of glowing coins topped with a hexagonal credit chip, currency, single glowing gold amber neon outline, thin uniform stroke, subtle outer glow and bloom, centered, symmetrical, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, no fill, no text, crisp, clean
```

### Chatarra — gris acero
```
minimalist neon line icon of a pile of scrap metal, a bolt, a cog and a bent gear wheel, salvage junk, single glowing steel grey neon outline, thin uniform stroke, subtle outer glow and bloom, centered, symmetrical, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, no fill, no text, crisp, clean
```

### Núcleos de Datos — cian eléctrico
```
minimalist neon line icon of a hexagonal data core chip with a bright glowing center and radiating circuit traces, digital core, single glowing electric-cyan neon outline, thin uniform stroke, subtle outer glow and bloom, centered, symmetrical, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, no fill, no text, crisp, clean
```

### Habilidad aleatoria — violeta magenta
```
minimalist neon line icon of a floating dice cube radiating an energy burst with small spark stars, random power surge, single glowing violet magenta neon outline, thin uniform stroke, subtle outer glow and bloom, centered, symmetrical, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, no fill, no text, crisp, clean
```
> Alternativa si el dado no convence (más "poder", menos "azar"): sustituye
> `a floating dice cube radiating an energy burst with small spark stars, random power surge`
> por `a swirling vortex of energy with three overlapping ability orbs and a shuffle arrow, random skill`.

---

## Marco del slot de recompensa (UI — NO uses el negativo de iconos)

Frame decorativo con centro VACÍO/transparente: la imagen de recompensa se ve por dentro y
es la única que late. Genera un cuadrado con esquinas ornamentadas.
```
ornate neon sci-fi square frame, glowing gold amber edges with decorative angular corner brackets, empty fully transparent center, HUD reward slot frame, thin luminous stroke, subtle outer glow and bloom, centered, symmetrical, flat 2D vector game UI, cyberpunk, high contrast on pure black background, no fill inside, no text
```
Negativo para el marco:
```
text, letters, numbers, watermark, realistic photo, 3d render, busy background, gradient background, clutter, blur, jpeg artifacts, solid center, filled center, icon in center, character, creature
```
> Si quieres que combine con la cabecera morada del juego, cambia `gold amber` por
> `violet magenta` o `electric cyan`.

---

## (Opcional) Baliza/orbe del popup fugaz (UI — NO uses el negativo de iconos)

Fondo circular luminoso sobre el que se posa el icono del premio cuando el popup aparece
flotando sobre el monstruo. Centro semi-vacío para no tapar el icono.
```
radiant circular beacon emblem, concentric glowing rings and soft energy halo, bright rim light, semi-transparent hollow center, HUD reward beacon, flat 2D vector game UI, cyberpunk sci-fi, high contrast on pure black background, no text
```
Negativo para la baliza:
```
text, letters, numbers, watermark, realistic photo, 3d render, busy background, clutter, blur, jpeg artifacts, opaque center, character, creature, frame corners, square
```

---

## Notas de integración
- **Dónde van**: los 4 iconos de recompensa se asignan en el Inspector del gestor por TIPO
  (Oro/Chatarra/Núcleos/Habilidad); el popup y la imagen de recompensa de los cofres eligen
  el icono según el premio. (Hoy el popup usa un símbolo de texto de fallback; cuando tengas
  los PNG, cableo el mapeo por tipo — es un cambio pequeño.)
- **Import en Unity**: Texture Type = Sprite (2D and UI), Alpha Is Transparency = ON si los
  generas con fondo transparente.
- Sugerencia de carpeta: `Assets/UI/Frames/Recompensas/` (iconos + marco + baliza).
- El **cofre de botín de equipo** (abajo-izq) reutiliza `Cofre_Equipo.png`: no hace falta arte nuevo.
