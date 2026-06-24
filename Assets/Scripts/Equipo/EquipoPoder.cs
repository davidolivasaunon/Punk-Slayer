using System;

// ─────────────────────────────────────────────────────────────────────────────
// CÁLCULO DEL "PODER" DEL EQUIPAMIENTO
// El poder de una pieza = suma de sus stats convertidos a "puntos de poder".
// Como statBaseValor y los bonus YA vienen escalados por tier × profundidad desde
// el generador, el poder refleja automáticamente la rareza y el piso de la pieza.
// Los PESOS de abajo son la única palanca: homogeneízan stats heterogéneos
// (vida grande vs ataque vs crítico en fracción) y deciden qué "vale" más.
// Tuneables a gusto; súbelos/bájalos y el ranking se reordena en consecuencia.
// ─────────────────────────────────────────────────────────────────────────────
public static class EquipoPoder
{
    // Puntos de poder por unidad de cada stat.
    private const double PESO_ATAQUE     = 1.0;   // 1 de daño = 1 punto
    private const double PESO_VIDA       = 0.15;  // la vida es numéricamente grande
    private const double PESO_DEFENSA    = 0.6;
    private const double PESO_PROB_CRIT  = 2000;  // fracción: 0.01 (1%) = 20 puntos
    private const double PESO_DANO_CRIT  = 400;   // fracción: 0.10 (+10%) = 40 puntos
    private const double PESO_PCT        = 600;   // %ataque/%vida/%defensa: 0.02 = 12 puntos
    private const double PESO_VELOCIDAD  = 600;   // vel. ataque: 0.02 = 12 puntos
    private const double PESO_ESQUIRLAS  = 0;     // utilidad, no combate (0 = no cuenta para el poder)

    public static double PesoStat(StatCombate s)
    {
        switch (s)
        {
            case StatCombate.Dano:        return PESO_ATAQUE;
            case StatCombate.Vida:        return PESO_VIDA;
            case StatCombate.Defensa:     return PESO_DEFENSA;
            case StatCombate.ProbCritico: return PESO_PROB_CRIT;
            case StatCombate.DanoCritico: return PESO_DANO_CRIT;
            default:                      return 1.0;
        }
    }

    public static double PesoBonus(TipoBonusEquipo t)
    {
        switch (t)
        {
            case TipoBonusEquipo.CombateAtaque:          return PESO_ATAQUE;
            case TipoBonusEquipo.CombateVida:            return PESO_VIDA;
            case TipoBonusEquipo.CombateDefensa:         return PESO_DEFENSA;
            case TipoBonusEquipo.CombateProbCritico:     return PESO_PROB_CRIT;
            case TipoBonusEquipo.CombateDanoCritico:     return PESO_DANO_CRIT;
            case TipoBonusEquipo.CombateAtaquePct:
            case TipoBonusEquipo.CombateVidaPct:
            case TipoBonusEquipo.CombateDefensaPct:      return PESO_PCT;
            case TipoBonusEquipo.CombateVelocidadAtaque: return PESO_VELOCIDAD;
            case TipoBonusEquipo.GlobalEsquirlas:        return PESO_ESQUIRLAS;
            default:                                     return 0;
        }
    }

    // Poder de una pieza individual.
    public static long PoderItem(ItemEquipo item)
    {
        if (item == null) return 0;

        double p = item.statBaseValor * PesoStat(item.statBaseTipo);

        if (item.bonus != null)
            for (int i = 0; i < item.bonus.Count; i++)
                p += item.bonus[i].valor * PesoBonus(item.bonus[i].tipo);

        if (double.IsNaN(p) || p < 0) return 0;
        if (double.IsInfinity(p)) return long.MaxValue;

        return (long)Math.Round(p);
    }
}