using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// MODELO DE DATOS DE LA INVESTIGACIÓN  (árboles por categoría)
// · Cada NodoInvestigacion es una mejora nivelable comprada con Núcleos de Datos.
// · Los nodos forman un ÁRBOL: un nodo se desbloquea cuando sus 'prerequisitos'
//   alcanzan cierto nivel. Una vez desbloqueado, sube de nivel y a su vez abre
//   las ramas que dependen de él.
// · El catálogo se configura en el Inspector del GestorInvestigacion. La LÓGICA
//   (compra, prerrequisitos, efectos) vive en GestorInvestigacion; el NIVEL
//   comprado se serializa en el GameManager (sobrevive a la Purga).
// ─────────────────────────────────────────────────────────────────────────────

// Categoría/árbol al que pertenece un nodo. Cada categoría se pinta en su panel.
// Ampliable: añade valores AL FINAL para no descuadrar nada.
public enum CategoriaInvestigacion
{
    Global,      // mejoras de la campaña normal (idle)
    Heroe,       // mejoras de héroes
    Habilidades, // mejoras de habilidades activas
    Pvp          // mejoras de arena / PvP
}

// Qué mejora un nodo. Propio de la Investigación (independiente de los Amuletos).
// Ninguno = nodo "puerta": no da bonus numérico, solo sirve para abrir ramas.
// (Los efectos de Habilidades/PvP están reservados para cuando se cableen esos
//  sistemas; de momento se agregan pero solo se aplican los marcados como cableados.)
public enum TipoEfectoInvestigacion
{
    Ninguno,
    // Global / campaña  (CABLEADOS)
    MultiplicadorDpsGlobal,
    MultiplicadorDpcGlobal,
    MultiplicadorOroGlobal,
    ReduccionVidaJefe,
    // Héroe             (CABLEADOS)
    MultiplicadorDpsHeroes,
    ReduccionCosteHeroes,
    // Habilidades       (CABLEADO: cooldown; pendiente: daño)
    ReduccionCooldownHabilidades,
    MultiplicadorDanoHabilidades,
    // PvP               (reservado a futuro)
    MultiplicadorAtaquePvp,
    MultiplicadorVidaPvp,
    // ── Global "La Red" ──  (añadidos AL FINAL para no descuadrar índices)
    // CABLEADOS (cimientos):
    ProbCriticoClic,              // + prob. de crítico de CLIC (solo afecta al DPC)
    DanoCriticoClic,              // + daño de crítico de CLIC (solo afecta al DPC)
    AutoClickPasivo,              // + autoclicks por segundo
    ClicPorcentajeDpsPasivo,      // el clic gana un % del DPS pasivo
    HorasOfflineExtra,            // + horas máximas de acumulación offline
    ReduccionCosteInvestigacion,  // - coste de investigar (cap 0.5; excluye su propio nodo)
    ReduccionTiempoInvestigacion, // - tiempo de investigar (cap 0.5; excluye su propio nodo)
    // CABLEADOS (2ª pasada):
    MultiplicadorGananciaOffline, // + ganancia offline (multiplica el oro offline)
    ReduccionPunksParaJefe,       // - enemigos por oleada (PUNKS_PARA_JEFE, mín 2)
    IntentosMazmorraExtra,        // + intentos de mazmorra (MAX_INTENTOS, máx 5)
    // ── Habilidades activas (per-habilidad: usan 'habilidadObjetivo') ──
    MasDuracionHabilidad,         // + segundos de duración del efecto (aditivo). CABLEADO.
    // ── Habilidades: efectos específicos (INERTES hasta cablearse en su fase) ──
    LluviaGolpesReales,           // Lluvia: la habilidad lanza N golpes de clic reales (+N)
    DanoCriticoDuranteEfecto,     // Crítico: + daño crítico mientras el efecto está activo
    ReCriticoDuranteEfecto,       // Crítico: prob. de que un crítico vuelva a critear
    BonusDanoRecibidoHackeo,      // Hackeo: + % de daño recibido por el enemigo
    VulnerabilidadApilable,       // Hackeo: cada golpe apila + % de daño recibido (con tope)
    MultiplicadorOroMarca,        // Marca: multiplica el oro extra de la Marca
    OroCriticoMarca,              // Marca: prob. de que una muerte suelte botín crítico
    EnemigoOroEspecial,           // Marca: prob. de aparición de un enemigo de puro oro
    CargasMaxSobrecarga,          // Sobrecarga: + tope de cargas
    BonusClickSobrecarga,         // Sobrecarga: + DPS por carga
    CargasInicialesSobrecarga,    // Sobrecarga: empiezas con X cargas al activar
    MultEsquirlasPurga            // Purga: multiplica las Esquirlas Sagradas obtenidas
}

// Cómo se aplica el efecto al subir de nivel (mismo concepto que los Amuletos):
//   Aditivo:        bonus = nivel * valorPorNivel       (0.05 => +5% por nivel)
//   Multiplicativo: factor = valorPorNivel ^ nivel      (1.20 => x1.20 por nivel, compone)
public enum ModoEfectoInvestigacion { Aditivo, Multiplicativo }

// Cómo crece el coste del siguiente nivel.
//   Exponencial: coste = costeBase * factorCoste ^ nivelActual
//   Polinomico:  coste = costeBase * (nivelActual + 1) ^ exponenteCoste  (grindeable)
public enum ModoCosteInvestigacion { Exponencial, Polinomico }

[Serializable]
public class NodoInvestigacion
{
    [Header("Identidad")]
    public string id;
    public string nombre;
    [TextArea(2, 4)] public string descripcion;
    public Sprite icono;
    public CategoriaInvestigacion categoria = CategoriaInvestigacion.Global;

    [Header("Prerrequisitos (ramas del árbol)")]
    [Tooltip("Ids de nodos que deben estar en nivel >= nivelRequeridoPrereq para que ESTE nodo se pueda comprar. Vacío = nodo raíz (siempre disponible).")]
    public List<string> prerequisitos = new List<string>();
    public int nivelRequeridoPrereq = 1;
    [Tooltip("Si está activo, IGNORA nivelRequeridoPrereq y exige que CADA prerrequisito esté a SU propio nivel máximo. Lo usan las puertas Overclock (anillo entero maxeado).")]
    public bool requierePrereqsAlMaximo = false;

    [Header("Efecto")]
    public TipoEfectoInvestigacion tipoEfecto = TipoEfectoInvestigacion.MultiplicadorDpsGlobal;
    public ModoEfectoInvestigacion modoEfecto = ModoEfectoInvestigacion.Aditivo;
    [Tooltip("Aditivo: +valor por nivel (0.05 = +5%). Multiplicativo: factor por nivel (1.20 = x1.20).")]
    public double valorPorNivel = 0.05;
    [Tooltip("Solo si el efecto es de Habilidades: a qué habilidad afecta.")]
    public TipoHabilidadActiva habilidadObjetivo = TipoHabilidadActiva.LluviaDeGolpes;

    [Header("Niveles")]
    public bool sinTope = false;
    public int nivelMaximo = 10;

    [Header("Coste (en Núcleos de Datos)")]
    public ModoCosteInvestigacion modoCoste = ModoCosteInvestigacion.Exponencial;
    public long costeBase = 10;
    public double factorCoste = 1.5;      // usado si Exponencial
    public double exponenteCoste = 1.35;  // usado si Polinomico

    [Header("Duración de la investigación")]
    [Tooltip("Segundos que tarda investigar el PRIMER nivel (300 = 5 min).")]
    public double duracionBaseSegundos = 300;
    [Tooltip("Crecimiento de la duración por nivel (exponencial). 3 → 5min, 15min, 45min…")]
    public double factorDuracion = 3.0;

    [Header("Colocación en el árbol (UI)")]
    [Tooltip("Coordenadas de rejilla (columna, fila) para pintar el nodo y trazar líneas a sus prerrequisitos.")]
    public Vector2Int posicion = Vector2Int.zero;

    [Tooltip("Nodo destacado (p.ej. desbloqueos de habilidad): el panel lo dibuja con 'tamanoNodoEspecial' en vez del tamaño normal.")]
    public bool esNodoEspecial = false;
}
