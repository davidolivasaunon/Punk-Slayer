# Prompts IA — UI de la Arena (rediseño tema común, issue #34)

Mismo estilo que los iconos de loot (`Docs/Recompensas/prompts-iconos-atencion.md`):
**line-art neón, un color por icono, trazo fino con glow, centrado, fondo negro o
transparente, look HUD cyberpunk**. Cada bloque es COMPLETO: copia UN bloque y pégalo
tal cual (el "negativo" va embebido al final como "no ...").

**Formato:** cuadrado 1:1, 1024×1024. Debe leerse bien a ~40–90 px (va dentro de la
pill de intentos).

---

## Ticket de arena (intentos de combate) — violeta magenta (acento morado del tema)

```
minimalist neon line icon of a classic admission ticket stub with perforated dotted tear line and a small five-pointed star in the center, combat entry ticket, slightly tilted, single glowing violet magenta neon outline, thin uniform stroke, subtle outer glow and bloom, centered, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, single color only, no fill, no frame, no border, no ui panel, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, crisp, clean
```

> Alternativa si el stub clásico no convence (más "pase VIP futurista"): sustituye
> `a classic admission ticket stub with perforated dotted tear line and a small five-pointed star in the center`
> por `a sleek rectangular access pass card with a glowing chevron arrow and two clipped corners`.

---

## Lavado de cara del interior (2026-07-15)

**Pipeline decidido:** el img2img de la captura sirve como CONCEPTO (decidir formas),
nunca como fuente de assets (texto cocido, luces incoherentes y las generativas no
saben hacer marcos huecos 9-slice — lección de las tarjetas de mazmorras). Las piezas
se generan SUELTAS, blancas/desaturadas y huecas sobre negro, se limpian en Photopea
(glow a casi blanco), se les pone Border en el Sprite Editor y se tintan por
`Image.color`: un asset → N tintes.

### Concepto de pantalla (img2img sobre la captura, denoise ~0.5–0.65)
```
redesign of this mobile idle game arena leaderboard screen, futuristic cyberpunk HUD, dark violet and magenta neon theme, sleek angular player nameplates with clipped corners, highlighted champion card at top, glowing rank numbers, clean spacing and strong visual hierarchy, flat 2D vector game UI, crisp readable layout, keep the same overall structure of title, own-rank card, utility row, player list and two buttons, no photorealism, not a 3d render, no watermark, no extra text
```

### Placa de fila del ranking (9-slice, tintable) — también vale para la tarjeta "Tu puesto"
Formato apaisado 4:1 (p. ej. 1024×256).
```
wide rectangular sci-fi HUD nameplate frame, sleek angular clipped corners with small tech notches, thin double-line luminous border, white desaturated glow, empty fully transparent center showing nothing inside, straight uniform edges suitable for nine-slice scaling, flat 2D vector game UI asset, cyberpunk, high contrast on pure black background, completely empty center with no icon and no fill inside, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, clean crisp lines
```

### Pill cápsula (intentos / saldos pequeños)
Formato apaisado 3:1.
```
small horizontal capsule pill frame, rounded stadium shape, thin luminous double border with subtle tech corner accents, white desaturated glow, empty fully transparent center, straight uniform edges suitable for nine-slice scaling, flat 2D vector game UI asset, cyberpunk HUD, high contrast on pure black background, completely empty center with no icon and no fill inside, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, clean crisp lines
```

### Icono refrescar (sustituye al texto "Refrescar" embutido) — violeta magenta
Cuadrado 1:1, como el set de loot.
```
minimalist neon line icon of two circular arrows chasing each other forming a refresh cycle symbol, sync reload, single glowing violet magenta neon outline, thin uniform stroke, subtle outer glow and bloom, centered, symmetrical, generous padding, flat 2D vector HUD game icon, cyberpunk sci-fi, high contrast on pure black background, single color only, no fill, no frame, no border, no ui panel, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, crisp, clean
```

### Botón grande PELEAR/SALIR (opcional, misma familia que la placa)
Formato apaisado 3:1. Solo si los marcos actuales no convencen.
```
large rectangular sci-fi HUD button frame, bold angular clipped corners with double luminous border and small tech notches, white desaturated glow, empty fully transparent center, straight uniform edges suitable for nine-slice scaling, flat 2D vector game UI asset, cyberpunk, high contrast on pure black background, completely empty center with no icon and no fill inside, no text, no letters, no numbers, no watermark, not a photo, not a 3d render, clean crisp lines
```

### Tintes sugeridos (Image.color sobre el sprite blanco)
- Filas normales: gris azulado apagado `#6A6F8A` con alfa ~0.55.
- Tu tarjeta fija y tu fila si entras al top: morado claro `#B89AFF` (alfa 0.8–1).
- Pill de intentos y botón refrescar: el mismo gris de las filas (el icono pone el color).
- Nº de puesto del podio: lo pinta el código (oro/plata/bronce en `UIFilaRanking`).

---

## Notas de integración
- **Dónde va**: en la pill de intentos de la Arena ("IconoTicket", placeholder violeta
  que crea el menú `Punk Slayer/Arena/Crear cabecera`). Asignar el sprite a mano en el
  Inspector.
- Sugerencia de ruta: `Assets/UI/Loot/ticket_arena.png` (junto al resto del set).
- **Import en Unity**: Texture Type = Sprite (2D and UI), Alpha Is Transparency = ON.
- El mismo arte se reutilizará para la mecánica de tickets-moneda (#53) cuando se haga:
  entrada de recompensa en popup/cofres + pill cartera.
