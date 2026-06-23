# Guía: animar personajes de combate con huesos (Punk Slayer)

Esta guía te lleva, **paso a paso y desde cero**, a darle al héroe animaciones de
verdad (idle, ataque, recibir golpe, morir) y conectarlas con el `AnimadorCombate`
que ya tienes. Está pensada para quien **nunca ha riggeado** un personaje.

> El `AnimadorCombate` ya está preparado para esto: cuando un combatiente tiene un
> `Animator` asignado, el código dispara los triggers en el momento exacto y
> **desactiva su deformación procedural** (el squash/stretch), porque ahora la
> "pose" la pone tu clip de animación. El motor sigue encargándose de **moverlo y
> empujarlo** (embestida, retroceso, hit-stop) y de los **números de daño**.

---

## 0) La decisión que tienes que tomar primero

En Unity hay **dos formas** de montar un "muñeco articulado". Cambia bastante el
trabajo, así que elige antes de empezar:

| | **Ruta A — Recortes en UI** | **Ruta B — Huesos 2D (Sprite Skinning)** |
|---|---|---|
| Qué es | Trozos del personaje como `Image` hijas; animas sus transforms | Bones + malla deformable sobre un `SpriteRenderer` |
| Paquete | Ninguno especial (Animator normal) | `com.unity.2d.animation` (ya lo tienes) |
| Espacio | **UI** (tu Canvas actual) ✅ | **Mundo** (NO va sobre un `Image` de Canvas) ⚠️ |
| Deformación | Rígida (los trozos no se doblan) | Real (se curvan brazos, capa, etc.) |
| Integra con tu combate actual | **Directo** | Requiere pasar el combate a mundo (cámara/RenderTexture) |
| Dificultad | Baja | Media |

**⚠️ Lo más importante que nadie te dice:** el *Sprite Skinning* de Unity (lo que
se llama "2D Animation") funciona sobre **`SpriteRenderer` en el mundo**, NO sobre
un `Image` de UI. Si intentas añadir `Sprite Skin` a tu imagen de Canvas, no podrás.

**Recomendación honesta:** empieza por la **Ruta A**. Te deja seguir usando tu
combate UI tal cual, aprendes el flujo de animación (clips, Animator, triggers)
sin pelearte con cámaras, y mi código encaja al 100 %. Cuando lo domines, si
quieres que los miembros se *doblen* de verdad, saltas a la Ruta B.

> Si aun así quieres ir directo a huesos de verdad, salta a la **Ruta B**: te
> explico también cómo, y qué implica el tema del espacio de mundo.

---

## 1) El contrato con el código (esto es común a las dos rutas)

El `AnimadorCombate` espera que tu Animator tenga **3 triggers** con estos nombres
exactos (respeta mayúsculas):

- `Atacar`  → se dispara cuando el personaje **inicia** su golpe.
- `Recibir` → se dispara en el **objetivo** en el momento del impacto.
- `Morir`   → se dispara en el objetivo si **ese golpe lo mata**.

Y un estado **Idle** por defecto (parado/respirando) al que se vuelve solo.

**Tiempos (para que el clip cuadre con el impacto):**

- Desde que se dispara `Atacar` hasta el **impacto** pasan ~**0.18 s**
  (constantes `DURACION_ANTICIPACION` + `DURACION_EMBESTIDA` del script).
- Entre golpe y golpe hay ~**0.35 s** (`RITMO_POR_GOLPE`).

👉 Diseña el clip `Atacar` para que el "momento de contacto" (cuando el arma llega
más lejos) caiga alrededor de **0.18 s** desde el inicio. Si tu clip es más lento,
sube `DURACION_EMBESTIDA` en `AnimadorCombate.cs` para que cuadren.

Lo que **NO** debe hacer el clip: mover/desplazar el **objeto raíz** del personaje.
De eso se encarga el motor (la embestida y el retroceso mueven la raíz). Tus clips
solo animan las **partes/huesos hijos**. Si los pisas, "pelearán" con el motor.

---

## 2) Preparar el arte del héroe nuevo

Da igual la ruta: necesitas el personaje **separado por partes**, cada una en su
propia capa/sprite. Para un humanoide con arma, una buena lista:

- Cabeza
- Torso (pecho)
- Cadera (pelvis) ← suele ser la raíz del esqueleto
- Brazo trasero (puedes hacerlo de 1 pieza, o superior + antebrazo + mano)
- Brazo del arma (superior + antebrazo + mano)
- Arma (¡pieza aparte! es la que más se mueve al atacar)
- Pierna trasera (muslo + pantorrilla + pie)
- Pierna delantera (muslo + pantorrilla + pie)

**Consejos de dibujo:**
- Vista lateral o 3/4 mirando hacia la derecha (el héroe es lado A, a la izquierda,
  mirando al monstruo a la derecha).
- **Solapa** las piezas en las articulaciones (que el hombro tape un poco el brazo)
  para que al girar no aparezcan huecos.
- Dibuja en **pose relajada** (brazos algo separados del cuerpo), no en pose de
  ataque: la pose de ataque la harás tú animando.
- Lienzo centrado y resolución coherente con tus enemigos.

**Herramientas (gratis):** Photopea (online, exporta `.psb`), Krita (`.psd`),
Aseprite (`.aseprite`, ya tienes el importador `com.unity.2d.aseprite`). Para la
Ruta B lo más cómodo es un **`.psb` con cada parte en una capa**.

---

## 3) RUTA A — Recortes en UI (recomendada para empezar)

Mantienes tu combate de Canvas. Aquí los "huesos" son simplemente objetos `Image`
anidados que rotas/mueves.

### 3.1 Montar la jerarquía
1. En tu Canvas, crea un objeto vacío de UI: clic derecho en el panel de combate ▸
   `Create Empty` (será un `RectTransform`). Llámalo **`HeroeRig`**. Colócalo donde
   estaba tu `Heroe`. **Este objeto es el que asignarás a `heroeRect`.**
2. Dentro de `HeroeRig`, crea las partes como `UI ▸ Image` y asígnale a cada una su
   sprite. Anídalas como un esqueleto:
   ```
   HeroeRig            (RectTransform raíz; NO lo animes)
   └── Cadera (Image)
       ├── Torso (Image)
       │   ├── Cabeza (Image)
       │   └── HombroArma (Empty RectTransform)   ← pívot en el hombro
       │       └── BrazoArma (Image)              ← brazo + arma
       ├── PiernaTrasera (Image)
       └── PiernaDelantera (Image)
   ```
3. **Clave de los pívots:** para que un brazo "gire desde el hombro", el punto de
   pívot del `RectTransform` que rota debe estar en la articulación. Lo más fácil:
   crea un vacío (`HombroArma`) colocado en el hombro y mete el `BrazoArma` como
   hijo; al rotar `HombroArma`, el brazo bascula desde ahí. (Alternativa: ajustar el
   campo *Pivot* del RectTransform del brazo a la esquina del hombro.)

### 3.2 Añadir el Animator
4. Selecciona `HeroeRig` ▸ `Add Component` ▸ **Animator**.
5. Crea el controlador: en `Project`, clic derecho ▸ `Create ▸ Animator Controller`,
   llámalo `HeroeAnimator`. Arrástralo al campo *Controller* del Animator.

Sigue en la **sección 5** para crear los clips y los triggers (es común).

---

## 4) RUTA B — Huesos 2D / Sprite Skinning (huesos de verdad)

Da deformación real, pero el personaje vive en el **mundo** (SpriteRenderer), no en
tu Canvas. Para aprender, hazlo en una **escena vacía** y míralo ahí; la integración
con el combate la afinamos después (ver 6.2).

### 4.1 Importar el arte
1. Guarda tu héroe como **`.psb`** con cada parte en una capa. Arrástralo a
   `Assets/` (p. ej. `Assets/Personajes/Heroe/`).
2. Selecciónalo. En el inspector del **PSD Importer**:
   - **Import Mode:** `Individual Sprites (Mosaic)` (empaqueta las capas).
   - **Character Rig:** ✅ actívalo (habilita los datos de esqueleto).
   - **Use Layer Grouping:** opcional, útil si agrupaste capas.
   - Pulsa **Apply**.

### 4.2 Riggear en el Skinning Editor
3. Con el asset seleccionado, pulsa **Sprite Editor** (botón del inspector). En la
   esquina superior izquierda de esa ventana, abre el desplegable y elige
   **`Skinning Editor`**.
4. **Crear huesos** (barra de la izquierda, grupo *Bone*):
   - `Create Bone`: pincha para colocar el hueso raíz en la **cadera**, y sigue
     pinchando para encadenar columna→cabeza. Vuelve a empezar una cadena para cada
     brazo y cada pierna. Crea un hueso para el **arma**.
   - Mantén pocos huesos al principio (cadera, torso, cabeza, 2 brazos, 2 piernas,
     arma). Ya añadirás detalle.
5. **Generar malla** (*Geometry*): pulsa `Auto Geometry` ▸ `Generate For All
   Visible`. Crea la malla deformable de cada parte.
6. **Pesos** (*Weights*): pulsa `Auto Weights` ▸ `Generate For All Visible`. Asocia
   cada vértice al hueso que lo mueve. Como las partes están separadas, suele quedar
   limpio.
7. (Opcional) `Preview Pose`: mueve huesos para comprobar que se doblan bien.
   **Resetea la pose** antes de salir. Pulsa **Apply** y cierra.

### 4.3 Llevarlo a la escena
8. Arrastra el asset del `.psb` a la **jerarquía de una escena**. Unity crea un
   GameObject con `SpriteRenderer`, la **jerarquía de huesos** (objetos hijos) y un
   componente **`Sprite Skin`** (si no aparece: `Add Component ▸ Sprite Skin ▸
   Create Bones`).
9. Esto está en el **mundo**, a escala de unidades (no de píxeles de UI). Para verlo,
   te basta la cámara de la escena.

Sigue en la **sección 5** para los clips y triggers.

---

## 5) Animator: estados, clips y triggers (común a A y B)

### 5.1 Crear los parámetros (triggers)
1. Abre `Window ▸ Animation ▸ Animator`. Selecciona tu personaje para ver su
   controlador.
2. Pestaña **Parameters** (arriba izquierda) ▸ `+` ▸ **Trigger**. Crea tres:
   **`Atacar`**, **`Recibir`**, **`Morir`** (nombres exactos).

### 5.2 Crear los clips
3. Abre `Window ▸ Animation ▸ Animation` (Ctrl+6). Con el personaje seleccionado,
   pulsa **Create** y guarda el primer clip como **`Idle`**.
4. Crea también `Atacar`, `Recibir` y `Morir` (botón de clips ▸ `Create New Clip`).
5. Para cada clip, **graba** (botón rojo) y mueve en el tiempo SOLO las partes/huesos
   hijos (nunca la raíz):
   - **Idle:** 1–1.5 s en bucle. Respiración sutil: sube/baja un pelín el torso, leve
     balanceo. Marca el clip como **Loop Time** ✅ en su inspector.
   - **Atacar:** ~0.3–0.4 s. Anticipación corta (arma atrás) → golpe (arma adelante,
     **el punto más lejano ~0.18 s**) → vuelta. Sin Loop.
   - **Recibir:** ~0.2 s. Encogerse/echar la cabeza atrás un instante. Sin Loop.
   - **Morir:** ~0.5 s. Caer/desplomarse. Sin Loop.

### 5.3 Conectar los estados
6. En la ventana **Animator**, verás los estados creados. Asegura que **Idle** es el
   *Default* (naranja; si no, clic derecho ▸ `Set as Layer Default State`).
7. Transiciones (clic derecho en un estado ▸ `Make Transition`):
   - `Any State → Atacar` con condición **`Atacar`**.
   - `Any State → Recibir` con condición **`Recibir`**.
   - `Any State → Morir` con condición **`Morir`**.
   - `Atacar → Idle`, `Recibir → Idle` (vuelta automática).
   - `Morir` se queda (sin transición de salida).
8. En cada transición **hacia** Atacar/Recibir/Morir: selecciónala y en el inspector
   **desactiva `Has Exit Time`** y baja **`Transition Duration`** a ~0.02–0.05 (que
   dispare al instante). En `Atacar → Idle` y `Recibir → Idle`, **deja `Has Exit
   Time` activado** (vuelve solo al acabar).

---

## 6) Conectar con el AnimadorCombate

### 6.1 Ruta A (UI)
1. En el objeto que tiene el `AnimadorCombate`, asigna:
   - **Heroe Rect** → `HeroeRig` (el `RectTransform` raíz).
   - **Heroe Animator** → el `Animator` de `HeroeRig`. ← esto activa el rig.
   - **Heroe Imagen** → opcional (déjalo vacío, o ponle el `Torso` si quieres que el
     destello al recibir tiña el cuerpo).
2. Dale a **Probar**. El héroe debería **lanzarse** hacia el monstruo (lo mueve el
   motor) mientras **swinguea el arma** (lo hace tu clip), congelar el contacto
   (hit-stop) y volver. El squash procedural queda desactivado solo en él.
3. Repite con el monstruo si también lo riggeas (**Monstruo Rect/Animator**).

### 6.2 Ruta B (mundo) — nota importante
El rig vive en el mundo, así que **no** se verá dentro del Canvas por sí solo.
Opciones, de menos a más curro:
- **Aprender ahora:** míralo en una escena aparte (no lo conectes todavía).
- **Integrarlo después (lo hacemos juntos):** o pasamos el combate a mundo con una
  cámara ortográfica + números en world-space, o renderizamos esa cámara a una
  `RenderTexture` que pintas en un `RawImage` del Canvas. Avísame y te preparo el
  componente de posicionamiento en mundo (equivalente al de UI).

Aun así puedes **probar los triggers ya**: asigna el `Animator` del rig a *Heroe
Animator* y deja *Heroe Rect* vacío. Verás dispararse `Atacar/Recibir/Morir` al
ritmo del combate (el movimiento lo lleva el propio clip).

---

## 7) Checklist y problemas típicos

- [ ] Los triggers se llaman EXACTAMENTE `Atacar`, `Recibir`, `Morir`.
- [ ] **Idle** es el estado por defecto y tiene **Loop Time**.
- [ ] Las transiciones a Atacar/Recibir/Morir tienen **Has Exit Time = OFF**.
- [ ] Los clips animan **partes/huesos**, nunca la **raíz** del personaje.
- [ ] El "contacto" del clip `Atacar` cae ~0.18 s (si no, ajusta `DURACION_EMBESTIDA`).
- [ ] (Ruta A) `Heroe Rect` = la raíz; `Heroe Animator` = su Animator.

**"Se mueve pero no ataca"** → falta asignar el `Animator`, o los triggers están mal
escritos, o la transición tiene `Has Exit Time` activado (tarda en disparar).

**"El personaje se va de sitio / da saltos raros"** → tu clip está animando la raíz;
anima solo los hijos.

**"No puedo añadir Sprite Skin a mi imagen de UI"** → correcto, es Ruta B (mundo);
el Sprite Skinning no va sobre `Image`. Usa Ruta A o pasa a mundo.

**"El brazo gira desde el centro y no desde el hombro"** → coloca el pívot en la
articulación (objeto `HombroArma` vacío en el hombro, con el brazo como hijo).

---

## 8) Dónde tocar los tiempos (en `AnimadorCombate.cs`)

Bloque de constantes arriba del script:
- `RITMO_POR_GOLPE` — separación entre golpes.
- `DURACION_ANTICIPACION` + `DURACION_EMBESTIDA` — cuándo cae el impacto (~0.18 s).
- `DURACION_HITSTOP` — cuánto "congela" el contacto.

Cuando tengas un rig montado y quieras integrarlo de verdad (sobre todo si vas por
la Ruta B), dímelo y seguimos con el posicionamiento en mundo / números.

---

## 9) PILOTO: monstruo por Ruta B (huesos de verdad, paso a paso)

Esta sección es el camino **real y probado** para estrenarte con la Ruta B usando el
**monstruo** como conejillo de indias (si te gusta, luego migras el héroe igual).
Lo bueno: el monstruo ya es **una sola imagen**, y el Skinning Editor permite poner
huesos y malla **sobre un único sprite** — no hace falta recortar el arte en capas.
La malla deformable es justo lo que hace que se vea "más limpio" que los recortes
rígidos de UI.

> **Reparto del trabajo.** El puente mundo→UI y el andamiaje ya están en código:
> `Assets/Scripts/RigMundoEnUI.cs` y el menú
> `Punk Slayer ▸ Crear set Ruta B (mundo→UI) para Monstruo`. Lo único manual es el
> **rigging en el Skinning Editor** (pasos 9.2–9.3): eso es una ventana gráfica de
> Unity y se hace con el ratón. Aquí va con todo detalle.

### 9.1 Preparar el sprite del monstruo para riggear
1. Elige el PNG del monstruo que quieras usar (p. ej. uno de
   `Assets/Resources/Enemigos/...` o `Assets/UI/PruebasMazmorra/Monstruo.png`).
   Para no liarte, **duplica** el PNG a una carpeta de trabajo, p. ej.
   `Assets/Personajes/Monstruo/Monstruo.png`.
2. Selecciona el PNG. En el inspector (Import Settings):
   - **Texture Type:** `Sprite (2D and UI)`.
   - **Sprite Mode:** `Single`.
   - **Pixels Per Unit:** 100 (deja el valor por defecto; controla el tamaño en mundo).
   - **Mesh Type:** `Full Rect`.
   - Pulsa **Apply**.

> Si en vez de un PNG plano quisieras partes que se solapen bien (como el héroe),
> usarías un `.psb` con capas y el PSD Importer (`Import Mode: Individual Sprites
> (Mosaic)` + `Character Rig` ✅). Para el piloto del monstruo **no hace falta**.

### 9.2 Riggear en el Skinning Editor (la parte manual)
3. Con el sprite seleccionado, pulsa **Sprite Editor** (botón del inspector). Arriba
   a la izquierda de esa ventana, abre el desplegable y elige **`Skinning Editor`**.
4. **Crear huesos** (panel izquierdo, grupo *Bone* ▸ `Create Bone`):
   - Para un bicho sencillo, una cadena corta basta. Ejemplo para algo con "cuerpo y
     cabeza": pincha en la base (raíz) → arrastra hacia arriba para el cuerpo →
     suelta → sigue hasta la cabeza. Si tiene brazos/tentáculos, arranca una cadena
     nueva desde el cuerpo para cada uno.
   - **Empieza con POCOS huesos** (3–5). Siempre puedes añadir luego.
5. **Generar la malla** (grupo *Geometry* ▸ `Auto Geometry` ▸ `Generate For All
   Visible`). Crea la malla deformable. Deja los valores por defecto la primera vez.
6. **Pesos automáticos** (grupo *Weights* ▸ `Auto Weights` ▸ `Generate For All
   Visible`). Asocia cada vértice al hueso que lo mueve.
7. **Comprobar** (botón `Preview Pose`, el del muñeco): mueve los huesos y mira que
   se doble bien. ⚠️ **Resetea la pose** (Reset Pose) antes de salir, o se guardará
   torcido. Pulsa **Apply** y cierra la ventana.

### 9.3 Montar el set en la escena (con el atajo de código)
8. Abre tu escena de combate. En la Hierarchy, selecciona el **RectTransform del
   panel de combate** (donde antes estaba la imagen del monstruo).
9. Menú **`Punk Slayer ▸ Crear set Ruta B (mundo→UI) para Monstruo`**. Esto crea:
   - `CamaraRig_Monstruo` — cámara ortográfica con fondo transparente, apartada en
     el mundo (en x≈2000) para no captar nada más.
   - `RigMonstruo (suelta aquí…)` — un objeto vacío en el mundo, junto a la cámara.
   - `MonstruoRig` — un `RawImage` en tu Canvas con el componente **RigMundoEnUI**
     ya cableado a la cámara.
10. **Arrastra tu sprite riggeado** (el PNG del paso 9.2) desde Project a la Hierarchy
    **como hijo de `RigMonstruo (suelta aquí…)`**. Al soltarlo, Unity crea un
    `SpriteRenderer` + la jerarquía de huesos + un componente **`Sprite Skin`** (si no
    aparece el Sprite Skin: selecciónalo ▸ `Add Component ▸ Sprite Skin ▸ Create
    Bones`). Ponle posición local **(0,0,0)** para centrarlo frente a la cámara.
11. **Encuadra la cámara:** selecciona `CamaraRig_Monstruo` y baja/sube su
    **Orthographic Size** hasta que el monstruo llene bien el recuadro. (Verás el
    encuadre en la vista de cámara o, en Play, dentro del RawImage.)

### 9.4 Animator: clips y triggers
12. Selecciona el sprite riggeado (el del Sprite Skin) ▸ `Add Component ▸ Animator`.
13. Crea un Animator Controller (`Project ▸ Create ▸ Animator Controller`,
    p. ej. `MonstruoAnimator`) y asígnalo al campo *Controller*.
14. Sigue la **sección 5** de esta guía para crear los clips `Idle/Atacar/Recibir/
    Morir`, los triggers `Atacar/Recibir/Morir` y las transiciones. **Anima moviendo
    los HUESOS hijos**, nunca el objeto raíz del sprite (a la raíz la mueve el motor).

### 9.5 Enchufarlo al combate
15. Selecciona el objeto que tiene el **`AnimadorCombate`** y asigna:
    - **Monstruo Rect** → `MonstruoRig` (el RawImage). ← el motor lo mueve.
    - **Monstruo Animator** → el `Animator` del sprite riggeado. ← activa el rig.
    - **Monstruo Imagen** → **déjalo vacío**. Con rig, el "recibir/morir" lo pone el
      clip; el destello/desvanecido de la antigua Image ya no se usa.
16. Dale a **Probar pelea**. El monstruo debería deslizarse al embestir (lo mueve el
    motor) mientras su clip lo anima, y reaccionar/morir con sus clips. El squash
    procedural queda desactivado solo en él (lo decide `AnimadorCombate` al ver que
    tiene Animator).
17. Si te convence → repite TODO con el héroe (mismos pasos; el menú es para el
    monstruo, pero puedes duplicar el set a mano o pídeme un menú equivalente para el
    héroe y te lo añado).

### 9.6 Problemas típicos de la Ruta B
- **El RawImage sale en negro (no transparente):** es el tema clásico de URP con
  RenderTextures. Comprueba que `CamaraRig_Monstruo` tiene *Background Type* = `Solid
  Color` con **alfa 0**. Si aun así el fondo tapa, en el `Universal Renderer Data`
  desactiva efectos que fuercen opacidad, o avísame y ajustamos el formato del RT.
- **No veo nada en el RawImage:** ¿el sprite riggeado está **frente** a la cámara
  (misma x/y que el ancla, z=0) y dentro del *Orthographic Size*? ¿La cámara tiene el
  *RigMundoEnUI* cableado (campo *Camara Rig*)?
- **Se ve pixelado/borroso:** sube *Super Muestreo* a 2–3 en el componente
  `RigMundoEnUI` del RawImage.
- **El monstruo "tiembla" o no se dobla:** repasa los *Auto Weights*; con un solo
  sprite a veces conviene repartir pesos a mano en las articulaciones.
- **"No me sale el botón del menú":** asegúrate de que Unity ha recompilado
  (`ConstructorRigMundoUI.cs` está en `Assets/Scripts/Editor/`).
