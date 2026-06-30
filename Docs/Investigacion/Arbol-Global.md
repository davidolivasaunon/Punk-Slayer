# Árbol de Investigación — GLOBAL ("La Red")

> Documento de DISEÑO de contenido, ya VOLCADO en código.

> **Estado (cimientos implementados 2026-06-30):** el árbol se genera por reglas en
> `ConstructorArbolInvestigacion.ConstruirArbolGlobal()` (menú *Punk Slayer/
> Investigación/Reescribir SOLO el árbol Global*). Cableados: DPS/DPC/Oro,
> vida boss (factor propio), coste héroes, crítico (prob/daño), autoclicker,
> clic %DPS, horas offline, coste/tiempo de investigación. **INERTES hasta la 2ª
> pasada** (existen como nodos pero no hacen nada): enemigos por oleada, mult.
> ganancia offline, intentos de mazmorra.

## 1. Identidad y tema
**Rol:** columna vertebral de la campaña idle, montada como **constelación de 8
ANILLOS concéntricos** ("Capas de la Red"). Cada anillo repite las mejoras núcleo
(DPS/DPC/Oro) pero más potentes, caras y lentas, y va introduciendo ramas nuevas.
Entre anillo y anillo hay un **nodo-puerta "Overclock vN.0"** (efecto `Ninguno`)
que exige el anillo anterior completo. Fantasía: sobre-explotar el sistema.

**Longevidad objetivo:** que **no se complete en un mes**. Con el escalado de
abajo, el Global solo suma **~45–55 días de carril continuo** (y el carril es
único en todo el juego, así que el calendario real es parecido).

## 2. Decisiones de balance (cerradas)
- **Vida de bosses:** boss = **20×** mob. Amuleto −75% (bucket propio, cap 0.90).
  Investigación = **factor multiplicativo SEPARADO**, cap **0.50**. Full: `20 ×
  0.25 × 0.50 = 2,5×`. Se reparte en **5 nodos × 5 niveles × 2%**.
- **Reducir tiempo de investigación:** cap **0.50**, repartido (5 nodos).
- **Reducir coste de investigación:** cap **0.50**, repartido (5 nodos).
- **Intentos de mazmorra:** tope **5** (base 3 +2), en 2 nodos de 1 nivel caros.
- **Crítico:** solo afecta al **clic (DPC)**, no al DPS idle.
- **Esquirlas de Prestigio:** NO van aquí (irán al árbol de Habilidades).

## 3. Efectos y coste de cableado (priorizado)
| Rama | Efecto motor | Estado | Coste | Nota de cableado |
|---|---|---|---|---|
| DPS | `MultiplicadorDpsGlobal` | ✅ | — | sin tope |
| DPC | `MultiplicadorDpcGlobal` | ✅ | — | sin tope |
| Oro | `MultiplicadorOroGlobal` | ✅ | — | sin tope |
| Coste héroes | `ReduccionCosteHeroes` | ✅ | — | cap 0.99 compartido con amuletos |
| Vida boss | `ReduccionVidaJefe` (re-cablear) | ⚠️ | **BAJO** | separar bucket de investigación → factor propio multiplicativo cap 0.50 |
| Prob. crítico | `ProbCriticoClic` *(nuevo)* | ⚠️ | **BAJO** | sumar en `RecalcularTodo` a `probabilidadCriticoClickActual` (ya clampado 0..1) |
| Daño crítico | `DanoCriticoClic` *(nuevo)* | ⚠️ | **BAJO** | sumar a `multiplicadorCriticoClickActual` (ya `Max(1,…)`) |
| Autoclicker | `AutoClickPasivo` *(nuevo)* | ⚠️ | **BAJO** | sumar a `autoClicksPorSegundo` (acumulador ya existe) |
| Clic gana % DPS pasivo | `ClicPorcentajeDpsPasivo` *(nuevo)* | ⚠️ | **BAJO** | sumar a `porcentajeDpsGlobalAlClick` (ya existe) |
| +Horas offline | `HorasOfflineExtra` *(nuevo)* | ⚠️ | **BAJO** | sumar a `bonusHorasMaximasOffline` (ya existe) |
| Coste investigación | `ReduccionCosteInvestigacion` *(nuevo)* | ⚠️ | **BAJO** | en `CalcularCosteSiguiente`, factor `1−min(Σ,0.5)`; **excluir el propio nodo** |
| Tiempo investigación | `ReduccionTiempoInvestigacion` *(nuevo)* | ⚠️ | **BAJO** | en `DuracionSiguienteSegundos`, factor `1−min(Σ,0.5)`; **excluir el propio nodo** |
| Mult. ganancia offline | `MultiplicadorGananciaOffline` *(nuevo)* | ⚠️ | MEDIO | tocar el cálculo de recompensa offline |
| Enemigos por oleada | `ReduccionPunksParaJefe` *(nuevo)* | ⚠️ | MEDIO | `PUNKS_PARA_JEFE` (const=10) → valor calculado `10 − Σ`, clamp mín **2** |
| Intentos mazmorra | `IntentosMazmorraExtra` *(nuevo)* | ⚠️ | MEDIO | `MAX_INTENTOS_MAZMORRA` (const=3) → `3 + Σ`, clamp máx **5** |

**Orden sugerido de implementación:** (1) los 6 BAJOS que solo suman a acumuladores
ya existentes; (2) re-cableo de vida boss; (3) coste/tiempo investigación; (4) los
MEDIOS (offline, enemigos por oleada, intentos).

## 4. Reglas de escalado por anillo
Radios "núcleo" (DPS/DPC/Oro) y la mayoría de ramas:
- `nivelMax = 5` · `modoCoste = Exponencial` · `factorCoste = 1.5` · `factorDur = 1.6`
- **Por anillo `d` (1..8):** `costeBase(d) = base × 2.5^(d-1)` · `durBase(d) = base × 2.2^(d-1)`
- **DPS/DPC/Oro (núcleo):** cada nodo MULTIPLICA de verdad. `valorPorNivel =
  objetivo^(1/5)` con `objetivo = 2.0 + 0.5·(d-1)` → A1 ×2 (el primer nodo dobla),
  A2 ×2.5, A3 ×3 … A8 ×5.5. Maxeado, solo la rama DPS aporta ~×50.000.

Nodos especiales:
- **Puertas Overclock:** `Ninguno`, `nivelMax 1`. `prereq = [los radios núcleo del
  anillo]` con `nivelRequeridoPrereq = 5`.
- **Enemigos por oleada / Intentos:** `nivelMax 1`. Curva propia, muy cara al final.

### Valores base por rama (anillo 1 = ×1; escalar con las reglas de arriba)
| Rama | efecto | modo | valor/nv | nvMax | costeBase₁ | durBase₁(s) | cap propio |
|---|---|---|---|---|---|---|---|
| DPS | DpsGlobal | Mult | ValorCore(d) | 5 | 12 | 150 | — |
| DPC | DpcGlobal | Mult | ValorCore(d) | 5 | 12 | 150 | — |
| Oro | OroGlobal | Mult | ValorCore(d) | 5 | 10 | 120 | — |
| Vida boss | ReduccionVidaJefe | Adit | 0.02 | 5 | 20 | 300 | 0.50 |
| Prob. crít | ProbCriticoClic | Adit | 0.015 | 5 | 16 | 400 | (clamp motor) |
| Daño crít | DanoCriticoClic | Adit | 0.15 | 5 | 16 | 400 | — |
| Autoclicker | AutoClickPasivo | Adit | 0.20 | 5 | 18 | 450 | — |
| Coste héroes | ReduccionCosteHeroes | Adit | 0.01 | 5 | 20 | 360 | 0.99 (compart.) |
| Coste invest | ReduccionCosteInvestigacion | Adit | 0.02 | 5 | 24 | 600 | 0.50 |
| Tiempo invest | ReduccionTiempoInvestigacion | Adit | 0.02 | 5 | 30 | 700 | 0.50 |
| Clic %DPS | ClicPorcentajeDpsPasivo | Adit | 0.02 | 5 | 22 | 500 | — |
| Horas offline | HorasOfflineExtra | Adit | 1.0 (h) | 5 | 20 | 500 | — |
| Mult offline | MultiplicadorGananciaOffline | Adit | 0.05 | 5 | 26 | 600 | — |
| Enemigos/oleada | ReduccionPunksParaJefe | Adit | 1 (punk) | 1 | 100 (×2.8/anillo) | 1200 (×2.2/anillo) | mín 2 punks |
| Intentos mazm. | IntentosMazmorraExtra | Adit | 1 | 1 | 8000 (A6) / 30000 (A8) | 7200 / 18000 | máx 5 |

## 5. EL MAPA — qué hay en cada anillo
Tier en números romanos. ✅ = efecto ya cableado · ⚠️ = requiere cableado.

| Rama | A1 | A2 | A3 | A4 | A5 | A6 | A7 | A8 | total |
|---|:--:|:--:|:--:|:--:|:--:|:--:|:--:|:--:|:--:|
| DPS ✅ | I | II | III | IV | V | VI | VII | VIII | 8 |
| DPC ✅ | I | II | III | IV | V | VI | VII | VIII | 8 |
| Oro ✅ | I | II | III | IV | V | VI | VII | VIII | 8 |
| Enemigos/oleada ⚠️ | I | II | III | IV | V | VI | VII | VIII | 8 (10→2) |
| Vida boss ⚠️ | – | I | II | III | IV | V | – | – | 5 (−50%) |
| Prob. crít ⚠️ | – | I | – | II | – | III | – | IV | 4 |
| Daño crít ⚠️ | – | – | I | – | II | – | III | – | 3 |
| Autoclicker ⚠️ | – | I | – | II | – | III | – | IV | 4 |
| Coste héroes ✅ | – | – | I | – | II | – | III | – | 3 |
| Coste invest ⚠️ | – | – | I | II | III | IV | V | – | 5 (−50%) |
| Tiempo invest ⚠️ | – | – | – | I | II | III | IV | V | 5 (−50%) |
| Clic %DPS ⚠️ | – | – | – | I | – | – | II | – | 2 |
| Horas offline ⚠️ | – | – | – | – | I | – | II | – | 2 |
| Mult offline ⚠️ | – | – | – | – | – | I | – | II | 2 |
| Intentos mazm. ⚠️ | – | – | – | – | – | I | – | II | 2 (3→5) |
| **nodos/anillo** | **4** | **7** | **8** | **10** | **10** | **11** | **10** | **9** | |
| **Overclock** | →v2 | →v3 | →v4 | →v5 | →v6 | →v7 | →v8 | fin | 7 |

**Total: 77 nodos** (1 raíz + 69 de rama + 7 puertas).

Posición (Opción B, carriles por tema): `fila = 2·anillo − 1` para las ramas, las
puertas Overclock en `fila = 2·anillo` (se pintan como barra ancha centrada), raíz
en (col 0, fila 0). Columna por rama (izquierda→derecha, agrupadas):
`DPS 0, DPC 1, Crít% 2, CrítD 3, Auto 4, Clic%DPS 5` (ofensiva) ·
`Oro 6, CosteHéroes 7, CosteInv 8, TiempoInv 9` (economía) ·
`VidaBoss 10, Enemigos 11, HorasOff 12, MultOff 13, Intentos 14` (utilidad).
El panel dibuja conectores verticales por columna; las puertas son barras.

## 6. Anillos 1 y 2 expandidos (ejemplo concreto, resto = aplicar reglas §4)
**Raíz**
| id | nombre | efecto | modo | valor | nvMax | costeBase | durBase(s) | prereq |
|---|---|---|---|---|---|---|---|---|
| `g_root` | Núcleo Central | DpsGlobal | Mult | 1.1487 (×2) | 5 | 10 | 120 | — |

**Anillo 1** (prereq `g_root` (1)) — costeBase ×1, durBase ×1
| id | nombre | efecto | modo | valor | nvMax | costeBase | durBase(s) |
|---|---|---|---|---|---|---|---|
| `g_dps_1` | Sobrecarga de Daño I | DpsGlobal | Mult | 1.1487 (×2) | 5 | 12 | 150 |
| `g_dpc_1` | Pulso de Clic I | DpcGlobal | Mult | 1.1487 (×2) | 5 | 12 | 150 |
| `g_oro_1` | Saqueo de Datos I | OroGlobal | Mult | 1.1487 (×2) | 5 | 10 | 120 |
| `g_enem_1` | Cribado de Punks I | ReduccionPunksParaJefe | Adit | 1 | 1 | 100 | 1200 |
| `g_oc_1` | **Overclock v2.0** | Ninguno | — | 0 | 1 | 150 | 1800 |
*(`g_oc_1`: prereq `g_dps_1,g_dpc_1,g_oro_1` (5))*

**Anillo 2** (prereq `g_oc_1` (1)) — costeBase ×2.5, durBase ×2.2
| id | nombre | efecto | modo | valor | nvMax | costeBase | durBase(s) |
|---|---|---|---|---|---|---|---|
| `g_dps_2` | Sobrecarga de Daño II | DpsGlobal | Mult | 1.2011 (×2.5) | 5 | 30 | 330 |
| `g_dpc_2` | Pulso de Clic II | DpcGlobal | Mult | 1.2011 (×2.5) | 5 | 30 | 330 |
| `g_oro_2` | Saqueo de Datos II | OroGlobal | Mult | 1.2011 (×2.5) | 5 | 25 | 264 |
| `g_vboss_1` | Rompe-Firewalls I | ReduccionVidaJefe | Adit | 0.02 | 5 | 50 | 660 |
| `g_critp_1` | Algoritmo Crítico I | ProbCriticoClic | Adit | 0.015 | 5 | 40 | 880 |
| `g_auto_1` | Macro Automática I | AutoClickPasivo | Adit | 0.20 | 5 | 45 | 990 |
| `g_enem_2` | Cribado de Punks II | ReduccionPunksParaJefe | Adit | 1 | 1 | 280 | 2640 |
| `g_oc_2` | **Overclock v3.0** | Ninguno | — | 0 | 1 | 375 | 3960 |

A partir de aquí, cada anillo `d` toma estas mismas ramas (según el mapa §5) con
`costeBase = base × 2.5^(d-1)` y `durBase = base × 2.2^(d-1)`.

## 7. Estimación de duración (confirmación de longevidad)
Σ por nodo de 5 niveles = `durBase × 15.81`. Solo los radios núcleo (DPS/DPC/Oro,
24 nodos) ya suman **~30 días** de carril; con el resto de ramas, el Global queda
en **~45–55 días continuos**. Como el carril es único y la investigación corre
también offline, el calendario real es similar → **no se completa en un mes** ✅.

**Perillas para afinar sin tocar contenido:** `durBase₁`, el multiplicador de
tiempo por anillo (2.2) y `factorDur` (1.6). Subirlos alarga; bajarlos acorta.

## 8. Decisiones cerradas
1. **Mult. de Núcleos de la mazmorra:** FUERA del Global. Si se mete, será en otro
   árbol o más adelante.
2. **Capstone final:** no hay nodo único de cierre. El árbol queda **abierto a
   ampliar con más anillos** (9+) en el futuro sin rehacer nada.
3. **Curva de Núcleos:** se deja como está (`50 base × 1.18/nivel, 3 runs/día`) y se
   afina con datos reales en el juego.

## 9. Filosofía de economía (intención de diseño)
Objetivo del usuario: **a diario puedes hacer varias investigaciones, pero te
quedas sin Núcleos antes de fin de día** (moneda-limitado de día), y conforme
avanzas el muro se transforma en TIEMPO (los nodos profundos tardan horas/días en
el carril único). La curva actual ya lo cumple:

| Nivel de mazmorra barrido | Núcleos/día (3 runs) | con intentos a 5 |
|---|---|---|
| 1 | ~150 | ~250 |
| 3 | ~209 | ~348 |
| 5 | ~291 | ~485 |
| 10 | ~665 | ~1.109 |
| 15 | ~1.522 | ~2.537 |
| 20 | ~3.482 | ~5.803 |

Coste por niveles de un nodo (early): Anillo 1 (costeBase 12) → 12/18/27/40/61
(con ~150/día haces 4–5 niveles y te quedas seco); Anillo 2 (costeBase 30) →
30/45/68/101/152 (3–4 niveles/día). **Moneda-limitado de día, tiempo-limitado al
final.**

Perillas de economía: `nucleosBase` (más niveles/día desde el inicio),
`nucleosFactor` (ingreso crece más rápido con la profundidad de mazmorra),
intentos 3→5 (+66% ingreso diario, ya cubierto por la rama "Intentos mazm.").
