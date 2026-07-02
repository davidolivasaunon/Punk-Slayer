using System;

// ─────────────────────────────────────────────────────────────────────────────
// CÁLCULO DEL "PODER" DEL HÉROE-DIOS  (poder de PERSONAJE, no de pieza)
// El poder ya NO es la suma del "poder" de cada pieza: se calcula sobre los STATS
// AGREGADOS del héroe, para que refleje SINERGIAS reales (la prob. de crítico no
// vale nada sin daño crítico; la defensa multiplica el aguante junto con la vida).
//
// Dos mitades, como en una pelea de verdad:
//   · OFENSIVA (DPS)  = daño por golpe × velocidad, con el crítico ESPERADO:
//        dps = ataque × (1 + probCrit × danoCrit) × velocidad
//   · AGUANTE (EHP)   = vida efectiva teniendo en cuenta la mitigación de la defensa.
//        La mitigación del motor (daño = atk²/(atk+def)) es relativa al ataque del
//        rival; como los jefes de mazmorra son ESPEJOS del jugador, usamos el propio
//        ataque del héroe como referencia:
//        ehp = vida × (1 + PESO_DEFENSA × defensa / ataque)
//
// Poder = √(DPS × EHP): media geométrica → premia builds EQUILIBRADAS (un glass
// cannon sin aguante, o un muro que no pega, puntúan MENOS que uno que hace ambas
// cosas). Es escala-invariante: si todos los stats se multiplican por k, el poder ×k.
//
// Palancas de tuning (súbelas/bájalas y el ranking se reordena):
//   · PESO_DEFENSA → cuánto cuenta la defensa en el aguante.
//   · ESCALA       → tamaño del número final (no cambia el orden, solo la magnitud).
// ─────────────────────────────────────────────────────────────────────────────
public static class EquipoPoder
{
    // Cuánto pesa la defensa en el aguante (EHP). 1 = mitigación "natural" del motor.
    private const double PESO_DEFENSA = 1.0;

    // Escala del número final. Subir = números más grandes (no altera el orden).
    private const double ESCALA = 1.0;

    // Poder de COMBATE del héroe a partir de sus stats de combate agregados.
    public static long PoderCombate(StatsCombate s)
    {
        // Ofensiva: daño esperado por segundo, con el crítico ya promediado.
        double dps = s.ataque * (1.0 + s.probCritico * s.danoCritico) * s.velocidadAtaque;

        // Aguante: vida efectiva. La defensa se mide contra ataques de la propia
        // magnitud del héroe (StatsCombate garantiza ataque ≥ 1, así que sin /0).
        double ehp = s.vida * (1.0 + PESO_DEFENSA * s.defensa / s.ataque);

        double poder = Math.Sqrt(dps * ehp) * ESCALA;

        if (double.IsNaN(poder) || poder < 0) return 0;
        if (double.IsInfinity(poder) || poder >= long.MaxValue) return long.MaxValue;
        return (long)Math.Round(poder);
    }
}
