---
name: apunta
description: Apuntar una modificación, bug, mejora o idea del juego como GitHub Issue en davidolivasaunon/Punk-Slayer, clasificada con etiqueta de tipo, etiqueta de área y milestone de versión. Usar siempre que David diga "apunta", "anota", "añade al tablón", "hay que arreglar/cambiar/hacer X", o describa cualquier bug, mejora o idea que quiera registrar para más tarde — aunque no diga la palabra "issue".
---

# Apuntar un issue

El objetivo es capturar el apunte con cero fricción: David está probando el juego y no quiere un interrogatorio. Clasifica con tu mejor criterio, crea el issue y di qué elegiste — cambiar una etiqueta después es un clic, así que adivinar sale barato. Solo pregunta si el apunte es genuinamente incomprensible.

## Clasificación

Del texto del apunte extrae cuatro cosas:

1. **Título**: frase corta imperativa ("Actualizar la UI de la Arena al tema común"), no una copia literal del apunte.

2. **Tipo** (una etiqueta):
   - `bug` — algo roto que no funciona como debería
   - `mejora` — la funcionalidad existe pero puede ir mejor
   - `idea` — algo que no existe todavía, sin compromiso
   - Si dudas entre mejora e idea, pregúntate si la funcionalidad ya existe en el juego: existe → mejora; no existe → idea.

3. **Área** (una o más etiquetas): las etiquetas de área existentes van todas en color `c5def5` (mazmorras, recompensas, investigacion, inventario, cuentas, ui, balance, arte...). Comprueba las actuales con `gh label list` si no estás seguro. Si el apunte pertenece a un sistema que no tiene etiqueta aún, créala sobre la marcha con `--color c5def5 --description "Área: ..."` y menciónalo en la respuesta.

4. **Milestone** (versión):
   - Si David menciona una versión concreta, esa (créala si no existe; el esquema es `v0.XX`).
   - Bugs → la próxima release por defecto (la milestone abierta `v0.XX` más baja; consúltalas con `gh api repos/davidolivasaunon/Punk-Slayer/milestones`).
   - Mejoras e ideas sin urgencia → `Backlog`.

## Crear el issue

```powershell
gh issue create --repo davidolivasaunon/Punk-Slayer --title "..." --label <tipo> --label <área> --milestone "..." --body @'
<lo que describió David, en limpio>

**Criterio de cierre:** <si se puede deducir, qué tiene que ser verdad para tacharlo>
'@
```

- Si `gh` no está en el PATH, usa `& "C:\Program Files\GitHub CLI\gh.exe"`.
- PowerShell 5.1: cuerpos multilínea siempre con here-string `@'...'@` (la comilla de cierre en columna 0).

## Respuesta

Una línea con el enlace y la clasificación, p. ej.: "Apuntado: [#35 — Los cofres deberían brillar más](url) · `idea` · `recompensas` · Backlog". Si tomaste alguna decisión dudosa (área inventada, versión adivinada), dilo para que David pueda corregirla.
