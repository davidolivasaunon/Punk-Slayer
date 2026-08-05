#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────────────────────
// CONSTRUCTOR DEL ÁRBOL DE INVESTIGACIÓN  (utilidad de EDITOR)
// · Con un clic genera lo tedioso de cablear a mano:
//     1) PREFAB de nodo (UINodoInvestigacion) con icono, nombre, nivel, coste,
//        botón (toda la tarjeta es el botón) y velo de "bloqueado", ya cableados.
//     2) PREFAB de línea (Image fino, anclas/pivote al centro).
//     3) ÁRBOL-DIAMANTE de ejemplo (6 nodos) escrito en el GestorInvestigacion.
//     4) Asigna prefabNodo/prefabLinea en todos los UIPanelInvestigacion de la escena
//        y rellena los valores de recompensa de la mazmorra de Núcleos si están a 0.
// · Los prefabs se guardan en Assets/Prefabs/Investigacion/.
// · Reejecutarlo sobrescribe los prefabs y REESCRIBE el árbol (FUSIÓN por categoría:
//   solo reemplaza los nodos de la categoría generada; conserva los demás árboles).
//
// ── PARA AÑADIR UN ÁRBOL NUEVO (p.ej. Heroe) ────────────────────────────────────
//   1) Escribe un ConstruirArbolXxx() que devuelva NodoData[] con categoria=Heroe e
//      ids con SU prefijo propio (p.ej. "h_dps_1"); EscribirArbolEnGestor ya fusiona.
//   2) Añade su entrada en CONFIGS_ICONOS (prefijo + alias) para que AsignarIconos le
//      ponga los sprites; deja las imágenes en su carpeta con el nombre de cada rama.
//   3) Crea un MenuItem que llame a EscribirArbolEnGestor(ConstruirArbolXxx()) + AsignarIconos().
//   4) En escena: un UIPanelInvestigacion con categoria=Heroe y el popup asignado.
//   5) Si usa efectos nuevos, cabléalos en su sistema (como los inertes de Global).
// ─────────────────────────────────────────────────────────────────────────────
public static class ConstructorArbolInvestigacion
{
    private const string CARPETA = "Assets/Prefabs/Investigacion";
    private const string RUTA_NODO = CARPETA + "/NodoInvestigacion.prefab";
    private const string RUTA_LINEA = CARPETA + "/LineaInvestigacion.prefab";

    // ─── Datos de un nodo a volcar en el GestorInvestigacion ─────────────────────
    private struct NodoData
    {
        public string id, nombre, descripcion;
        public CategoriaInvestigacion categoria;
        public Vector2Int pos;
        public string[] prereqs;
        public int reqPre;            // nivel requerido en los prerrequisitos
        public bool reqMax;           // true = exige cada prereq a SU propio máximo
        public TipoEfectoInvestigacion efecto;
        public ModoEfectoInvestigacion modo;
        public TipoHabilidadActiva habilidadObjetivo; // solo efectos de Habilidades (per-habilidad)
        public double valor;
        public int nivelMax;
        public bool sinTope;          // true = sin tope de nivel (cola de escalado infinito)
        public long costeBase;
        public double factor;
        public double duracionBase;   // segundos del primer nivel
        public double factorDur;      // crecimiento de la duración por nivel
        public bool esNodoEspecial;   // true = puerta/desbloqueo: el panel lo dibuja más grande
    }

    // ─── Árbol GLOBAL "La Red" (espina vertical simétrica) ──────────────────────
    // Ver Docs/Investigacion/Arbol-Global.md. 8 TRAMOS de profundidad (d=1..8) que
    // fijan coste/tiempo: costeBase ×2.5^(d-1) y durBase ×2.2^(d-1); los núcleos
    // (DPS/DPC/Oro) usan valorPorNivel = objetivo^(1/5), objetivo = 2.5+0.75*(d-1)
    // (T1 ×2.5, T8 ×7.75). El MAPA es una espina estrecha y simétrica: cada tramo se
    // reparte en filas de ancho 1-2-3 centradas en el eje; prereqs SUAVES por cercanía
    // (padre→hijo a Nv1), y donde la espina se estrecha el hijo pide sus 2+ padres a
    // Nv1. SIN puertas Overclock: el salto de coste por tramo ya marca el escalón.
    private struct Rama
    {
        public string key, nombre, desc;
        public TipoEfectoInvestigacion efecto;
        public ModoEfectoInvestigacion modo;
        public double valorFijo;   // para ramas no-núcleo; las núcleo usan ValorCore(d)
        public bool core;
        public int nivelMax;
        public long costeBase1;
        public double durBase1;
        public int col;
        public int[] tier;         // longitud 8; 0 = ausente en ese anillo, si no, el tier (romano)
    }

    private static double ValorCore(int anillo)
    {
        double objetivo = 2.5 + 0.75 * (anillo - 1);  // multiplicador del nodo a 5 niveles
        return System.Math.Pow(objetivo, 1.0 / 5.0);
    }

    private static string Romano(int n)
    {
        string[] r = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII" };
        return (n >= 0 && n < r.Length) ? r[n] : n.ToString();
    }

    private static NodoData[] ConstruirArbolGlobal()
    {
        const CategoriaInvestigacion CAT = CategoriaInvestigacion.Global;
        // El MAPA se arma como una espina simétrica: cada tramo de profundidad se
        // reparte en filas de ancho 1-2-3 centradas en el eje y se cablean prereqs
        // suaves por cercanía. 'Rama.col' ya NO se usa para posicionar (lo hace el layout).
        var filas = new List<List<string>>();                     // ids por fila global
        var ramaPorId = new Dictionary<string, Rama>();           // id → su rama
        var tierPorId = new Dictionary<string, int>();            // id → tier (romano) de la rama
        var profPorId = new Dictionary<string, int>();            // id → profundidad d (1..8)
        var colPorId  = new Dictionary<string, int>();            // id → columna simétrica (…-1,0,1…)
        var prereqsPorId = new Dictionary<string, List<string>>(); // id → padres (prereqs)
        Rama[] ramas = {
            new Rama{ key="dps", nombre="Sobrecarga de Daño", desc="Multiplica el DPS global.", efecto=TipoEfectoInvestigacion.MultiplicadorDpsGlobal, modo=ModoEfectoInvestigacion.Multiplicativo, core=true, nivelMax=5, costeBase1=12, durBase1=150, col=0, tier=new[]{1,2,3,4,5,6,7,8} },
            new Rama{ key="dpc", nombre="Pulso de Clic", desc="Multiplica el daño por clic.", efecto=TipoEfectoInvestigacion.MultiplicadorDpcGlobal, modo=ModoEfectoInvestigacion.Multiplicativo, core=true, nivelMax=5, costeBase1=12, durBase1=150, col=1, tier=new[]{1,2,3,4,5,6,7,8} },
            new Rama{ key="critp", nombre="Algoritmo Crítico", desc="+ probabilidad de crítico de clic.", efecto=TipoEfectoInvestigacion.ProbCriticoClic, modo=ModoEfectoInvestigacion.Aditivo, valorFijo=0.015, nivelMax=5, costeBase1=16, durBase1=400, col=2, tier=new[]{0,1,0,2,0,3,0,4} },
            new Rama{ key="critd", nombre="Daño Crítico", desc="+ daño de crítico de clic.", efecto=TipoEfectoInvestigacion.DanoCriticoClic, modo=ModoEfectoInvestigacion.Aditivo, valorFijo=0.30, nivelMax=5, costeBase1=16, durBase1=400, col=3, tier=new[]{0,0,1,0,2,0,3,0} },
            new Rama{ key="auto", nombre="Macro Automática", desc="+ autoclicks por segundo.", efecto=TipoEfectoInvestigacion.AutoClickPasivo, modo=ModoEfectoInvestigacion.Aditivo, valorFijo=1.0, nivelMax=5, costeBase1=18, durBase1=450, col=4, tier=new[]{0,1,0,2,0,3,0,4} },
            new Rama{ key="clicdps", nombre="Sinapsis de Clic", desc="El clic gana un % del DPS pasivo.", efecto=TipoEfectoInvestigacion.ClicPorcentajeDpsPasivo, modo=ModoEfectoInvestigacion.Aditivo, valorFijo=0.02, nivelMax=5, costeBase1=22, durBase1=500, col=5, tier=new[]{0,0,0,1,0,0,2,0} },
            new Rama{ key="oro", nombre="Saqueo de Datos", desc="Multiplica el oro de enemigos.", efecto=TipoEfectoInvestigacion.MultiplicadorOroGlobal, modo=ModoEfectoInvestigacion.Multiplicativo, core=true, nivelMax=5, costeBase1=10, durBase1=120, col=6, tier=new[]{1,2,3,4,5,6,7,8} },
            new Rama{ key="heroe", nombre="Reclutamiento Optimizado", desc="Reduce el coste de los héroes.", efecto=TipoEfectoInvestigacion.ReduccionCosteHeroes, modo=ModoEfectoInvestigacion.Aditivo, valorFijo=0.01, nivelMax=5, costeBase1=20, durBase1=360, col=7, tier=new[]{0,0,1,0,2,0,3,0} },
            new Rama{ key="cinv", nombre="Compilador Eficiente", desc="Reduce el coste de investigar (máx -50%).", efecto=TipoEfectoInvestigacion.ReduccionCosteInvestigacion, modo=ModoEfectoInvestigacion.Aditivo, valorFijo=0.02, nivelMax=5, costeBase1=24, durBase1=600, col=8, tier=new[]{0,0,1,2,3,4,5,0} },
            new Rama{ key="tinv", nombre="Overclock de Cómputo", desc="Reduce el tiempo de investigar (máx -50%).", efecto=TipoEfectoInvestigacion.ReduccionTiempoInvestigacion, modo=ModoEfectoInvestigacion.Aditivo, valorFijo=0.02, nivelMax=5, costeBase1=30, durBase1=700, col=9, tier=new[]{0,0,0,1,2,3,4,5} },
            new Rama{ key="vboss", nombre="Rompe-Firewalls", desc="Reduce la vida de los jefes (factor propio, máx -50%).", efecto=TipoEfectoInvestigacion.ReduccionVidaJefe, modo=ModoEfectoInvestigacion.Aditivo, valorFijo=0.02, nivelMax=5, costeBase1=20, durBase1=300, col=10, tier=new[]{0,1,2,3,4,5,0,0} },
            new Rama{ key="enem", nombre="Cribado de Punks", desc="Reduce los enemigos por oleada (mín 2).", efecto=TipoEfectoInvestigacion.ReduccionPunksParaJefe, modo=ModoEfectoInvestigacion.Aditivo, valorFijo=1, nivelMax=1, costeBase1=100, durBase1=1200, col=11, tier=new[]{1,2,3,4,5,6,7,8} },
            new Rama{ key="offh", nombre="Búfer Persistente", desc="+ horas máximas de acumulación offline.", efecto=TipoEfectoInvestigacion.HorasOfflineExtra, modo=ModoEfectoInvestigacion.Aditivo, valorFijo=1.0, nivelMax=5, costeBase1=20, durBase1=500, col=12, tier=new[]{0,0,0,0,1,0,2,0} },
            new Rama{ key="offm", nombre="Minería Latente", desc="+ ganancia offline.", efecto=TipoEfectoInvestigacion.MultiplicadorGananciaOffline, modo=ModoEfectoInvestigacion.Aditivo, valorFijo=0.05, nivelMax=5, costeBase1=26, durBase1=600, col=13, tier=new[]{0,0,0,0,0,1,0,2} },
            new Rama{ key="try", nombre="Acceso Prioritario", desc="+ intentos de mazmorra (máx 5).", efecto=TipoEfectoInvestigacion.IntentosMazmorraExtra, modo=ModoEfectoInvestigacion.Aditivo, valorFijo=1, nivelMax=1, costeBase1=80, durBase1=120, col=14, tier=new[]{0,0,0,0,0,1,0,2} },
        };

        // 1) Coloca los nodos presentes de cada tramo (profundidad d) en filas de la
        //    espina. El tramo fija el coste/tiempo (×2.5 / ×2.2 por profundidad).
        for (int d = 1; d <= 8; d++)
        {
            var presentes = new List<Rama>();
            foreach (Rama r in ramas) if (r.tier[d - 1] != 0) presentes.Add(r);
            if (presentes.Count == 0) continue;

            int[] anchos = AnchosDeTramo(presentes.Count);
            int idx = 0;
            for (int f = 0; f < anchos.Length; f++)
            {
                int[] cols = ColumnasSimetricas(anchos[f]);
                var fila = new List<string>();
                for (int k = 0; k < anchos[f]; k++)
                {
                    Rama r = presentes[idx++];
                    int tier = r.tier[d - 1];
                    string id = "g_" + r.key + "_" + tier;
                    ramaPorId[id] = r; tierPorId[id] = tier; profPorId[id] = d;
                    colPorId[id] = cols[k]; prereqsPorId[id] = new List<string>();
                    fila.Add(id);
                }
                filas.Add(fila);
            }
        }

        // 2) Prereqs SUAVES por cercanía entre filas consecutivas. La fila 0 (raíz) no
        //    tiene prereqs; donde una fila se estrecha, el hijo hereda 2+ padres (Nv1).
        for (int f = 1; f < filas.Count; f++)
            ConectarFilas(filas[f - 1], filas[f], colPorId, prereqsPorId);

        // 3) Vuelca los NodoData en orden de filas (y = índice de fila global).
        var nodos = new List<NodoData>();
        for (int f = 0; f < filas.Count; f++)
            foreach (string id in filas[f])
            {
                Rama r = ramaPorId[id];
                int d = profPorId[id];
                long costeBase = (long)System.Math.Round(r.costeBase1 * System.Math.Pow(2.5, d - 1));
                double durBase = r.durBase1 * System.Math.Pow(2.2, d - 1);
                double valor = r.core ? ValorCore(d) : r.valorFijo;

                nodos.Add(new NodoData{
                    id = id,
                    nombre = r.nombre + " " + Romano(tierPorId[id]),
                    descripcion = r.desc,
                    categoria = CAT,
                    pos = new Vector2Int(colPorId[id], f),
                    prereqs = prereqsPorId[id].ToArray(), reqPre = 1, reqMax = false,
                    efecto = r.efecto, modo = r.modo, valor = valor, nivelMax = r.nivelMax,
                    costeBase = costeBase, factor = 1.5, duracionBase = durBase, factorDur = 1.6 });
            }

        return nodos.ToArray();
    }

    // ─── Árbol HABILIDADES (anillos verticales) ─────────────────────────────────
    // Estructura por ANILLOS que se repiten:
    //  · Columna (eje): una habilidad por fila (H1 Lluvia, H2 Crítico, H3 Hackeo,
    //    H4 Marca, H5 Sobrecarga, H6 Purga). H1 baja CD en los anillos 1-4 y a partir
    //    del 5 pasa a mejorar la Descarga (el CD ya toca su suelo de 30s con el amuleto).
    //  · Horizontales: cuelgan del nodo de columna de su habilidad y SE REPITEN cada
    //    anillo desde que están disponibles (numéricas base desde el anillo 2; las de
    //    mecánica, desde el anillo siguiente a su puerta).
    //  · Puertas (HABILIDAD ESPECIAL, eje): desbloquean + dan el nivel BASE de un
    //    cambio de mecánica y gatean el siguiente anillo. Orden intercalado.
    // Efectos nuevos INERTES hasta cablearse en su fase. Re-ejecutable sin perder
    // niveles (van por id).
    private const int HAB_ANILLOS = 8;

    private struct ColHab   // nodo de columna (eje)
    {
        public string key, nombre, desc;
        public TipoEfectoInvestigacion efecto;
        public ModoEfectoInvestigacion modo;
        public TipoHabilidadActiva hab;
        public double valor;
    }

    private struct HorHab   // rama horizontal (se repite por anillo entre 'desde' y 'hasta')
    {
        public string parent, key, nombre, desc;
        public TipoEfectoInvestigacion efecto;
        public ModoEfectoInvestigacion modo;
        public TipoHabilidadActiva hab;
        public double valor;
        public bool dobla;      // si true, el paso por nivel se dobla cada anillo: completar un nodo dobla el total (100→200→400…)
        public int desde, hasta;
    }

    private struct PuertaHab // HABILIDAD ESPECIAL: desbloquea + nivel base
    {
        public string key, nombre, desc;
        public TipoEfectoInvestigacion efecto;
        public ModoEfectoInvestigacion modo;
        public TipoHabilidadActiva hab;
        public double valor;
    }

    private static NodoData[] ConstruirArbolHabilidades()
    {
        const CategoriaInvestigacion CAT = CategoriaInvestigacion.Habilidades;

        // Columna (eje): una habilidad por fila; se repite cada anillo. H1 se resuelve
        // en el bucle (CD en anillos 1-4, mejora de Descarga a partir del 5).
        ColHab[] columna = {
            new ColHab{ key="h1", nombre="Enfriamiento",          desc="Reduce el CD de Lluvia de Hostias (−30s por nodo).", efecto=TipoEfectoInvestigacion.ReduccionCooldownHabilidades, modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.LluviaDeGolpes,          valor=0.02 },
            new ColHab{ key="h2", nombre="Ventana Crítica",       desc="+ duración de Punto Débil.",                        efecto=TipoEfectoInvestigacion.MasDuracionHabilidad,         modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.GolpeCriticoGarantizado, valor=6 },
            new ColHab{ key="h3", nombre="Ventana de Hackeo",     desc="+ duración de Hackeo de Sistemas.",                 efecto=TipoEfectoInvestigacion.MasDuracionHabilidad,         modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.HackeoDeSistemas,        valor=6 },
            new ColHab{ key="h4", nombre="Ventana de Marca",      desc="+ duración de Botín de Sangre.",                    efecto=TipoEfectoInvestigacion.MasDuracionHabilidad,         modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.MarcaDeRecompensa,       valor=6 },
            new ColHab{ key="h5", nombre="Ventana de Sobrecarga", desc="+ duración de Sobrecarga Heroica.",                 efecto=TipoEfectoInvestigacion.MasDuracionHabilidad,         modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.SobrecargaHeroica,       valor=6 },
            new ColHab{ key="h6", nombre="Cosecha Sagrada",       desc="+ Esquirlas Sagradas de la Purga.",                 efecto=TipoEfectoInvestigacion.MultEsquirlasPurga,           modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.PurgaSagrada,            valor=0.075 },
        };

        // Horizontales: cuelgan del nodo de columna 'parent' y se repiten cada anillo
        // en [desde, hasta]. Las numéricas base arrancan en el 2; las de mecánica, en
        // el anillo siguiente a su puerta. (hasta=99 => hasta el final.)
        HorHab[] horizontales = {
            new HorHab{ parent="h1", key="descn",    nombre="Descarga +N",      desc="+ golpes de la Descarga Real.",                      efecto=TipoEfectoInvestigacion.LluviaGolpesReales,       modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.LluviaDeGolpes,          valor=50,    desde=2, hasta=4 },
            new HorHab{ parent="h2", key="critdmg",  nombre="Filo Amplificado", desc="+ daño crítico mientras Golpe Crítico está activo.", efecto=TipoEfectoInvestigacion.DanoCriticoDuranteEfecto, modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.GolpeCriticoGarantizado, valor=0.25,  desde=3, hasta=99 },
            new HorHab{ parent="h2", key="recrit",   nombre="Doble Filo",       desc="+ prob. de que un crítico vuelva a critear.",        efecto=TipoEfectoInvestigacion.ReCriticoDuranteEfecto,   modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.GolpeCriticoGarantizado, valor=0.05,  desde=7, hasta=99 },
            new HorHab{ parent="h3", key="exploit",  nombre="Exploit Profundo", desc="+ % de daño recibido por el enemigo.",               efecto=TipoEfectoInvestigacion.BonusDanoRecibidoHackeo,  modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.HackeoDeSistemas,        valor=0.10,  dobla=true, desde=2, hasta=99 },
            new HorHab{ parent="h3", key="cascadam", nombre="Cascada +",        desc="Dobla el tope de vulnerabilidad de la Cascada (x2 por nodo completo).",                 efecto=TipoEfectoInvestigacion.VulnerabilidadApilable,   modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.HackeoDeSistemas,        valor=0.2,   desde=4, hasta=99 },
            new HorHab{ parent="h4", key="botin",    nombre="Botín Ampliado",   desc="Multiplica el oro extra de la Marca.",               efecto=TipoEfectoInvestigacion.MultiplicadorOroMarca,    modo=ModoEfectoInvestigacion.Multiplicativo, hab=TipoHabilidadActiva.MarcaDeRecompensa,       valor=System.Math.Pow(2.0,1.0/5.0), desde=2, hasta=99 },
            new HorHab{ parent="h4", key="orocritm", nombre="Oro Crítico +",    desc="Dobla el oro del botín crítico (x2 por nodo completo).",                          efecto=TipoEfectoInvestigacion.OroCriticoMarca,         modo=ModoEfectoInvestigacion.Multiplicativo, hab=TipoHabilidadActiva.MarcaDeRecompensa,       valor=System.Math.Pow(2.0,1.0/5.0), desde=5, hasta=99 },
            new HorHab{ parent="h4", key="objvalm",  nombre="Objetivo +",       desc="+ prob. de enemigo de puro oro.",                    efecto=TipoEfectoInvestigacion.EnemigoOroEspecial,      modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.MarcaDeRecompensa,       valor=0.02,  desde=8, hasta=99 },
            new HorHab{ parent="h5", key="cargas",   nombre="Cargas de Núcleos",desc="+ tope de cargas de Sobrecarga.",                    efecto=TipoEfectoInvestigacion.CargasMaxSobrecarga,      modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.SobrecargaHeroica,       valor=20,    dobla=true, desde=2, hasta=99 },
            new HorHab{ parent="h5", key="bonus",    nombre="Cada Golpe Cuenta",desc="+ DPS por carga de Sobrecarga.",                     efecto=TipoEfectoInvestigacion.BonusClickSobrecarga,     modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.SobrecargaHeroica,       valor=0.002, dobla=true, desde=2, hasta=99 },
            new HorHab{ parent="h5", key="arranquem",nombre="Arranque +",       desc="Dobla las cargas iniciales de Sobrecarga (x2 por nodo completo).",                  efecto=TipoEfectoInvestigacion.CargasInicialesSobrecarga,modo=ModoEfectoInvestigacion.Aditivo,        hab=TipoHabilidadActiva.SobrecargaHeroica,       valor=20,    dobla=true, desde=6, hasta=99 },
        };

        // Puertas (HABILIDAD ESPECIAL) por anillo. Orden intercalado. Desbloquean +
        // nivel base (nivelMax=1). Su mejora horizontal aparece en el anillo siguiente.
        var puertas = new Dictionary<int, PuertaHab>
        {
            { 1, new PuertaHab{ key="descarga",  nombre="Descarga Real",        desc="Desbloquea: la Lluvia lanza 50 golpes de clic reales (heredan crítico y daño por clic).", efecto=TipoEfectoInvestigacion.LluviaGolpesReales,       modo=ModoEfectoInvestigacion.Aditivo, hab=TipoHabilidadActiva.LluviaDeGolpes,          valor=50 } },
            { 2, new PuertaHab{ key="danocrit",  nombre="Daño Crítico",         desc="Desbloquea: durante Golpe Crítico, además de forzar críticos, sube el daño crítico.",     efecto=TipoEfectoInvestigacion.DanoCriticoDuranteEfecto, modo=ModoEfectoInvestigacion.Aditivo, hab=TipoHabilidadActiva.GolpeCriticoGarantizado, valor=0.25 } },
            { 3, new PuertaHab{ key="cascada",   nombre="Cascada de Fallos",    desc="Desbloquea: durante el Hackeo, apilar clics multiplica el daño recibido (tope x2, sube al mejorar).", efecto=TipoEfectoInvestigacion.VulnerabilidadApilable,   modo=ModoEfectoInvestigacion.Aditivo, hab=TipoHabilidadActiva.HackeoDeSistemas,        valor=1.0 } },
            { 4, new PuertaHab{ key="orocrit",   nombre="Oro Crítico",          desc="Desbloquea: durante la Marca, prob. de botín crítico (x10 oro; sube con mejoras).",              efecto=TipoEfectoInvestigacion.OroCriticoMarca,         modo=ModoEfectoInvestigacion.Multiplicativo, hab=TipoHabilidadActiva.MarcaDeRecompensa,       valor=10.0 } },
            { 5, new PuertaHab{ key="arranque",  nombre="Arranque en Caliente", desc="Desbloquea: Sobrecarga empieza con 100 cargas al activarse.",                                 efecto=TipoEfectoInvestigacion.CargasInicialesSobrecarga,modo=ModoEfectoInvestigacion.Aditivo, hab=TipoHabilidadActiva.SobrecargaHeroica,       valor=100 } },
            { 6, new PuertaHab{ key="doblefilo", nombre="Doble Filo",           desc="Desbloquea: prob. de que un crítico vuelva a critear.",                                   efecto=TipoEfectoInvestigacion.ReCriticoDuranteEfecto,   modo=ModoEfectoInvestigacion.Aditivo, hab=TipoHabilidadActiva.GolpeCriticoGarantizado, valor=0.05 } },
            { 7, new PuertaHab{ key="objvalor",  nombre="Objetivo de Valor",    desc="Desbloquea: prob. de aparición de un enemigo de puro oro durante la Marca.",              efecto=TipoEfectoInvestigacion.EnemigoOroEspecial,      modo=ModoEfectoInvestigacion.Aditivo, hab=TipoHabilidadActiva.MarcaDeRecompensa,       valor=0.02 } },
        };

        int[] lados = { 1, -1, 2, -2 };  // orden de colocación de las horizontales

        var nodos = new List<NodoData>();
        int row = 0;
        string eje = null; // encadena la espina (eje col 0)

        for (int anillo = 1; anillo <= HAB_ANILLOS; anillo++)
        {
            double f = System.Math.Pow(2.0, anillo - 1);  // crecimiento de coste/tiempo

            foreach (ColHab g in columna)
            {
                // Resolución de H1: CD (anillos 1-4) → mejora de Descarga (5+).
                string nom = g.nombre; string des = g.desc;
                TipoEfectoInvestigacion efc = g.efecto; ModoEfectoInvestigacion moc = g.modo;
                TipoHabilidadActiva habc = g.hab; double valc = g.valor;
                if (g.key == "h1" && anillo >= 5)
                {
                    nom = "Descarga +N"; des = "+ golpes de la Descarga Real.";
                    efc = TipoEfectoInvestigacion.LluviaGolpesReales; moc = ModoEfectoInvestigacion.Aditivo;
                    habc = TipoHabilidadActiva.LluviaDeGolpes; valc = 50;
                }

                string id = "h_" + g.key + "_" + anillo;

                nodos.Add(new NodoData{
                    id = id, nombre = nom + " " + Romano(anillo), descripcion = des,
                    categoria = CAT, pos = new Vector2Int(0, row),
                    prereqs = eje == null ? new string[0] : new[]{ eje }, reqPre = 1, reqMax = false,
                    efecto = efc, modo = moc, habilidadObjetivo = habc, valor = valc,
                    nivelMax = 5, sinTope = false,
                    costeBase = (long)System.Math.Round(20 * f), factor = 1.6,
                    duracionBase = 180 * f, factorDur = 1.6 });
                eje = id;

                // Horizontales disponibles de ESTA habilidad en ESTE anillo.
                int idx = 0;
                foreach (HorHab h in horizontales)
                {
                    if (h.parent != g.key || anillo < h.desde || anillo > h.hasta) continue;

                    int lado = lados[System.Math.Min(idx, lados.Length - 1)];
                    idx++;

                    // Efectos "dobla": el paso por nivel se dobla cada anillo, de modo que
                    // completar un nodo dobla el total acumulado (tope de cargas 100→200→400…,
                    // %/click 1→2→4…). Los demás usan el mismo valor en todos los anillos.
                    double valorHor = h.dobla
                        ? h.valor * System.Math.Pow(2.0, anillo - h.desde)
                        : h.valor;

                    nodos.Add(new NodoData{
                        id = "h_" + h.key + "_" + anillo, nombre = h.nombre + " " + Romano(anillo), descripcion = h.desc,
                        categoria = CAT, pos = new Vector2Int(lado, row),
                        prereqs = new[]{ id }, reqPre = 1, reqMax = false,
                        efecto = h.efecto, modo = h.modo, habilidadObjetivo = h.hab, valor = valorHor,
                        nivelMax = 5, sinTope = false,
                        costeBase = (long)System.Math.Round(45 * f), factor = 1.6,
                        duracionBase = 300 * f, factorDur = 1.6 });
                }

                row++;
            }

            // Puerta (HABILIDAD ESPECIAL) del anillo: desbloquea + nivel base y gatea.
            if (puertas.TryGetValue(anillo, out PuertaHab p))
            {
                nodos.Add(new NodoData{
                    id = "h_gate_" + p.key, nombre = p.nombre, descripcion = p.desc,
                    categoria = CAT, pos = new Vector2Int(0, row),
                    prereqs = eje == null ? new string[0] : new[]{ eje }, reqPre = 1, reqMax = false,
                    efecto = p.efecto, modo = p.modo, habilidadObjetivo = p.hab, valor = p.valor,
                    nivelMax = 1, sinTope = false, esNodoEspecial = true,
                    costeBase = (long)System.Math.Round(150 * f), factor = 1.7,
                    duracionBase = 700 * f, factorDur = 1.7 });
                eje = "h_gate_" + p.key;
                row++;
            }
        }

        return nodos.ToArray();
    }

    // Anchos de fila de un tramo de N nodos: entrada única (estrechamiento) + filas
    // 2/3 alternas. Da una espina que se abre y se cierra, siempre simétrica al centro.
    private static int[] AnchosDeTramo(int n)
    {
        if (n <= 1) return new[] { 1 };
        var filas = new List<int> { 1 };
        int rem = n - 1, w = 2;
        while (rem > 0)
        {
            int a = System.Math.Min(w, rem);
            filas.Add(a);
            rem -= a;
            w = (w == 2) ? 3 : 2;
        }
        return filas.ToArray();
    }

    // Columnas simétricas respecto al eje central (x=0) para una fila de ancho w.
    private static int[] ColumnasSimetricas(int w)
    {
        switch (w)
        {
            case 1: return new[] { 0 };
            case 2: return new[] { -1, 1 };
            default: return new[] { -1, 0, 1 };
        }
    }

    // Cablea prereqs entre dos filas de forma SIMÉTRICA. Regla: ante un empate de
    // distancia se conecta a TODOS los empatados (no a uno), así al abrirse 2→3 el nodo
    // del medio pide los 2 de arriba, y al cerrarse el estrechamiento pide sus 2 padres.
    private static void ConectarFilas(List<string> arriba, List<string> abajo,
        Dictionary<string, int> colPorId, Dictionary<string, List<string>> prereqsPorId)
    {
        // 1) Cada hijo hereda TODOS los padres a distancia mínima en X.
        foreach (string lo in abajo)
            foreach (string up in MasCercanos(lo, arriba, colPorId))
                prereqsPorId[lo].Add(up);

        // 2) Todo padre que quede sin descendencia baja a sus hijos más cercanos
        //    (también todos los empatados), para que ningún nodo cuelgue sin línea.
        var conHijo = new HashSet<string>();
        foreach (string lo in abajo)
            foreach (string up in prereqsPorId[lo]) conHijo.Add(up);

        foreach (string up in arriba)
        {
            if (conHijo.Contains(up)) continue;
            foreach (string lo in MasCercanos(up, abajo, colPorId))
                if (!prereqsPorId[lo].Contains(up)) prereqsPorId[lo].Add(up);
        }
    }

    // Todos los candidatos a distancia MÍNIMA en X (uno si no hay empate, varios si lo hay).
    private static List<string> MasCercanos(string origen, List<string> candidatos, Dictionary<string, int> colPorId)
    {
        int c = colPorId[origen];
        int mejorDist = int.MaxValue;
        foreach (string id in candidatos)
        {
            int dist = System.Math.Abs(colPorId[id] - c);
            if (dist < mejorDist) mejorDist = dist;
        }
        var res = new List<string>();
        foreach (string id in candidatos)
            if (System.Math.Abs(colPorId[id] - c) == mejorDist) res.Add(id);
        return res;
    }

    [MenuItem("Punk Slayer/Investigación/Generar prefabs + árbol de ejemplo")]
    public static void GenerarTodo()
    {
        AsegurarCarpetas();

        // Carga los prefabs si YA existen (respeta los que hayas personalizado).
        GameObject prefabNodo = CargarOCrear(RUTA_NODO, CrearPrefabNodo);
        GameObject prefabLinea = CargarOCrear(RUTA_LINEA, CrearPrefabLinea);

        int nodos = EscribirArbolEnGestor(ConstruirArbolGlobal());
        AsignarIconos(); // reescribir pone icono=null; los volvemos a cablear por id
        int paneles = CablearPaneles(prefabNodo, prefabLinea);
        bool mazmorra = AjustarRecompensaNucleos();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            "[ConstructorArbolInvestigacion] ✔ Listo.\n" +
            $"· Prefabs: {RUTA_NODO} y {RUTA_LINEA} (reutilizados si ya existían)\n" +
            $"· Árbol GLOBAL 'La Red': {nodos} nodos (8 anillos) escritos en GestorInvestigacion.\n" +
            $"· Paneles cableados (prefabNodo/prefabLinea): {paneles}.\n" +
            $"· Recompensa de la mazmorra de Núcleos ajustada: {(mazmorra ? "sí (50 base, x1.14)" : "no encontrada/ya tenía valores")}.\n\n" +
            "RECUERDA: crea el popup de detalle (UIPopupDetalleInvestigacion) y asígnalo en " +
            "'popupDetalle' del UIPanelInvestigacion.");
    }

    // Reescribe SOLO el árbol del gestor (con sus duraciones). No toca prefabs ni paneles:
    // úsalo tras ajustar costes/duraciones sin perder tu prefab personalizado.
    [MenuItem("Punk Slayer/Investigación/Reescribir SOLO el árbol Global")]
    public static void ReescribirArbol()
    {
        int nodos = EscribirArbolEnGestor(ConstruirArbolGlobal());
        AssetDatabase.SaveAssets();
        AsignarIconos(); // reescribir pone icono=null; los volvemos a cablear por id
        Debug.Log($"[ConstructorArbolInvestigacion] ✔ Árbol reescrito: {nodos} nodos (no se han tocado prefabs).");
    }

    // Escribe SOLO el árbol de HABILIDADES (fusión por categoría: no toca Global ni el
    // resto). Re-ejecutable sin perder niveles comprados (van por id). Iconos pendientes.
    [MenuItem("Punk Slayer/Investigación/Reescribir SOLO el árbol Habilidades")]
    public static void ReescribirArbolHabilidades()
    {
        int nodos = EscribirArbolEnGestor(ConstruirArbolHabilidades());
        AsignarIconos(); // reescribir pone icono=null; los reasignamos por palabra clave
        AssetDatabase.SaveAssets();
        Debug.Log($"[ConstructorArbolInvestigacion] ✔ Árbol de Habilidades escrito: {nodos} nodos (categoría Habilidades) + iconos reasignados.");
    }

    // ─── Cablear un panel DUPLICADO como panel de Habilidades ────────────────────
    // FLUJO: duplica el PanelGeneral (categoría Global), selecciona el DUPLICADO en la
    // Jerarquía y ejecuta este menú. Trabaja sobre la SELECCIÓN (sin adivinar por nombre):
    //   1) pone categoria = Habilidades.
    //   2) rellena refs externas nulas (gameManager/prefabs/popup) copiándolas del panel Global.
    //   3) repara el botón de apertura: reapunta a este panel los onClick 'Abrir()' que
    //      quedaron con target NULL al borrar el panel viejo (dirigido; no toca el de General).
    // Todo es deshacible con Ctrl+Z. El scroll y el botón CERRAR internos ya los remapea el paste.
    [MenuItem("Punk Slayer/Investigación/Cablear panel Habilidades (selección)")]
    public static void CablearPanelHabilidadesSeleccion()
    {
        GameObject sel = Selection.activeGameObject;
        if (sel == null) { Debug.LogWarning("[Investigación] Selecciona en la Jerarquía el panel DUPLICADO antes de ejecutar."); return; }

        UIPanelInvestigacion panel = sel.GetComponent<UIPanelInvestigacion>();
        if (panel == null) { Debug.LogWarning($"[Investigación] '{sel.name}' no tiene UIPanelInvestigacion. Selecciona el panel de investigación duplicado."); return; }

        // 1) categoria = Habilidades
        SerializedObject so = new SerializedObject(panel);
        so.FindProperty("categoria").enumValueIndex = (int)CategoriaInvestigacion.Habilidades;

        // 2) Backfill de refs externas nulas desde el panel Global (por si el paste dejó algo suelto).
        UIPanelInvestigacion global = null;
        foreach (UIPanelInvestigacion p in Object.FindObjectsByType<UIPanelInvestigacion>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (p == panel) continue;
            SerializedObject soP = new SerializedObject(p);
            if (soP.FindProperty("categoria").enumValueIndex == (int)CategoriaInvestigacion.Global) { global = p; break; }
        }
        if (global != null)
        {
            SerializedObject soG = new SerializedObject(global);
            foreach (string r in new[] { "gameManager", "prefabNodo", "prefabLinea", "popupDetalle" })
            {
                SerializedProperty dst = so.FindProperty(r);
                if (dst != null && dst.objectReferenceValue == null)
                    dst.objectReferenceValue = soG.FindProperty(r).objectReferenceValue;
            }
        }
        so.ApplyModifiedProperties();

        // 3) Reparar el botón de apertura: onClick 'Abrir()' con target NULL → este panel.
        int reparados = 0;
        foreach (UnityEngine.UI.Button b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject sob = new SerializedObject(b);
            SerializedProperty calls = sob.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
            if (calls == null) continue;

            bool cambiado = false;
            for (int i = 0; i < calls.arraySize; i++)
            {
                SerializedProperty call = calls.GetArrayElementAtIndex(i);
                string metodo = call.FindPropertyRelative("m_MethodName").stringValue;
                SerializedProperty target = call.FindPropertyRelative("m_Target");
                if (metodo == "Abrir" && target.objectReferenceValue == null)
                {
                    target.objectReferenceValue = panel;
                    cambiado = true;
                }
            }
            if (cambiado) { sob.ApplyModifiedProperties(); reparados++; Debug.Log($"[Investigación] Botón de apertura reparado → '{b.name}'.", b); }
        }

        Undo.RecordObject(sel, "Renombrar panel Habilidades");
        sel.name = "PanelHabilidades";
        EditorSceneManager.MarkSceneDirty(sel.scene);

        Debug.Log($"[Investigación] ✔ '{sel.name}' cableado como Habilidades (categoría + refs). Botones de apertura reparados: {reparados}. " +
                  (reparados == 0 ? "Si el botón 'Habilidades' no abre, apunta su onClick a este panel → Abrir()." : "Verifica que el botón que abre es el de 'Habilidades'."), sel);
    }

    // ─── Asignar iconos a los nodos desde Assets/UI/Investigación ────────────────
    // Recorre los nodos del gestor, deduce su RAMA a partir del id ({prefijo}{rama}_{tier})
    // y le pone el sprite cuyo nombre de archivo coincide con la rama. Multi-árbol: cada
    // categoría tiene su entrada en CONFIGS_ICONOS (prefijo de id + alias de nombres).
    // No hace falta que las texturas estén importadas como Sprite: si no lo están, se
    // reconfigura el importer automáticamente.
    private struct ConfigIconos
    {
        public string prefijo;                                            // prefijo de los ids de ese árbol
        public System.Collections.Generic.Dictionary<string, string> alias; // rama → nombre de archivo (si difiere)
    }

    // Config de iconos POR ÁRBOL. Para añadir un árbol nuevo, suma aquí su entrada.
    private static readonly ConfigIconos[] CONFIGS_ICONOS =
    {
        // Global "La Red": ids g_{rama}_{tier} y g_oc_{d}. Imágenes en Assets/UI/Investigación.
        new ConfigIconos
        {
            prefijo = "g_",
            alias = new System.Collections.Generic.Dictionary<string, string>
            {
                { "clicdps", "clickdps" },
                { "oc", "overclock" },
            },
        },
        // Futuros árboles (Heroe/Habilidades/Pvp): añade { prefijo, alias } aquí.
    };

    [MenuItem("Punk Slayer/Investigación/Asignar iconos desde carpeta")]
    public static void AsignarIconos()
    {
        GestorInvestigacion gestor = Object.FindFirstObjectByType<GestorInvestigacion>(FindObjectsInactive.Include);
        if (gestor == null)
        {
            Debug.LogWarning("[ConstructorArbolInvestigacion] No hay GestorInvestigacion en la escena; no se asignan iconos.");
            return;
        }

        SerializedObject so = new SerializedObject(gestor);
        SerializedProperty lista = so.FindProperty("nodos");
        if (lista == null) { Debug.LogWarning("No se encontró el campo 'nodos'."); return; }

        int asignados = 0, sinIcono = 0;
        var noEncontradas = new System.Collections.Generic.SortedSet<string>();
        var cache = new System.Collections.Generic.Dictionary<string, Sprite>();

        for (int i = 0; i < lista.arraySize; i++)
        {
            SerializedProperty e = lista.GetArrayElementAtIndex(i);
            string id = e.FindPropertyRelative("id").stringValue;

            // Habilidades: iconos por palabra clave (nombres de archivo irregulares de la IA).
            string keywordHab = KeywordIconoHabilidad(id);
            if (keywordHab != null)
            {
                string claveCache = "HAB::" + keywordHab;
                if (!cache.TryGetValue(claveCache, out Sprite spriteHab))
                {
                    spriteHab = CargarSpriteHabPorKeyword(keywordHab);
                    cache[claveCache] = spriteHab;
                }

                if (spriteHab == null) { noEncontradas.Add(keywordHab + " (Habilidades)"); sinIcono++; continue; }

                e.FindPropertyRelative("icono").objectReferenceValue = spriteHab;
                asignados++;
                continue;
            }

            // Busca la config cuyo prefijo de id casa y deriva la rama (+ alias de archivo).
            string archivo = null;
            foreach (ConfigIconos cfg in CONFIGS_ICONOS)
            {
                string rama = RamaDeId(id, cfg.prefijo);
                if (rama == null) continue;
                archivo = cfg.alias != null && cfg.alias.TryGetValue(rama, out string a) ? a : rama;
                break;
            }
            if (archivo == null) continue;

            if (!cache.TryGetValue(archivo, out Sprite sprite))
            {
                sprite = CargarSpritePorNombre(archivo);
                cache[archivo] = sprite;
            }

            if (sprite == null) { noEncontradas.Add(archivo + ".png"); sinIcono++; continue; }

            e.FindPropertyRelative("icono").objectReferenceValue = sprite;
            asignados++;
        }

        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(gestor.gameObject.scene);
        AssetDatabase.SaveAssets();

        string aviso = noEncontradas.Count == 0
            ? ""
            : "\n· NO encontradas (revisa el nombre en Assets/UI/Investigación): " + string.Join(", ", noEncontradas);
        Debug.Log(
            $"[ConstructorArbolInvestigacion] ✔ Iconos asignados a {asignados} nodo(s)." +
            (sinIcono > 0 ? $" {sinIcono} nodo(s) sin icono." : "") + aviso);
    }

    // {prefijo}{rama}_{tier} → rama. Ej.: id "g_oc_1" con prefijo "g_" → "oc".
    // Devuelve null si el id no empieza por ese prefijo o no tiene forma rama_tier.
    private static string RamaDeId(string id, string prefijo)
    {
        if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(prefijo) || !id.StartsWith(prefijo)) return null;
        string resto = id.Substring(prefijo.Length);   // "dps_3", "clicdps_4", "oc_1"…
        int us = resto.LastIndexOf('_');
        if (us <= 0) return null;
        return resto.Substring(0, us);                 // "dps" / "clicdps" / "oc"
    }

    // Busca una textura cuyo nombre de archivo (sin extensión) sea EXACTAMENTE el dado,
    // se asegura de que esté importada como Sprite y la devuelve. null si no existe.
    private static Sprite CargarSpritePorNombre(string nombreBase)
    {
        foreach (string guid in AssetDatabase.FindAssets(nombreBase + " t:Texture2D"))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (!string.Equals(System.IO.Path.GetFileNameWithoutExtension(ruta), nombreBase,
                    System.StringComparison.OrdinalIgnoreCase))
                continue;

            if (AssetImporter.GetAtPath(ruta) is TextureImporter ti && ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.SaveAndReimport();
            }

            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
            if (s != null) return s;
        }
        return null;
    }

    // ─── Iconos del árbol de HABILIDADES ────────────────────────────────────────
    // Los nombres de archivo de la IA son irregulares (espacios, guiones largos, sin
    // extensión uniforme), así que en vez de casar por nombre exacto casamos por una
    // PALABRA CLAVE única contenida en el nombre. Además cubre las irregularidades del
    // árbol: las PUERTAS reusan el icono de su mejora, y h1 cambia de Enfriamiento (CD)
    // a Descarga (golpes) a partir del anillo 5.
    private const string CARPETA_HAB = "Assets/UI/Frames/Investigación/Habilidades";

    private static string KeywordIconoHabilidad(string id)
    {
        if (string.IsNullOrEmpty(id) || !id.StartsWith("h_")) return null;
        string resto = id.Substring(2);

        if (resto.StartsWith("gate_"))
        {
            switch (resto.Substring(5))
            {
                case "descarga":  return "Descarga";
                case "danocrit":  return "Filo Amplificado";
                case "cascada":   return "Cascada";
                case "orocrit":   return "Oro Crítico";
                case "arranque":  return "Arranque";
                case "doblefilo": return "Doble Filo";
                case "objvalor":  return "Objetivo";
                default: return null;
            }
        }

        int us = resto.LastIndexOf('_');
        if (us <= 0) return null;
        string key = resto.Substring(0, us);
        int.TryParse(resto.Substring(us + 1), out int anillo);

        switch (key)
        {
            case "h1": return anillo >= 5 ? "Descarga" : "Enfriamiento";
            case "h2": return "Ventana Crítica";
            case "h3": return "Ventana de Hackeo";
            case "h4": return "Ventana de Marca";
            case "h5": return "Ventana de Sobrecarga";
            case "h6": return "Cosecha";
            case "descn":     return "Descarga";
            case "critdmg":   return "Filo Amplificado";
            case "recrit":    return "Doble Filo";
            case "exploit":   return "Exploit";
            case "cascadam":  return "Cascada";
            case "botin":     return "Botín Ampliado";
            case "orocritm":  return "Oro Crítico";
            case "objvalm":   return "Objetivo";
            case "cargas":    return "Cargas de Núcleos";
            case "bonus":     return "Cada Golpe";
            case "arranquem": return "Arranque";
            default: return null;
        }
    }

    // Carga el primer .png de la carpeta de Habilidades cuyo nombre CONTIENE la palabra
    // clave (case-insensitive), asegurándose de que esté importado como Sprite.
    private static Sprite CargarSpriteHabPorKeyword(string keyword)
    {
        if (string.IsNullOrEmpty(keyword) || !System.IO.Directory.Exists(CARPETA_HAB)) return null;

        foreach (string archivo in System.IO.Directory.GetFiles(CARPETA_HAB, "*.png"))
        {
            string nombre = System.IO.Path.GetFileNameWithoutExtension(archivo);
            if (nombre.IndexOf(keyword, System.StringComparison.OrdinalIgnoreCase) < 0) continue;

            string ruta = archivo.Replace('\\', '/');
            if (AssetImporter.GetAtPath(ruta) is TextureImporter ti && ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        }
        return null;
    }

    // Fuerza la regeneración de los prefabs por defecto (SOBRESCRIBE los actuales).
    [MenuItem("Punk Slayer/Investigación/Regenerar prefabs por defecto (SOBRESCRIBE)")]
    public static void RegenerarPrefabs()
    {
        AsegurarCarpetas();
        GameObject prefabNodo = CrearPrefabNodo();
        GameObject prefabLinea = CrearPrefabLinea();
        int paneles = CablearPaneles(prefabNodo, prefabLinea);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[ConstructorArbolInvestigacion] ✔ Prefabs regenerados y recableados en {paneles} panel(es).");
    }

    private static GameObject CargarOCrear(string ruta, System.Func<GameObject> crear)
    {
        GameObject existente = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        return existente != null ? existente : crear();
    }

    // Añade (si faltan) la barra de progreso y el contador al prefab de nodo que YA
    // usa el panel, SIN tocar el resto del prefab. Ideal si lo has personalizado.
    [MenuItem("Punk Slayer/Investigación/Añadir barra + contador al nodo actual")]
    public static void AnadirProgresoAlNodoActual()
    {
        UIPanelInvestigacion panel = Object.FindFirstObjectByType<UIPanelInvestigacion>(FindObjectsInactive.Include);
        if (panel == null)
        {
            Debug.LogWarning("[ConstructorArbolInvestigacion] No hay UIPanelInvestigacion en la escena.");
            return;
        }

        UINodoInvestigacion prefabComp = new SerializedObject(panel).FindProperty("prefabNodo").objectReferenceValue as UINodoInvestigacion;
        if (prefabComp == null)
        {
            Debug.LogWarning("[ConstructorArbolInvestigacion] El panel no tiene 'prefabNodo' asignado.");
            return;
        }

        string ruta = AssetDatabase.GetAssetPath(prefabComp);
        if (string.IsNullOrEmpty(ruta))
        {
            Debug.LogWarning("[ConstructorArbolInvestigacion] El prefabNodo no es un asset de prefab.");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(ruta);
        try
        {
            UINodoInvestigacion comp = root.GetComponent<UINodoInvestigacion>();
            RectTransform rt = (RectTransform)root.transform;
            SerializedObject so = new SerializedObject(comp);

            SerializedProperty pTemp = so.FindProperty("textoTemporizador");
            if (pTemp != null && pTemp.objectReferenceValue == null)
            {
                TextMeshProUGUI temp = CrearTexto(rt, "Temporizador", new Vector2(0.04f, 0.26f), new Vector2(0.96f, 0.44f), "", 13f, TextAlignmentOptions.Center);
                temp.color = new Color(0.31f, 0.78f, 1f, 1f);
                pTemp.objectReferenceValue = temp;
            }

            SerializedProperty pProg = so.FindProperty("imagenProgreso");
            if (pProg != null && pProg.objectReferenceValue == null)
            {
                Image bar = CrearImagen(rt, "BarraProgreso", new Vector2(0.06f, 0.0f), new Vector2(0.94f, 0.05f), new Color(0.31f, 0.78f, 1f, 1f));
                bar.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                bar.type = Image.Type.Filled;
                bar.fillMethod = Image.FillMethod.Horizontal;
                bar.fillAmount = 0f;
                pProg.objectReferenceValue = bar;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, ruta);
            Debug.Log($"[ConstructorArbolInvestigacion] ✔ Barra + contador añadidos a '{ruta}'. Reposiciónalos a tu gusto en el prefab.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ─── Popup de detalle ────────────────────────────────────────────────────────
    // Crea (si no existe) el UIPopupDetalleInvestigacion en el Canvas, cableado, y lo
    // asigna en 'popupDetalle' de todos los paneles. Si ya existe, solo lo recablea.
    [MenuItem("Punk Slayer/Investigación/Generar popup de detalle")]
    public static void GenerarPopupDetalle()
    {
        UIPopupDetalleInvestigacion existente = Object.FindFirstObjectByType<UIPopupDetalleInvestigacion>(FindObjectsInactive.Include);
        if (existente != null)
        {
            int rec = AsignarPopupAPaneles(existente);
            EditorSceneManager.MarkSceneDirty(existente.gameObject.scene);
            Selection.activeGameObject = existente.gameObject;
            Debug.Log($"[ConstructorArbolInvestigacion] Ya existía un popup de detalle; reasignado en {rec} panel(es).");
            return;
        }

        RectTransform padre = ParentParaPopup();
        if (padre == null)
        {
            Debug.LogWarning("[ConstructorArbolInvestigacion] No hay Canvas en la escena. Crea uno y reintenta.");
            return;
        }

        int grupoUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Generar popup de detalle de Investigación");

        // Raíz: telón a pantalla completa (bloquea clics detrás) + el componente.
        GameObject root = new GameObject("PopupDetalleInvestigacion",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UIPopupDetalleInvestigacion));
        Undo.RegisterCreatedObjectUndo(root, "Generar popup de detalle");
        RectTransform rrt = root.GetComponent<RectTransform>();
        rrt.SetParent(padre, false);
        rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
        rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
        root.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
        root.transform.SetAsLastSibling(); // por encima del resto

        // Tarjeta centrada.
        Image card = CrearImagen(rrt, "Card", new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.86f), new Color(0.12f, 0.14f, 0.2f, 0.99f));
        RectTransform crt = card.rectTransform;

        Image icono = CrearImagen(crt, "Icono", new Vector2(0.40f, 0.85f), new Vector2(0.60f, 0.97f), Color.white);
        TextMeshProUGUI nombre = CrearTexto(crt, "Nombre", new Vector2(0.05f, 0.77f), new Vector2(0.95f, 0.85f), "Nombre", 26f, TextAlignmentOptions.Center);
        TextMeshProUGUI nivel = CrearTexto(crt, "Nivel", new Vector2(0.05f, 0.71f), new Vector2(0.95f, 0.77f), "Nivel 0/10", 16f, TextAlignmentOptions.Center);
        TextMeshProUGUI efecto = CrearTexto(crt, "Efecto", new Vector2(0.05f, 0.63f), new Vector2(0.95f, 0.71f), "+0%", 18f, TextAlignmentOptions.Center);
        TextMeshProUGUI descripcion = CrearTexto(crt, "Descripcion", new Vector2(0.07f, 0.42f), new Vector2(0.93f, 0.63f), "Descripción de la mejora.", 16f, TextAlignmentOptions.Top);
        TextMeshProUGUI coste = CrearTexto(crt, "Coste", new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.42f), "Coste: 0 Núcleos", 17f, TextAlignmentOptions.Center);
        TextMeshProUGUI duracion = CrearTexto(crt, "Duracion", new Vector2(0.05f, 0.27f), new Vector2(0.95f, 0.34f), "Duración: 5m", 16f, TextAlignmentOptions.Center);
        TextMeshProUGUI estado = CrearTexto(crt, "Estado", new Vector2(0.05f, 0.20f), new Vector2(0.95f, 0.27f), "Disponible", 15f, TextAlignmentOptions.Center);
        estado.color = new Color(1f, 0.85f, 0.4f, 1f);

        Button bInvestigar = CrearBoton(crt, "BotonInvestigar", new Vector2(0.04f, 0.04f), new Vector2(0.36f, 0.16f), "Investigar", out TextMeshProUGUI tInvestigar, new Color(0.20f, 0.50f, 0.80f, 1f));
        Button bCancelar = CrearBoton(crt, "BotonCancelar", new Vector2(0.37f, 0.04f), new Vector2(0.63f, 0.16f), "Cancelar", out _, new Color(0.55f, 0.22f, 0.22f, 1f));
        Button bCerrar = CrearBoton(crt, "BotonCerrar", new Vector2(0.64f, 0.04f), new Vector2(0.96f, 0.16f), "Cerrar", out _, new Color(0.30f, 0.30f, 0.36f, 1f));

        // Cableado del UIPopupDetalleInvestigacion.
        UIPopupDetalleInvestigacion comp = root.GetComponent<UIPopupDetalleInvestigacion>();
        SerializedObject so = new SerializedObject(comp);
        SetRef(so, "gameManager", Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include));
        SetRef(so, "imagenIcono", icono);
        SetRef(so, "textoNombre", nombre);
        SetRef(so, "textoDescripcion", descripcion);
        SetRef(so, "textoNivel", nivel);
        SetRef(so, "textoEfecto", efecto);
        SetRef(so, "textoCoste", coste);
        SetRef(so, "textoDuracion", duracion);
        SetRef(so, "textoEstado", estado);
        SetRef(so, "botonInvestigar", bInvestigar);
        SetRef(so, "textoBotonInvestigar", tInvestigar);
        SetRef(so, "botonCancelar", bCancelar);
        SetRef(so, "botonCerrar", bCerrar);
        so.ApplyModifiedPropertiesWithoutUndo();

        int paneles = AsignarPopupAPaneles(comp);

        Undo.CollapseUndoOperations(grupoUndo);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;

        Debug.Log(
            $"[ConstructorArbolInvestigacion] ✔ Popup de detalle creado y asignado en {paneles} panel(es).\n" +
            "Queda activo en escena para que lo coloques/estilices; en Play se oculta solo " +
            "hasta que pulses un nodo.");
    }

    private static int AsignarPopupAPaneles(UIPopupDetalleInvestigacion popup)
    {
        UIPanelInvestigacion[] paneles = Object.FindObjectsByType<UIPanelInvestigacion>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int n = 0;
        foreach (UIPanelInvestigacion panel in paneles)
        {
            SerializedObject so = new SerializedObject(panel);
            SetRef(so, "popupDetalle", popup);
            so.ApplyModifiedProperties();
            n++;
        }
        return n;
    }

    private static RectTransform ParentParaPopup()
    {
        UIPanelInvestigacion panel = Object.FindFirstObjectByType<UIPanelInvestigacion>(FindObjectsInactive.Include);
        if (panel != null)
        {
            Canvas c = panel.GetComponentInParent<Canvas>(true);
            if (c != null) return c.GetComponent<RectTransform>();
        }
        Canvas canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
        return canvas != null ? canvas.GetComponent<RectTransform>() : null;
    }

    private static Button CrearBoton(Transform parent, string nombre, Vector2 aMin, Vector2 aMax, string etiqueta, out TextMeshProUGUI texto, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        Image img = go.GetComponent<Image>();
        img.color = color;
        Button b = go.GetComponent<Button>();
        b.targetGraphic = img;

        texto = CrearTexto(rt, "Texto", Vector2.zero, Vector2.one, etiqueta, 20f, TextAlignmentOptions.Center);
        return b;
    }

    // ─── 1) Prefab del nodo ──────────────────────────────────────────────────────
    private static GameObject CrearPrefabNodo()
    {
        GameObject root = new GameObject("NodoInvestigacion",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(UINodoInvestigacion));
        RectTransform rt = root.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(150f, 150f);

        Image fondo = root.GetComponent<Image>();
        fondo.color = new Color(0.12f, 0.14f, 0.2f, 0.96f);

        Button boton = root.GetComponent<Button>();
        boton.targetGraphic = fondo;

        // Nodo minimalista: ICONO grande arriba + NIVEL abajo. La info y el coste
        // van en el popup de detalle, no en la tarjeta.
        Image icono = CrearImagen(rt, "Icono", new Vector2(0.18f, 0.30f), new Vector2(0.82f, 0.88f), Color.white);
        TextMeshProUGUI nivel = CrearTexto(rt, "Nivel", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.26f), "Nv 0/10", 16f, TextAlignmentOptions.Center);

        // Cuenta atrás opcional cuando se está investigando (el script la enseña/oculta).
        TextMeshProUGUI temporizador = CrearTexto(rt, "Temporizador", new Vector2(0.04f, 0.26f), new Vector2(0.96f, 0.44f), "", 13f, TextAlignmentOptions.Center);
        temporizador.color = new Color(0.31f, 0.78f, 1f, 1f);

        // Barra de progreso (Image Filled) en el borde inferior; el script la rellena 0→1.
        Image progreso = CrearImagen(rt, "BarraProgreso", new Vector2(0.06f, 0.0f), new Vector2(0.94f, 0.05f), new Color(0.31f, 0.78f, 1f, 1f));
        progreso.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        progreso.type = Image.Type.Filled;
        progreso.fillMethod = Image.FillMethod.Horizontal;
        progreso.fillAmount = 0f;

        // Velo de bloqueado (cubre la tarjeta; el script lo activa/desactiva).
        Image overlay = CrearImagen(rt, "OverlayBloqueado", new Vector2(0f, 0f), new Vector2(1f, 1f), new Color(0f, 0f, 0f, 0.72f));
        CrearTexto(overlay.rectTransform, "Candado", new Vector2(0f, 0.35f), new Vector2(1f, 0.65f), "BLOQUEADO", 12f, TextAlignmentOptions.Center);

        // Cableado de los [SerializeField] del UINodoInvestigacion (nodo simplificado).
        UINodoInvestigacion comp = root.GetComponent<UINodoInvestigacion>();
        SerializedObject so = new SerializedObject(comp);
        SetRef(so, "imagenIcono", icono);
        SetRef(so, "textoNivel", nivel);
        SetRef(so, "botonComprar", boton);
        SetRef(so, "overlayBloqueado", overlay.gameObject);
        SetRef(so, "textoTemporizador", temporizador);
        SetRef(so, "imagenProgreso", progreso);
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, RUTA_NODO);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ─── 2) Prefab de la línea ───────────────────────────────────────────────────
    private static GameObject CrearPrefabLinea()
    {
        GameObject go = new GameObject("LineaInvestigacion",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(100f, 6f);

        Image img = go.GetComponent<Image>();
        img.color = Color.white;
        img.raycastTarget = false;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, RUTA_LINEA);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ─── 3) Escribir el árbol en el GestorInvestigacion ──────────────────────────
    // FUSIONA por categoría: reemplaza solo los nodos de las categorías presentes en
    // 'datos' y CONSERVA intactos los árboles de las demás categorías. Así cada árbol
    // se regenera de forma independiente sin pisar a los otros.
    private static int EscribirArbolEnGestor(NodoData[] datos)
    {
        GestorInvestigacion gestor = Object.FindFirstObjectByType<GestorInvestigacion>(FindObjectsInactive.Include);
        if (gestor == null)
        {
            Debug.LogWarning("[ConstructorArbolInvestigacion] No hay GestorInvestigacion en la escena; no se escribe el árbol.");
            return 0;
        }

        SerializedObject so = new SerializedObject(gestor);
        SerializedProperty lista = so.FindProperty("nodos");
        if (lista == null) { Debug.LogWarning("No se encontró el campo 'nodos'."); return 0; }

        // Categorías que vamos a reescribir (las presentes en 'datos').
        var categorias = new System.Collections.Generic.HashSet<int>();
        foreach (NodoData d in datos) categorias.Add((int)d.categoria);

        // 1) Borra (de atrás a delante) los nodos existentes de ESAS categorías.
        for (int i = lista.arraySize - 1; i >= 0; i--)
        {
            int cat = lista.GetArrayElementAtIndex(i).FindPropertyRelative("categoria").enumValueIndex;
            if (categorias.Contains(cat)) lista.DeleteArrayElementAtIndex(i);
        }

        // 2) Anexa los nodos nuevos al final (los de otras categorías quedan intactos).
        int baseIdx = lista.arraySize;
        lista.arraySize = baseIdx + datos.Length;
        for (int i = 0; i < datos.Length; i++)
            ConfigurarNodo(lista.GetArrayElementAtIndex(baseIdx + i), datos[i]);

        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(gestor.gameObject.scene);
        return datos.Length;
    }

    private static void ConfigurarNodo(SerializedProperty e, NodoData d)
    {
        e.FindPropertyRelative("id").stringValue = d.id;
        e.FindPropertyRelative("nombre").stringValue = d.nombre;
        e.FindPropertyRelative("descripcion").stringValue = d.descripcion;
        e.FindPropertyRelative("icono").objectReferenceValue = null;
        e.FindPropertyRelative("categoria").enumValueIndex = (int)d.categoria;

        SerializedProperty pre = e.FindPropertyRelative("prerequisitos");
        pre.arraySize = d.prereqs.Length;
        for (int k = 0; k < d.prereqs.Length; k++)
            pre.GetArrayElementAtIndex(k).stringValue = d.prereqs[k];

        e.FindPropertyRelative("nivelRequeridoPrereq").intValue = Mathf.Max(1, d.reqPre);
        e.FindPropertyRelative("requierePrereqsAlMaximo").boolValue = d.reqMax;
        e.FindPropertyRelative("tipoEfecto").enumValueIndex = (int)d.efecto;
        e.FindPropertyRelative("modoEfecto").enumValueIndex = (int)d.modo;
        e.FindPropertyRelative("valorPorNivel").doubleValue = d.valor;
        e.FindPropertyRelative("habilidadObjetivo").enumValueIndex = (int)d.habilidadObjetivo;
        e.FindPropertyRelative("sinTope").boolValue = d.sinTope;
        e.FindPropertyRelative("nivelMaximo").intValue = d.nivelMax;
        e.FindPropertyRelative("modoCoste").enumValueIndex = (int)ModoCosteInvestigacion.Exponencial;
        e.FindPropertyRelative("costeBase").longValue = d.costeBase;
        e.FindPropertyRelative("factorCoste").doubleValue = d.factor;
        e.FindPropertyRelative("exponenteCoste").doubleValue = 1.35;
        e.FindPropertyRelative("duracionBaseSegundos").doubleValue = d.duracionBase;
        e.FindPropertyRelative("factorDuracion").doubleValue = d.factorDur;
        e.FindPropertyRelative("posicion").vector2IntValue = d.pos;
        e.FindPropertyRelative("esNodoEspecial").boolValue = d.esNodoEspecial;
    }

    // ─── 4a) Cablear prefabNodo/prefabLinea en los paneles ───────────────────────
    private static int CablearPaneles(GameObject prefabNodo, GameObject prefabLinea)
    {
        UIPanelInvestigacion[] paneles = Object.FindObjectsByType<UIPanelInvestigacion>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        UINodoInvestigacion compNodo = prefabNodo != null ? prefabNodo.GetComponent<UINodoInvestigacion>() : null;
        RectTransform rtLinea = prefabLinea != null ? prefabLinea.GetComponent<RectTransform>() : null;

        int n = 0;
        foreach (UIPanelInvestigacion panel in paneles)
        {
            SerializedObject so = new SerializedObject(panel);
            SetRef(so, "prefabNodo", compNodo);
            SetRef(so, "prefabLinea", rtLinea);
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
            n++;
        }
        return n;
    }

    // ─── 4b) Rellenar la recompensa de la mazmorra de Núcleos si está a 0 ─────────
    private static bool AjustarRecompensaNucleos()
    {
        ControladorMazmorra ctrl = Object.FindFirstObjectByType<ControladorMazmorra>(FindObjectsInactive.Include);
        if (ctrl == null) return false;

        SerializedObject so = new SerializedObject(ctrl);
        SerializedProperty lista = so.FindProperty("configsRecompensa");
        if (lista == null) return false;

        bool tocado = false;
        for (int i = 0; i < lista.arraySize; i++)
        {
            SerializedProperty cfg = lista.GetArrayElementAtIndex(i);
            if (cfg.FindPropertyRelative("id").stringValue != ControladorMazmorra.ID_NUCLEOS) continue;

            SerializedProperty baseN = cfg.FindPropertyRelative("nucleosBase");
            SerializedProperty factor = cfg.FindPropertyRelative("nucleosFactor");
            if (baseN.longValue <= 0) { baseN.longValue = 50; tocado = true; }
            if (factor.doubleValue <= 1.0) { factor.doubleValue = 1.09; tocado = true; }
        }

        if (tocado)
        {
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(ctrl.gameObject.scene);
        }
        return tocado;
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────────
    private static void AsegurarCarpetas()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder(CARPETA))
            AssetDatabase.CreateFolder("Assets/Prefabs", "Investigacion");
    }

    private static Image CrearImagen(Transform parent, string nombre, Vector2 aMin, Vector2 aMax, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        Image img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    private static TextMeshProUGUI CrearTexto(Transform parent, string nombre, Vector2 aMin, Vector2 aMax, string texto, float tamMax, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
        t.text = texto;
        t.alignment = align;
        t.enableAutoSizing = true;
        t.fontSizeMin = 8f;
        t.fontSizeMax = tamMax;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    private static void SetRef(SerializedObject so, string campo, Object valor)
    {
        SerializedProperty p = so.FindProperty(campo);
        if (p == null) { Debug.LogWarning($"[ConstructorArbolInvestigacion] Campo '{campo}' no encontrado."); return; }
        p.objectReferenceValue = valor;
    }
}
#endif
