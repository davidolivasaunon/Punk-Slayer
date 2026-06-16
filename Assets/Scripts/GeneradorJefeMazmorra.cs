using System;
using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────────────────────
// GENERADOR DEL JEFE DE MAZMORRA  (lógica pura, sin MonoBehaviour)
// · Dado un nivel de mazmorra N (1, 2, 3, …) produce los StatsCombate del jefe.
// · Cada nivel se mapea a un "piso equivalente" del idle.
//
// FILOSOFÍA DE BALANCE: el jefe NO usa una curva inventada, sino que es un ESPEJO
// del equipo que el jugador tendría a ese piso, a fracción DIFICULTAD. La clave es
// que la estimación del equipo es FIEL: no mira solo ataque/vida/defensa base, sino
// que GENERA loadouts completos con el generador REAL y los agrega como
// GestorEquipoDios, de modo que incluye TODOS los modificadores (bonus de ataque/
// vida/defensa planos y %, prob. crítico, daño crítico y velocidad) — que a tier
// alto pesan más que el stat base. Así la dificultad sigue al jugador para siempre,
// incluidos sus saltos de tier y la acumulación de bonus, sin tocar constantes.
//
// Para endurecer/suavizar TODA la mazmorra, toca SOLO la constante DIFICULTAD.
// ─────────────────────────────────────────────────────────────────────────────
public static class GeneradorJefeMazmorra
{
    // ─── Constantes de balance (todas juntas para afinar fácil) ──────────────

    // Pisos del idle que "vale" cada nivel de mazmorra. (N=1 → piso 50, N=10 → 500…)
    public const int PISOS_POR_NIVEL = 50;

    // Fracción de la potencia ESTIMADA del jugador a ese piso que tiene el jefe.
    //   < 1  → ganable con equipo de tu nivel o un poco por debajo (lo deseado).
    //   = 1  → pelea muy reñida (equipo justo de tu nivel).
    //   > 1  → exige ir sobrado de equipo.
    // ÚNICO mando para endurecer/suavizar toda la mazmorra de golpe.
    private const double DIFICULTAD = 1.15;

    // Cuántos loadouts se promedian para estimar el equipo del jugador. Más
    // muestras = estimación más estable (suaviza la varianza de tiers y rolls).
    private const int MUESTRAS_ESTIMACION = 24;

    // ─── API ─────────────────────────────────────────────────────────────────
    // Construye el jefe del nivel indicado (N ≥ 1).
    public static StatsCombate Generar(int nivel)
    {
        int piso = PisoEquivalente(nivel);
        StatsCombate jugador = EstimarEquipoDios(piso);

        // El jefe espeja al jugador: aguante y pegada a fracción DIFICULTAD, y
        // HEREDA prob./daño crítico y velocidad estimados, para que su amenaza
        // escale con cuánto pesan de verdad esos modificadores a esa profundidad.
        return new StatsCombate(
            jugador.ataque * DIFICULTAD,
            jugador.vida * DIFICULTAD,
            jugador.defensa * DIFICULTAD,
            jugador.probCritico,
            jugador.danoCritico,
            jugador.velocidadAtaque);
    }

    // Piso del idle equivalente a un nivel de mazmorra (para tier y nivel del item
    // de recompensa). Se expone para que el controlador no duplique la fórmula.
    public static int PisoEquivalente(int nivel)
    {
        return Math.Max(1, nivel) * PISOS_POR_NIVEL;
    }

    // ─── Estimación FIEL del equipo del Dios a un piso ───────────────────────
    // Genera MUESTRAS_ESTIMACION loadouts completos (9 piezas) al tier típico del
    // piso con el generador REAL y promedia sus stats agregados como hace
    // GestorEquipoDios. Incluye, por tanto, todos los bonus, no solo el stat base.
    public static StatsCombate EstimarEquipoDios(int piso)
    {
        piso = Math.Max(1, piso);

        // Sembramos el RNG por piso para que el jefe de un nivel sea ESTABLE entre
        // peleas, y guardamos/restauramos el estado global para NO alterar los
        // drops reales del juego (que también usan UnityEngine.Random).
        UnityEngine.Random.State estadoPrevio = UnityEngine.Random.state;
        UnityEngine.Random.InitState(unchecked(piso * 73856093) ^ 0x5f3759df);

        double atk = 0, vida = 0, def = 0, prob = 0, danoC = 0, velBonus = 0;
        SlotEquipo[] slots = (SlotEquipo[])Enum.GetValues(typeof(SlotEquipo));

        for (int s = 0; s < MUESTRAS_ESTIMACION; s++)
        {
            // Un loadout: una pieza por cada slot + un segundo anillo (hay 2 huecos).
            // Usamos esSuperjefe:true porque el equipo REAL del jugador sale de las
            // recompensas de mazmorra (que usan ese boost de tier); con tiers
            // normales se infravaloraba al jugador y el jefe salía flojo.
            List<ItemEquipo> loadout = new List<ItemEquipo>(slots.Length + 1);
            foreach (SlotEquipo slot in slots)
                loadout.Add(GeneradorEquipo.GenerarItem(slot, TablaDropsEquipo.RodarTier(piso, true), piso));
            loadout.Add(GeneradorEquipo.GenerarItem(SlotEquipo.Anillo, TablaDropsEquipo.RodarTier(piso, true), piso));

            // Agregación idéntica a GestorEquipoDios (plano × (1 + %)).
            atk += AgregarConPct(loadout, StatCombate.Dano, TipoBonusEquipo.CombateAtaque, TipoBonusEquipo.CombateAtaquePct);
            vida += AgregarConPct(loadout, StatCombate.Vida, TipoBonusEquipo.CombateVida, TipoBonusEquipo.CombateVidaPct);
            def += AgregarConPct(loadout, StatCombate.Defensa, TipoBonusEquipo.CombateDefensa, TipoBonusEquipo.CombateDefensaPct);
            prob += SumaStatBase(loadout, StatCombate.ProbCritico) + SumaBonus(loadout, TipoBonusEquipo.CombateProbCritico);
            danoC += SumaStatBase(loadout, StatCombate.DanoCritico) + SumaBonus(loadout, TipoBonusEquipo.CombateDanoCritico);
            velBonus += SumaBonus(loadout, TipoBonusEquipo.CombateVelocidadAtaque);
        }

        UnityEngine.Random.state = estadoPrevio; // restaura el RNG del juego

        double m = MUESTRAS_ESTIMACION;
        // velocidad: igual que DesdeDios → base + bonus de equipo.
        return new StatsCombate(
            atk / m, vida / m, def / m,
            prob / m, danoC / m,
            StatsCombate.VELOCIDAD_BASE + velBonus / m);
    }

    // plano = statBase(tipo) + bonusPlano; resultado = plano × (1 + bonus%).
    private static double AgregarConPct(List<ItemEquipo> items, StatCombate statBase,
                                        TipoBonusEquipo bonusPlano, TipoBonusEquipo bonusPct)
    {
        double plano = SumaStatBase(items, statBase) + SumaBonus(items, bonusPlano);
        return plano * (1.0 + SumaBonus(items, bonusPct));
    }

    private static double SumaStatBase(List<ItemEquipo> items, StatCombate stat)
    {
        double total = 0.0;
        for (int i = 0; i < items.Count; i++)
            if (items[i] != null && items[i].statBaseTipo == stat) total += items[i].statBaseValor;
        return total;
    }

    private static double SumaBonus(List<ItemEquipo> items, TipoBonusEquipo tipo)
    {
        double total = 0.0;
        for (int i = 0; i < items.Count; i++)
        {
            ItemEquipo item = items[i];
            if (item == null || item.bonus == null) continue;
            for (int b = 0; b < item.bonus.Count; b++)
                if (item.bonus[b].tipo == tipo) total += item.bonus[b].valor;
        }
        return total;
    }
}
