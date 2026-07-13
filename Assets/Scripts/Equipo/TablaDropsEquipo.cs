using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// TABLA DE DROPS DE EQUIPO (10 tiers, tramos por profundidad)
// Cada tramo define los pesos (%) de cada tier (Tier1..Tier10) a partir de un piso.
// Los tiers altos entran muy escalonados (cada vez más hondo) y con peso bajo, para
// que sean raros. Pensado para un juego "infinito" (pisos muy altos).
// Superjefes (cada 100): tiran como si estuvieras un tramo más profundo y garantizan
// un mínimo de Tier2.
// TODO tuneable: edita los pisoMin, los pesos o el precio de venta a tu gusto.
//
// Entrada aproximada de cada tier:
//   Tier1:1  Tier2:100  Tier3:400  Tier4:1000  Tier5:2000
//   Tier6:3500  Tier7:5500  Tier8:8500  Tier9:13000  Tier10:20000
// ─────────────────────────────────────────────────────────────────────────────
public static class TablaDropsEquipo
{
    private struct Tramo
    {
        public int pisoMin;
        public int[] pesos; // por índice de TierEquipo: Tier1..Tier10

        public Tramo(int pisoMin, int[] pesos)
        {
            this.pisoMin = pisoMin;
            this.pesos = pesos;
        }
    }

    // Ordenados de menor a mayor pisoMin. Índices: 0=Tier1 ... 9=Tier10
    private static readonly Tramo[] Tramos =
    {
        //                       T1   T2   T3   T4   T5   T6   T7   T8  T9  T10
        new Tramo(1,     new[] { 100,   0,   0,   0,   0,   0,   0,   0,  0,  0 }),
        new Tramo(100,   new[] {  90,  15,   0,   0,   0,   0,   0,   0,  0,  0 }),
        new Tramo(400,   new[] {  68,  25,   7,   0,   0,   0,   0,   0,  0,  0 }),
        new Tramo(1000,  new[] {  45,  35,  15,   5,   0,   0,   0,   0,  0,  0 }),
        new Tramo(2000,  new[] {  20,  47,  20,  10,   3,   0,   0,   0,  0,  0 }),
        new Tramo(3500,  new[] {  10,  32,  30,  20,  6,   2,   0,   0,  0,  0 }),
        new Tramo(5500,  new[] {   4,  16,  28,  26,  16,   8,   2,   0,  0,  0 }),
        new Tramo(8500,  new[] {   0,   8,  22,  28,  22,  12,   6,   2,  0,  0 }),
        new Tramo(13000, new[] {   0,   3,  14,  25,  26,  18,   9,   4,  1,  0 }),
        new Tramo(20000, new[] {   0,   0,   7,  18,  26,  22,  14,   8,  3,  2 }),
    };

    private static int IndiceTramo(int piso)
    {
        int idx = 0;
        for (int i = 0; i < Tramos.Length; i++)
            if (piso >= Tramos[i].pisoMin) idx = i;
        return idx;
    }

    public static TierEquipo RodarTier(int piso, bool esSuperjefe)
    {
        int idx = IndiceTramo(Mathf.Max(1, piso));

        // El superjefe tira como si estuvieras un tramo más profundo.
        if (esSuperjefe) idx = Mathf.Min(idx + 1, Tramos.Length - 1);

        int[] pesos = Tramos[idx].pesos;

        int total = 0;
        for (int i = 0; i < pesos.Length; i++) total += pesos[i];
        if (total <= 0) return TierEquipo.Tier1;

        int r = UnityEngine.Random.Range(0, total);
        int acumulado = 0;
        TierEquipo tier = TierEquipo.Tier1;

        for (int i = 0; i < pesos.Length; i++)
        {
            acumulado += pesos[i];
            if (r < acumulado) { tier = (TierEquipo)i; break; }
        }

        // Garantía del superjefe: nunca por debajo de Tier2.
        if (esSuperjefe && tier < TierEquipo.Tier2)
            tier = TierEquipo.Tier2;

        return tier;
    }

    // ─── Probabilidades por tier (para la tabla de botín de la UI) ───────────
    // Devuelve, para ese piso, el % (0..100) de cada tier con probabilidad > 0,
    // normalizado. Usa el MISMO cálculo de pesos y boost que RodarTier, y refleja
    // su garantía: con superjefe, lo que caería en Tier1 se pasa a Tier2 (mínimo
    // Tier2), así la tabla es coherente con lo que realmente dropea.
    public static Dictionary<TierEquipo, float> ProbabilidadesPorTier(int piso, bool esSuperjefe)
    {
        int idx = IndiceTramo(Mathf.Max(1, piso));
        if (esSuperjefe) idx = Mathf.Min(idx + 1, Tramos.Length - 1);

        int[] pesos = Tramos[idx].pesos;
        int total = 0;
        for (int i = 0; i < pesos.Length; i++) total += pesos[i];

        var probabilidades = new Dictionary<TierEquipo, float>();
        if (total <= 0)
        {
            probabilidades[TierEquipo.Tier1] = 100f;
            return probabilidades;
        }

        // Peso efectivo: con superjefe, el peso de Tier1 se acumula en Tier2.
        for (int i = 0; i < pesos.Length; i++)
        {
            int peso = pesos[i];
            TierEquipo tier = (TierEquipo)i;

            if (esSuperjefe && tier == TierEquipo.Tier1)
            {
                continue; // su peso se contará dentro de Tier2
            }
            if (esSuperjefe && tier == TierEquipo.Tier2)
            {
                peso += pesos[(int)TierEquipo.Tier1];
            }

            if (peso > 0)
                probabilidades[tier] = peso * 100f / total;
        }
        return probabilidades;
    }

    // ─── Venta / fundido ─────────────────────────────────────────────────────
    // Precio en CHATARRA SOLO por rareza (no por piso). El factor de piso disparaba
    // el valor; ahora cada tier vale lo mismo da igual a qué profundidad cayera.
    //   T1:5 · T2:12 · T3:31 · T4:78 · T5:195 · T6:488 · T7:1220 · … (×2.5 por tier)
    public static long PrecioVenta(ItemEquipo item)
    {
        if (item == null) return 0;
        return PrecioVentaTier(item.tier);
    }

    // Precio por tier sin necesitar un item (lo usan las estimaciones de valor,
    // p.ej. la recompensa de chatarra de los cofres ligada a esta mazmorra).
    public static long PrecioVentaTier(TierEquipo tier)
    {
        double precio = 5.0 * Math.Pow(2.5, (int)tier);
        return (long)Math.Max(1, Math.Floor(precio));
    }
}