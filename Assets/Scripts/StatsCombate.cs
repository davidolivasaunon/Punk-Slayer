using System;

// ─────────────────────────────────────────────────────────────────────────────
// STATS DE COMBATE  (snapshot plano y serializable de un combatiente)
// · Lógica PURA: sin MonoBehaviour, sin UI, sin UnityEngine.Random.
// · Es el dato de entrada del MotorCombate. Sirve igual para el Dios del jugador
//   (factory DesdeDios) que para enemigos de mazmorra o rivales de arena
//   (constructor manual). Al ser un snapshot plano se puede congelar/serializar
//   para reproducir un combate de arena asíncrona de forma determinista.
//
// CONVENCIONES DEL MOTOR (el snapshot ya viene normalizado a estas unidades):
//   · probCritico     → probabilidad en 0..1 (0.25 = 25%).
//   · danoCritico     → multiplicador EXTRA (0.5 = +50% de daño en un crítico).
//   · velocidadAtaque → ataques por segundo (con un mínimo garantizado > 0).
// ─────────────────────────────────────────────────────────────────────────────
[Serializable]
public struct StatsCombate
{
    public double ataque;          // poder ofensivo (≥ 1)
    public double vida;            // vida máxima (≥ 1)
    public double defensa;         // mitigación (≥ 0)
    public double probCritico;     // 0..1
    public double danoCritico;     // multiplicador extra (0.5 = +50%)
    public double velocidadAtaque; // ataques por segundo (≥ VELOCIDAD_MINIMA)

    // ─── Constantes de normalización ─────────────────────────────────────────
    // Velocidad base del Dios cuando no tiene bonus de equipo. Hoy
    // GestorEquipoDios.ObtenerVelocidadAtaque() SOLO suma el bonus de las piezas
    // (puede ser 0 sin equipo), así que el motor necesita una base para que el
    // combatiente siempre ataque. 1 at/s = un ataque por segundo.
    public const double VELOCIDAD_BASE = 1.0;

    // Suelo absoluto de velocidad: nunca por debajo de esto, para que el tiempo
    // entre ataques (1/velocidad) sea finito y no haya combates infinitos.
    public const double VELOCIDAD_MINIMA = 0.2; // 1 ataque cada 5 s como tope inferior

    // ─── Constructor completo ────────────────────────────────────────────────
    // Pensado para definir enemigos de mazmorra y rivales de arena a mano.
    // Aplica los mismos mínimos de robustez que el factory para garantizar que
    // el motor nunca divida por cero ni se cuelgue.
    public StatsCombate(double ataque, double vida, double defensa,
                        double probCritico, double danoCritico, double velocidadAtaque)
    {
        this.ataque = Math.Max(1.0, ataque);
        this.vida = Math.Max(1.0, vida);
        this.defensa = Math.Max(0.0, defensa);
        // probCritico se mantiene dentro de 0..1 por seguridad.
        this.probCritico = Clamp01(probCritico);
        // danoCritico es un multiplicador extra: nunca negativo (no "cura" al pegar).
        this.danoCritico = Math.Max(0.0, danoCritico);
        this.velocidadAtaque = Math.Max(VELOCIDAD_MINIMA, velocidadAtaque);
    }

    // ─── Factory: snapshot del Dios del jugador ──────────────────────────────
    // Lee GestorEquipoDios.Instance (única dependencia con el resto del juego)
    // y normaliza cada stat a las unidades que espera el motor.
    //
    // Notas tras VERIFICAR GestorEquipoDios.cs en el repo:
    //   · ObtenerProbCritico(): ya está en fracción 0..1 (las piezas guardan
    //     valores tipo 0.01..0.02). Solo la acotamos a 0..1 por si el equipo
    //     acumulara más de 100%.
    //   · ObtenerDanoCritico(): ya es un multiplicador extra (0.08 = +8%). Se
    //     usa tal cual; solo evitamos negativos.
    //   · ObtenerVelocidadAtaque(): SOLO suma el bonus de equipo y puede ser 0.
    //     Por eso sumamos VELOCIDAD_BASE y aplicamos VELOCIDAD_MINIMA.
    public static StatsCombate DesdeDios()
    {
        GestorEquipoDios g = GestorEquipoDios.Instance;
        if (g == null)
        {
            // Sin gestor (p. ej. en pruebas aisladas): combatiente mínimo válido.
            return new StatsCombate(1.0, 1.0, 0.0, 0.0, 0.0, VELOCIDAD_BASE);
        }

        return new StatsCombate(
            ataque: g.ObtenerAtaque(),
            vida: g.ObtenerVida(),
            defensa: g.ObtenerDefensa(),
            probCritico: g.ObtenerProbCritico(),            // ya en 0..1
            danoCritico: g.ObtenerDanoCritico(),            // ya es multiplicador
            velocidadAtaque: VELOCIDAD_BASE + g.ObtenerVelocidadAtaque() // bonus → at/s
        );
    }

    private static double Clamp01(double v)
    {
        if (v < 0.0) return 0.0;
        if (v > 1.0) return 1.0;
        return v;
    }
}
