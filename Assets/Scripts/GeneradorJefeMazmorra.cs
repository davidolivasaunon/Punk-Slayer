using System;

// ─────────────────────────────────────────────────────────────────────────────
// GENERADOR DEL JEFE DE MAZMORRA  (lógica PURA, sin MonoBehaviour)
// · Dado un nivel de mazmorra N (1, 2, 3, …) produce los StatsCombate del jefe.
// · Cada nivel se mapea a un "piso equivalente" del idle, de donde sale tanto la
//   fuerza del jefe como (en el controlador) la calidad de la recompensa.
//
// CALIBRACIÓN (todo tuneable; ajusta estas constantes para balancear):
//   · pisoEquivalente = N * PISOS_POR_NIVEL. Objetivo: el jefe del nivel N debe
//     ser vencible con el equipo que el jugador tendría hacia su piso equivalente.
//   · Inspección del repo para fijar las bases: el Dios saca TODOS sus stats del
//     equipo (StatsCombate.DesdeDios). El equipo escala como
//       valor ≈ rollBase × 1.6^tier × (1 + 0.02·(piso-1))
//     es decir, lineal con el piso MÁS saltos geométricos al subir de tier. Por
//     eso el jefe también crece de forma geométrica por nivel (CRECIMIENTO): un
//     1.12 se quedaría corto frente a los saltos de tier del jugador, así que se
//     parte de 1.25. Las BASES están calibradas para que el nivel 1
//     (piso ~50, equipo Tier1/Tier2) sea una pelea reñida pero ganable.
//   · Reajusta BASE_* y CRECIMIENTO con playtesting; no hace falta tocar el motor.
// ─────────────────────────────────────────────────────────────────────────────
public static class GeneradorJefeMazmorra
{
    // ─── Constantes de balance (todas juntas para afinar fácil) ──────────────

    // Pisos del idle que "vale" cada nivel de mazmorra. Sube/baja para acoplar el
    // ritmo de la mazmorra al progreso de pisos.
    public const int PISOS_POR_NIVEL = 50;

    // Stats del jefe en el nivel 1.
    private const double BASE_VIDA = 600.0;
    private const double BASE_ATAQUE = 50.0;
    private const double BASE_DEFENSA = 25.0;

    // Crecimiento geométrico por nivel: stat(N) = BASE * CRECIMIENTO^(N-1).
    private const double CRECIMIENTO = 1.25;

    // Stats secundarios fijos del jefe (mismas unidades que el motor):
    private const double JEFE_PROB_CRITICO = 0.10;   // 10% de crítico
    private const double JEFE_DANO_CRITICO = 0.50;   // +50% en un crítico
    private const double JEFE_VELOCIDAD = 1.0;       // 1 ataque por segundo

    // ─── API ─────────────────────────────────────────────────────────────────
    // Construye el jefe del nivel indicado (N ≥ 1).
    public static StatsCombate Generar(int nivel)
    {
        int n = Math.Max(1, nivel);

        // Curva geométrica por nivel. n-1 para que el nivel 1 valga las BASES.
        double factor = Math.Pow(CRECIMIENTO, n - 1);

        double vida = BASE_VIDA * factor;
        double ataque = BASE_ATAQUE * factor;
        double defensa = BASE_DEFENSA * factor;

        // El constructor de StatsCombate ya aplica los mínimos de robustez.
        return new StatsCombate(
            ataque, vida, defensa,
            JEFE_PROB_CRITICO, JEFE_DANO_CRITICO, JEFE_VELOCIDAD);
    }

    // Piso del idle equivalente a un nivel de mazmorra (para tier y nivel del item
    // de recompensa). Se expone para que el controlador no duplique la fórmula.
    public static int PisoEquivalente(int nivel)
    {
        return Math.Max(1, nivel) * PISOS_POR_NIVEL;
    }
}
