---
name: pendientes
description: Listar los issues abiertos del juego (bugs, mejoras, ideas) agrupados por versión, opcionalmente filtrados por área, tipo o milestone. Usar cuando David pregunte qué hay pendiente, qué queda para una versión, qué bugs hay de un sistema, o pida ver el tablón o los apuntes.
---

# Ver pendientes

Muestra el estado del tablón de un vistazo. Obtén los issues abiertos:

```powershell
gh issue list --repo davidolivasaunon/Punk-Slayer --state open --limit 100 --json number,title,labels,milestone
```

(Si `gh` no está en el PATH: `& "C:\Program Files\GitHub CLI\gh.exe"`.)

Si David pidió un filtro (un área, un tipo, una versión), aplícalo con `--label` / `--milestone` o filtrando el JSON.

## Formato de salida

Agrupa por milestone en este orden: próxima release (`v0.XX` más baja) → resto de versiones → `Backlog` → sin milestone. Dentro de cada grupo, una tabla compacta:

| # | Título | Tipo | Área |

- El número enlazado a la URL del issue (`https://github.com/davidolivasaunon/Punk-Slayer/issues/N`).
- Tipo = etiqueta bug/mejora/idea; Área = el resto de etiquetas.
- Cierra con una línea de recuento ("7 abiertos: 2 bugs, 3 mejoras, 2 ideas") y, si hay bugs en la próxima release, destácalos — son lo que bloquea la versión.
