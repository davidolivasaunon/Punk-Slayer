using System;

// ─────────────────────────────────────────────────────────────────────────────
// GENERADOR DEL JEFE DE MAZMORRA  (lógica PURA, sin MonoBehaviour)
// · Dado un nivel de mazmorra N (1, 2, 3, …) produce los StatsCombate del jefe.
// · Cada nivel se mapea a un "piso equivalente" del idle, de donde sale tanto la
//   fuerza del jefe como (en el controlador) la calidad de la recompensa.
//
// FILOSOFÍA DE BALANCE (lo importante): el jefe NO usa una curva inventada, sino
// que se dimensiona a partir del EQUIPO QUE EL JUGADOR TENDRÍA a ese piso, con las
// MISMAS fórmulas del juego. Así la dificultad se mantiene acoplada al progreso
// para siempre, sin tener que retocar constantes nivel a nivel:
//   · El equipo escala como  base × MultiplicadorTier(tier) × (1 + 0.02·(piso-1)).
//   · El tier típico a un piso lo da la tabla de drops real
//     (TablaDropsEquipo.MultiplicadorTierEsperado), así que el jefe sigue los
//     saltos de rareza del jugador automáticamente.
// Resultado: con equipo de tu nivel (o un poco por debajo) la pelea es ganable;
// con equipo muy inferior, tus números son una fracción y, por la fórmula de daño
// (ataque²/(ataque+defensa)), pierdes. Justo lo que se busca.
//
// Para endurecer/suavizar TODA la mazmorra, toca SOLO la constante DIFICULTAD.
// ─────────────────────────────────────────────────────────────────────────────
public static class GeneradorJefeMazmorra
{
    // ─── Constantes de balance (todas juntas para afinar fácil) ──────────────

    // Pisos del idle que "vale" cada nivel de mazmorra. Sube/baja para acoplar el
    // ritmo de la mazmorra al progreso de pisos. (N=1 → piso 50, N=10 → piso 500…)
    public const int PISOS_POR_NIVEL = 50;

    // Fracción de la potencia ESTIMADA del jugador a ese piso que tiene el jefe.
    //   < 1  → ganable con equipo de tu nivel o un poco por debajo (lo deseado).
    //   = 1  → pelea muy reñida (equipo justo de tu nivel).
    //   > 1  → exige ir sobrado de equipo.
    // Este es el ÚNICO mando para endurecer/suavizar toda la mazmorra de golpe.
    private const double DIFICULTAD = 0.9;

    // Suma ESPERADA del stat base sobre los 9 slots equipados, ANTES de escalar
    // por tier y por piso. Promedios de tirada (de GeneradorEquipo.RangoStatBase):
    //   Daño 20–40 → 30 · Vida 40–80 → 60 · Defensa 15–30 → 22.5
    // Slots (StatBasePorSlot): Arma=Daño; Torso,Pantalones=Defensa;
    //   Casco,Guantes,Botas=Vida; Collar,Anillo,Anillo=accesorio (su stat base se
    //   reparte uniforme entre 5 tipos → 1/5 a cada uno de Daño/Vida/Defensa).
    //   Ataque  = Arma 30            + 3·(1/5)·30   = 48
    //   Vida    = 3·60               + 3·(1/5)·60   = 216
    //   Defensa = 2·22.5            + 3·(1/5)·22.5  = 58.5
    // (Los bonus de tiers altos suman algo más; DIFICULTAD<1 deja ese margen.)
    private const double SUMA_ATAQUE = 48.0;
    private const double SUMA_VIDA = 216.0;
    private const double SUMA_DEFENSA = 58.5;

    // Stats secundarios fijos del jefe (mismas unidades que el motor):
    private const double JEFE_PROB_CRITICO = 0.10;   // 10% de crítico
    private const double JEFE_DANO_CRITICO = 0.50;   // +50% en un crítico
    private const double JEFE_VELOCIDAD = 1.0;       // 1 ataque por segundo

    // ─── API ─────────────────────────────────────────────────────────────────
    // Construye el jefe del nivel indicado (N ≥ 1).
    public static StatsCombate Generar(int nivel)
    {
        int piso = PisoEquivalente(nivel);

        // Mismo escalado que el equipo del jugador a ese piso:
        double escalaPiso = GeneradorEquipo.EscaladoNivelItem(piso);            // lineal +2%/piso
        double tierMedio = TablaDropsEquipo.MultiplicadorTierEsperado(piso, false); // tier típico farmeado
        double escala = escalaPiso * tierMedio * DIFICULTAD;

        double ataque = SUMA_ATAQUE * escala;
        double vida = SUMA_VIDA * escala;
        double defensa = SUMA_DEFENSA * escala;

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
