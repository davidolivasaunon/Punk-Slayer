---
name: limpia
description: Pasar a limpio las notas en sucio de Notas.md al tablón de GitHub Issues de davidolivasaunon/Punk-Slayer. Usar cuando David diga "pasa a limpio", "limpia las notas", "mira las notas", "he apuntado cosas en las notas", o cualquier variante de que ha escrito algo en Notas.md que hay que volcar al tablón.
---

# Pasar las notas a limpio

David escribe apuntes rápidos y sin formato en `Notas.md` (raíz del proyecto) mientras prueba el juego. Esta skill los convierte en GitHub Issues y deja constancia en el propio archivo.

## Proceso

1. **Lee `Notas.md`** y quédate con las líneas de la sección **📥 Bandeja** (ignora líneas vacías o que sean solo `- `).
   - Si la Bandeja está vacía, dilo y termina.

2. **Comprueba duplicados** antes de crear nada: mira los issues abiertos con
   `& "C:\Program Files\GitHub CLI\gh.exe" issue list --repo davidolivasaunon/Punk-Slayer --state open --limit 100`.
   Si una nota ya está cubierta por un issue existente, no crees otro; márcala como `→ ya estaba: #NN`.

3. **Clasifica y crea cada issue** siguiendo exactamente los criterios de la skill `apunta`
   (léela en `.claude/skills/apunta/SKILL.md`): título imperativo corto, etiqueta de tipo
   (`bug`/`mejora`/`idea`), etiqueta(s) de área (créala con `--color c5def5` si el sistema no
   tiene), y milestone (bug → próxima `v0.XX` abierta; mejora/idea → `Backlog`; si la nota
   menciona versión, esa). Cuerpo con la nota en limpio y **Criterio de cierre** si se puede deducir.
   - Una nota puede contener varias cosas ("arreglar X y de paso añadir Y") → sepáralas en issues distintos.
   - Si una nota es genuinamente incomprensible, déjala en la Bandeja añadiéndole ` ← ¿?` al final y pregunta por ella en la respuesta. No bloquees las demás.

4. **Actualiza `Notas.md`**: mueve cada línea procesada de la Bandeja a **✅ Pasado a limpio**,
   bajo un encabezado `### <fecha de hoy AAAA-MM-DD>` (créalo si no existe), reescrita en limpio
   y terminada en ` → #NN` (o ` → ya estaba: #NN`). Deja la Bandeja con una línea `- ` vacía lista
   para el siguiente apunte.

## Respuesta

Lista compacta con enlace y clasificación por issue creado, igual que la skill `apunta`
("[#NN — Título](url) · `tipo` · `área` · milestone"), más los duplicados detectados y las notas
que quedaron pendientes por incomprensibles. Menciona cualquier decisión dudosa (área nueva,
versión adivinada) para que David pueda corregirla.
