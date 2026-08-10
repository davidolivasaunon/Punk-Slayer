---
name: tacha
description: Cerrar (tachar) un issue de GitHub del juego cuando algo ya está arreglado o implementado. Usar cuando David diga "tacha", "ya está arreglado", "ya lo hice", "cierra lo de..." — con número de issue o con una descripción de qué era.
---

# Tachar un issue

## Identificar cuál

- Si David da el número (`#34`, "el 34"), usa ese.
- Si describe el issue ("lo de la UI de la arena"), busca entre los abiertos con `gh issue list --repo davidolivasaunon/Punk-Slayer --state open --json number,title,labels` y elige la coincidencia clara. Si hay varias plausibles, pregunta cuál; no cierres a ciegas.

(Si `gh` no está en el PATH: `& "C:\Program Files\GitHub CLI\gh.exe"`.)

## Cerrar

Antes de cerrar a mano, considera: si el arreglo se está commiteando en esta misma sesión, es mejor poner `fixes #N` en el mensaje del commit — GitHub cierra el issue solo al hacer push y queda ligado al código exacto que lo arregló. Ofrécelo si hay un commit inminente.

Para cierre manual:

```powershell
gh issue close N --repo davidolivasaunon/Punk-Slayer --comment "..."
```

En el comentario, deja una línea con la causa o qué lo arregló si se sabe por el contexto de la sesión — es lo que evita reinvestigar si el bug reaparece. Si no hay contexto, ciérralo sin comentario.

Responde confirmando: "Tachado: #34 — <título>" y, si quedan issues abiertos en el mismo milestone, cuántos quedan.
