# Prompts IA — Iconos "Mecánicas de Atención" (popup fugaz + recompensas por tiempo)

Mismo estilo que los iconos de Investigación: **line-art neón, un color por icono, trazo
fino con glow, centrado, fondo negro (o transparente), look HUD cyberpunk**.

**Cada bloque es COMPLETO y autosuficiente: copia UN bloque y pégalo tal cual.** Lo que
antes iba en un "prompt negativo" aparte ya está embebido al final de cada bloque como
"no text, no watermark...". (Si tu generador tiene campo *Negative* y quieres usarlo,
puedes mover ahí los "no ..." del final, pero no hace falta.)

**Formato:** cuadrado 1:1, 1024×1024. **Fondo:** transparente si el modelo lo permite (van
DENTRO de un marco / sobre el monstruo); si no, negro puro. **Consistencia:** genera todo el
set con la misma seed/estilo; en Midjourney misma `--sref` + `--style raw`.

Se usan así en el juego: el **popup fugaz** es SIEMPRE la misma baliza de misterio con un
"?" (el icono del premio solo se revela al reclamarlo, en la animación de salida); la
**imagen de recompensa** de los cofres por tiempo sí muestra el icono del premio de esa
etapa (ahí la gracia es la anticipación).
Cadena final (2026-07-12): 1 Oro · 2 Chatarra · 3 Núcleos · 4 Buff Oro · 5 Buff Daño ·
6 Esquirlas · 7 Llave de Botín · 8 Llave de Núcleos. Todos los iconos deben leerse bien
a tamaño pequeño (~60–120 px).

---

## Recompensas

### Oro / Créditos — dorado ámbar
```
minimalist neon line icon of a small stack of glowing coins topped with a hexagonal credit chip, currency, single glowing gold amber neon outline, thin uniform stroke, subtle outer glow and bloom, centered, symmetrical, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, single color only, no fill, no frame, no border, no ui panel, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, crisp, clean
```

### Chatarra — gris acero
```
minimalist neon line icon of a pile of scrap metal, a bolt, a cog and a bent gear wheel, salvage junk, single glowing steel grey neon outline, thin uniform stroke, subtle outer glow and bloom, centered, symmetrical, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, single color only, no fill, no frame, no border, no ui panel, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, crisp, clean
```

### Núcleos de Datos — cian eléctrico
```
minimalist neon line icon of a hexagonal data core chip with a bright glowing center and radiating circuit traces, digital core, single glowing electric-cyan neon outline, thin uniform stroke, subtle outer glow and bloom, centered, symmetrical, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, single color only, no fill, no frame, no border, no ui panel, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, crisp, clean
```

### Habilidad aleatoria — violeta magenta
```
minimalist neon line icon of a floating dice cube radiating an energy burst with small spark stars, random power surge, single glowing violet magenta neon outline, thin uniform stroke, subtle outer glow and bloom, centered, symmetrical, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, single color only, no fill, no frame, no border, no ui panel, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, crisp, clean
```
> Alternativa si el dado no convence (más "poder", menos "azar"): sustituye
> `a floating dice cube radiating an energy burst with small spark stars, random power surge`
> por `a swirling vortex of energy with three overlapping ability orbs and a shuffle arrow, random skill`.

### Esquirlas Sagradas — blanco radiante
```
minimalist neon line icon of three floating crystal shards arranged in a rising cluster with a small four-pointed holy gleam above them, sacred relic fragments, single glowing radiant white neon outline, thin uniform stroke, subtle outer glow and bloom, centered, symmetrical, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, single color only, no fill, no frame, no border, no ui panel, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, crisp, clean
```

### Buff ×2 Oro — dorado ámbar (con flechas, para no confundir con el icono de Oro)
```
minimalist neon line icon of a single glowing coin with two upward chevron arrows rising above it, income boost power-up, single glowing gold amber neon outline, thin uniform stroke, subtle outer glow and bloom, centered, symmetrical, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, single color only, no fill, no frame, no border, no ui panel, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, crisp, clean
```

### Buff ×2 Daño — rojo carmesí
```
minimalist neon line icon of an upward pointing sword flanked by two rising chevron arrows and tiny spark lines, damage boost power-up, single glowing crimson red neon outline, thin uniform stroke, subtle outer glow and bloom, centered, symmetrical, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, single color only, no fill, no frame, no border, no ui panel, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, crisp, clean
```
> Estos dos también sirven para los CHIPS de buffs activos (UIBuffsActivos, junto al "×2 · 2:34").

### Llave de Botín (mazmorra de equipo) — naranja cálido
```
minimalist neon line icon of an ornate vertical key whose head bow is shaped like a small treasure chest, loot dungeon key, single glowing warm orange neon outline, thin uniform stroke, subtle outer glow and bloom, centered, symmetrical, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, single color only, no fill, no frame, no border, no ui panel, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, crisp, clean
```

### Llave de Núcleos (el Nexo) — cian eléctrico
```
minimalist neon line icon of an ornate vertical key whose head bow is shaped like a hexagonal data core chip with tiny circuit traces, data dungeon key, single glowing electric-cyan neon outline, thin uniform stroke, subtle outer glow and bloom, centered, symmetrical, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, single color only, no fill, no frame, no border, no ui panel, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, crisp, clean
```
> Las llaves se reutilizan en la PILL de llaves de cada mazmorra (UIMazmorra, hoy con
> placeholder dorado) y en el indicador de las tarjetas de mazmorra: misma imagen en los 3 sitios.

---

## Marco del slot de recompensa (UI)

Frame decorativo con centro VACÍO/transparente: la imagen de recompensa se ve por dentro y
es la única que late. Genera un cuadrado con esquinas ornamentadas.
```
ornate neon sci-fi square frame, glowing gold amber edges with decorative angular corner brackets, empty fully transparent center showing nothing inside, HUD reward slot frame, thin luminous stroke, subtle outer glow and bloom, centered, symmetrical, flat 2D vector game UI, cyberpunk, high contrast on pure black background, completely empty center with no icon and no fill inside, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, clean crisp lines
```
> Si quieres que combine con la cabecera morada del juego, cambia `gold amber` por
> `violet magenta` o `electric cyan`.

---

## Baliza/orbe del popup fugaz (UI)

El popup fugaz ENTERO es esta baliza: orbe luminoso siempre igual, flotando sobre el
monstruo. Centro semi-vacío porque el código dibuja un "?" encima (y en la revelación,
el icono del premio). Guárdala como `Assets/UI/Loot/baliza.png` y reejecuta el menú
"Punk Slayer/Recompensas/Cablear iconos de loot".
```
radiant circular beacon emblem, concentric glowing rings and soft energy halo, bright rim light, semi-transparent hollow center, HUD reward beacon, flat 2D vector game UI, cyberpunk sci-fi, high contrast on pure black background, hollow open center with no icon inside, no square frame corners, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, clean crisp lines
```

---

## Notas de integración
- **Dónde van**: los iconos por TIPO los asigna el menú "Punk Slayer/Recompensas/Cablear
  iconos de loot" (lee los PNG de `Assets/UI/Loot`). Los cofres muestran el icono de la
  etapa; el popup fugaz solo lo usa en la revelación (mientras está visible es la baliza
  de misterio, con color plano + "?" de fallback si falta `baliza.png`).
- **Import en Unity**: Texture Type = Sprite (2D and UI), Alpha Is Transparency = ON si los
  generas con fondo transparente.
- Sugerencia de carpeta: `Assets/UI/Frames/Recompensas/` (iconos + marco + baliza).
- El **cofre de botín de equipo** (abajo-izq) reutiliza `Cofre_Equipo.png`: no hace falta arte nuevo.
