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

    // ─── Qué escala con piso/tier y qué no ───────────────────────────────────
    // Solo los stats PLANOS (daño, vida, defensa) crecen con la profundidad. Los
    // PORCENTUALES y de RITMO (crítico, velocidad, %s) se quedan con la tirada
    // base; si no, a piso alto el crítico pasa del 100%, la velocidad se dispara
    // y los multiplicadores de % rompen el equipo.
    private static bool StatBaseEscala(StatCombate s)
    {
        return s == StatCombate.Dano || s == StatCombate.Vida || s == StatCombate.Defensa;
    }

    private static bool BonusEscala(TipoBonusEquipo b)
    {
        switch (b)
        {
            // Solo los PLANOS de combate escalan con piso/tier.
            case TipoBonusEquipo.CombateAtaque:
            case TipoBonusEquipo.CombateVida:
            case TipoBonusEquipo.CombateDefensa:
                return true;
            // Todo lo PORCENTUAL/ritmo se queda con la tirada base:
            //   · % y crítico de combate (si no, crítico > 100%, velocidad disparada).
            //   · % de Esquirlas (idle): si escalara con el piso rompería la economía
            //     de prestigio (multiplicador de esquirlas infinito).
            default:
                return false;
        }
    }

    // Genera una pieza completa.
    public static ItemEquipo GenerarItem(SlotEquipo slot, TierEquipo tier, int nivelItem, double multiplicadorGlobal = 1.0)
    {
        double escala = EquipoUtils.MultiplicadorTier(tier)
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
        item.statBaseValor = Rodar(RangoStatBase(statBase)) * (StatBaseEscala(statBase) ? escala : 1.0);

        // Pool de bonus: SIEMPRE combate; las Esquirlas solo se añaden en accesorios.
        List<TipoBonusEquipo> pool = new List<TipoBonusEquipo>(EquipoUtils.BonusCombate);
        if (EquipoUtils.SlotPermiteEsquirlas(slot))
            pool.Add(TipoBonusEquipo.GlobalEsquirlas);
        Barajar(pool);

        // Bonus rolados: N tipos DISTINTOS del pool.
        int numBonus = EquipoUtils.NumBonusPorTier(tier);
        int cuantos = Mathf.Min(numBonus, pool.Count);
        for (int i = 0; i < cuantos; i++)
        {
            TipoBonusEquipo tipo = pool[i];
            double valor = Rodar(RangoBonus(tipo)) * (BonusEscala(tipo) ? escala : 1.0);
            item.bonus.Add(new BonusEquipo(tipo, valor));
        }

        return item;
    }

    private static double Rodar((double min, double max) rango)
    {
        return UnityEngine.Random.Range((float)rango.min, (float)rango.max);
    }

    private static void Barajar<T>(List<T> lista)
    {
        for (int i = lista.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            T tmp = lista[i];
            lista[i] = lista[j];
            lista[j] = tmp;
        }
    }
}