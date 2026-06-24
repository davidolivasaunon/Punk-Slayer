using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// GENERADOR DE ÍTEMS DEL HÉROE-DIOS
// Valor final = roll(min,max) × MultiplicadorTier × EscaladoNivelItem(piso) × multiplicadorGlobal
// Los rangos base de abajo son la palanca de balance. Porcentajes como fracción: 0.02 = +2%.
// El bonus global de Esquirlas SOLO puede salir en accesorios (collar/anillos).
// ─────────────────────────────────────────────────────────────────────────────
public static class GeneradorEquipo
{
    // Cuánto crece la magnitud por piso (lineal). 1.0 en el piso 1.
    private const double FACTOR_ESCALADO_POR_PISO = 0.02; // +2% por piso

    public static double EscaladoNivelItem(int nivelItem)
    {
        int piso = Mathf.Max(1, nivelItem);
        return 1.0 + (piso - 1) * FACTOR_ESCALADO_POR_PISO;
    }

    // Rango base del STAT DE COMBATE BASE (según el tipo de stat).
    private static (double min, double max) RangoStatBase(StatCombate stat)
    {
        switch (stat)
        {
            case StatCombate.Dano:        return (20, 40);
            case StatCombate.Vida:        return (40, 80);
            case StatCombate.Defensa:     return (15, 30);
            case StatCombate.DanoCritico: return (0.08, 0.15);
            case StatCombate.ProbCritico: return (0.01, 0.02);
            default:                      return (10, 20);
        }
    }

    // Rango base de cada BONUS rolado.
    private static (double min, double max) RangoBonus(TipoBonusEquipo tipo)
    {
        switch (tipo)
        {
            // Global (idle)
            case TipoBonusEquipo.GlobalEsquirlas:
                return (0.01, 0.03);

            // Combate (Dios) — planos
            case TipoBonusEquipo.CombateAtaque:  return (10, 30);
            case TipoBonusEquipo.CombateVida:    return (20, 60);
            case TipoBonusEquipo.CombateDefensa: return (8, 20);

            // Combate (Dios) — porcentajes
            case TipoBonusEquipo.CombateAtaquePct:
            case TipoBonusEquipo.CombateVidaPct:
            case TipoBonusEquipo.CombateDefensaPct:
                return (0.01, 0.03);
            case TipoBonusEquipo.CombateProbCritico:
                return (0.005, 0.015);
            case TipoBonusEquipo.CombateVelocidadAtaque:
                return (0.01, 0.03);
            case TipoBonusEquipo.CombateDanoCritico:
                return (0.05, 0.12);

            default:
                return (0.01, 0.03);
        }
    }

    // ─── Escalado de magnitud por naturaleza del stat ────────────────────────
    // PLANOS (daño/vida/defensa): crecen con tier × PISO, sin tope (los necesita el
    //   idle/poder). El resto NO usa el piso (rompería crítico, velocidad y la
    //   economía de esquirlas), pero su rango SÍ crece con el TIER, de forma
    //   acotada, con tres ritmos distintos:
    //     · Crítico (probabilidad): el más suave, no debe dispararse.
    //     · %s de ataque/vida/defensa: el más agresivo (gran salto entre tiers).
    //     · Resto (daño crítico, velocidad, esquirlas): agresivo.
    //   Tier1 siempre ×1; los tiers altos son MUCHO mejores que los bajos.

    private const double TIER_CRITICO_POR_NIVEL = 0.5;     // prob. crítico: lineal, acotada → T10 ×5.5
    private const double TIER_PORCENTUAL_RATIO = 1.35;     // daño crít/velocidad/esquirlas → T10 ×~14.9
    private const double TIER_PCT_COMBATE_RATIO = 1.45;    // %s ataque/vida/defensa → T10 ×~24

    private static double MultTierCritico(TierEquipo tier)
    {
        return 1.0 + (int)tier * TIER_CRITICO_POR_NIVEL;
    }

    private static double MultTierPorcentual(TierEquipo tier)
    {
        return Math.Pow(TIER_PORCENTUAL_RATIO, (int)tier);
    }

    private static double MultTierPctCombate(TierEquipo tier)
    {
        return Math.Pow(TIER_PCT_COMBATE_RATIO, (int)tier);
    }

    // Multiplicador de magnitud de un STAT BASE. escalaPlano = tier × piso (planos).
    private static double EscalaStatBase(StatCombate s, double escalaPlano, TierEquipo tier)
    {
        switch (s)
        {
            case StatCombate.Dano:
            case StatCombate.Vida:
            case StatCombate.Defensa:
                return escalaPlano;                  // plano: escala con piso
            case StatCombate.ProbCritico:
                return MultTierCritico(tier);        // crítico: suave, sin piso
            case StatCombate.DanoCritico:
            default:
                return MultTierPorcentual(tier);     // % agresivo, sin piso
        }
    }

    // Multiplicador de magnitud de un BONUS. escalaPlano = tier × piso (planos).
    private static double EscalaBonus(TipoBonusEquipo b, double escalaPlano, TierEquipo tier)
    {
        switch (b)
        {
            case TipoBonusEquipo.CombateAtaque:
            case TipoBonusEquipo.CombateVida:
            case TipoBonusEquipo.CombateDefensa:
                return escalaPlano;                  // planos: escalan con piso
            case TipoBonusEquipo.CombateProbCritico:
                return MultTierCritico(tier);        // crítico: suave
            case TipoBonusEquipo.CombateAtaquePct:
            case TipoBonusEquipo.CombateVidaPct:
            case TipoBonusEquipo.CombateDefensaPct:
                return MultTierPctCombate(tier);     // %s de combate: el más agresivo
            default:
                // Daño crítico, velocidad y esquirlas: agresivo.
                return MultTierPorcentual(tier);
        }
    }

    // Genera una pieza completa.
    public static ItemEquipo GenerarItem(SlotEquipo slot, TierEquipo tier, int nivelItem, double multiplicadorGlobal = 1.0)
    {
        // Escala de los stats PLANOS: crece con tier y piso (sin tope).
        double escalaPlano = EquipoUtils.MultiplicadorTier(tier)
                             * EscaladoNivelItem(nivelItem)
                             * Math.Max(1.0, multiplicadorGlobal);

        ItemEquipo item = new ItemEquipo
        {
            id = Guid.NewGuid().ToString(),
            slot = slot,
            tier = tier,
            nivelItem = Mathf.Max(1, nivelItem)
        };

        // Imagen del item: índice aleatorio dentro de la pool de arte de ese (slot, tier).
        int poolArte = CatalogoArteEquipo.Instance != null ? CatalogoArteEquipo.Instance.Cantidad(slot, tier) : 0;
        item.idArte = poolArte > 0 ? UnityEngine.Random.Range(0, poolArte) : 0;

        // Stat de combate base: fijo por slot, o aleatorio en accesorios (collar/anillos).
        StatCombate statBase = EquipoUtils.StatBasePorSlot(slot)
            ?? EquipoUtils.StatsBaseAccesorio[UnityEngine.Random.Range(0, EquipoUtils.StatsBaseAccesorio.Length)];

        item.statBaseTipo = statBase;
        item.statBaseValor = Rodar(RangoStatBase(statBase)) * EscalaStatBase(statBase, escalaPlano, tier);

        // Pool de bonus: SIEMPRE combate; las Esquirlas solo se añaden en accesorios.
        List<TipoBonusEquipo> pool = new List<TipoBonusEquipo>(EquipoUtils.BonusCombate);
        if (EquipoUtils.SlotPermiteEsquirlas(slot))
            pool.Add(TipoBonusEquipo.GlobalEsquirlas);

        // Bonus rolados: N del pool CON REPETICIÓN (un mismo substat puede salir
        // varias veces en la misma pieza; se eligen de forma independiente).
        int numBonus = EquipoUtils.NumBonusPorTier(tier);
        for (int i = 0; i < numBonus; i++)
        {
            TipoBonusEquipo tipo = pool[UnityEngine.Random.Range(0, pool.Count)];
            double valor = Rodar(RangoBonus(tipo)) * EscalaBonus(tipo, escalaPlano, tier);
            item.bonus.Add(new BonusEquipo(tipo, valor));
        }

        return item;
    }

    // Genera UN bonus suelto con las MISMAS reglas que GenerarItem (tipo del pool
    // según el slot, con repetición posible, y magnitud por tier). Para los rerolls
    // con chatarra: se sustituye cada substat no bloqueado por uno de estos.
    public static BonusEquipo GenerarBonusSuelto(SlotEquipo slot, TierEquipo tier, int nivelItem)
    {
        double escalaPlano = EquipoUtils.MultiplicadorTier(tier)
                             * EscaladoNivelItem(nivelItem);

        List<TipoBonusEquipo> pool = new List<TipoBonusEquipo>(EquipoUtils.BonusCombate);
        if (EquipoUtils.SlotPermiteEsquirlas(slot))
            pool.Add(TipoBonusEquipo.GlobalEsquirlas);

        TipoBonusEquipo tipo = pool[UnityEngine.Random.Range(0, pool.Count)];
        double valor = Rodar(RangoBonus(tipo)) * EscalaBonus(tipo, escalaPlano, tier);
        return new BonusEquipo(tipo, valor);
    }

    // Rango EFECTIVO (mín, máx) en que rolaría un bonus de ese tipo en una pieza de
    // ese tier/piso, ya aplicada la escala. Para que la UI de forja muestre entre
    // qué valores se rola cada substat.
    public static (double min, double max) RangoEfectivoBonus(TipoBonusEquipo tipo, TierEquipo tier, int nivelItem)
    {
        double escalaPlano = EquipoUtils.MultiplicadorTier(tier) * EscaladoNivelItem(nivelItem);
        double mult = EscalaBonus(tipo, escalaPlano, tier);
        (double min, double max) r = RangoBonus(tipo);
        return (r.min * mult, r.max * mult);
    }

    private static double Rodar((double min, double max) rango)
    {
        return UnityEngine.Random.Range((float)rango.min, (float)rango.max);
    }
}