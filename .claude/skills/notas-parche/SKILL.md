---
name: notas-parche
description: Generar las notas de parche de una versión del juego (vX.XX) a partir de los issues cerrados de su milestone en GitHub y los commits del repo, clasificadas en Novedades/Cambios/Arreglos, en el tono y formato ya establecido. Usar cuando David diga "genera las notas de parche", "notas de la versión", "changelog de vX.XX", o invoque /notas-parche.
---

# Notas de parche

El objetivo es que cada ejecución re-derive TODO desde GitHub y git — nunca de lo que recuerdes de conversaciones anteriores sobre esta versión. Es lo que evita el problema que tenía el chat viejo (memoria desincronizada). Los datos concretos ("qué cambió exactamente") no salen del título del issue: salen del **body** (suele traer un "Criterio de cierre") y del **comentario de cierre** que deja la skill [[tacha]] (ahí queda "qué lo arregló"). Sin esos dos, las notas quedan genéricas — profundiza si hace falta.

## 1. Identificar la versión

`ARGUMENTS` trae la versión (`v0.21`, `0.21`, `21`...). Normalízala a `vX.XX`. Si viene vacía, pregunta cuál — no asumas la milestone abierta sin confirmar, puede haber más de una.

```powershell
gh api repos/davidolivasaunon/Punk-Slayer/milestones --jq '.[] | "\(.number)\t\(.title)\t\(.created_at)\t\(.state)"'
```

(Si `gh` no está en el PATH: `& "C:\Program Files\GitHub CLI\gh.exe"`.)

Necesitas el `created_at` de la milestone objetivo: es el corte aproximado desde el que se cuentan los commits (mismo criterio que [[releases-proceso]] usa para el changelog).

## 2. Reunir material fuente

**Issues cerrados de la milestone** (con body — ahí está el criterio de cierre):

```powershell
gh issue list --repo davidolivasaunon/Punk-Slayer --state closed --milestone "vX.XX" --json number,title,labels,body
```

**Comentario de cierre de cada uno** (donde tacha deja la causa/arreglo):

```powershell
gh issue view N --repo davidolivasaunon/Punk-Slayer --json comments --jq '.comments[].body'
```

**Commits desde el corte**, para pillar cambios sueltos sin issue asociado:

```powershell
git log --oneline --since="<created_at de la milestone>"
```

Los commits que ya referencian un issue cerrado (sufijo `(#N)`) no se listan aparte — son la MISMA entrada, el commit solo aporta detalle técnico si el issue se quedó corto. Los que no referencian ningún issue van sueltos, clasificados por su prefijo convencional (`feat`→Novedades o Cambios, `fix`→Arreglos, `chore`→normalmente se omite salvo que el jugador note el cambio).

## 3. Clasificar

Mapeo directo por la etiqueta de tipo del issue:

| Etiqueta | Sección |
|---|---|
| `idea` (no existía) | ✨ Novedades |
| `mejora` (ya existía, cambia) | 🔧 Cambios |
| `bug` | 🐛 Arreglos |

Omite una sección entera si queda vacía (no fuerces las tres si una versión no tuvo, p. ej., arreglos).

## 4. Redactar cada línea

Formato: `- <emoji de área> **<palabra clave>**: <frase corta pero CONCRETA de qué se ve/qué hace ahora>`.

Nada de "se ha mejorado X" a secas — di el QUÉ: qué aspecto tiene, qué botón aparece, qué dejó de pasar. Saca ese detalle del body/criterio de cierre y del comentario de cierre, no inventes ni te quedes en el título pelado.

Emoji por área (para que el jugador reconozca el sistema de un vistazo entre versiones — mantén el mismo emoji siempre para la misma área):

| Área | Emoji |
|---|---|
| arena | 🟣 |
| cuentas | 👤 |
| recompensas | 🎁 |
| amuletos | 🔮 |
| inventario | 🎒 |
| mazmorras | ⚔️ |
| investigacion | 🧬 |
| habilidades | ⚡ |
| heroes | 🦸 |
| ui | 🎨 |
| arte | 🖌️ |
| balance | ⚖️ |
| audio | 🔊 |
| progresion | 📈 |
| gremios | 🤝 |

Si un issue tiene varias etiquetas de área, usa la más central al cambio. Si no tiene ninguna (o es un commit suelto), elige el emoji que mejor represente el cambio a ojo.

## 5. Plantilla final

Calca la estructura de `Docs/NotasVersion/v0.20.md` si existe (o la que David haya pasado como ejemplo en el chat):

```markdown
# Punk Slayer vX.XX — <subtítulo de 2-4 palabras que resuma el tema fuerte de la versión> <emoji del tema>

¡Nueva versión para probar! Progreso a salvo en la nube. Feedback siempre bienvenido 🙌

## ✨ Novedades
- ...

## 🔧 Cambios
- ...

## 🐛 Arreglos
- ...

---

### ⚠️ Cómo instalar (Android)
1. Descarga el `PunkSlayer.apk` de abajo.
2. Android pedirá permiso para **"instalar de orígenes desconocidos"** → acéptalo.
3. Si salta Play Protect, dale a *"Instalar de todos modos"* (normal fuera de la Store).

¿Bug o algo raro? ¡Contádmelo! 🙌
```

El subtítulo del título es el único punto donde hace falta tu criterio editorial: identifica qué issue tuvo más peso/visibilidad para el jugador (normalmente el que más líneas ocupa en Novedades) y resume ahí el tema de la versión, como "Arena renovada" en v0.20. Dilo explícitamente al presentar el resultado por si David quiere cambiarlo.

## 6. Guardar

Escribe el archivo en `Docs/NotasVersion/vX.XX.md` (crea la carpeta si no existe). Pega también el contenido en el chat para revisión rápida — esta skill NO cierra la milestone ni publica nada, solo redacta; el resto del proceso de sacar versión sigue en [[releases-proceso]].
