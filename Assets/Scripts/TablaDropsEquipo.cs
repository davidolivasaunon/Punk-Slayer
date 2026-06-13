using System;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// TABLA DE DROPS DE EQUIPO (tramos por profundidad)
// Cada tramo define los pesos (%) de cada tier a partir de un piso. Las bandas
// se ensanchan y los tiers altos van entrando con la profundidad.
// Superjefes (cada 100): usan el tramo SIGUIENTE (como si estuvieras más hondo)
// y garantizan tier mínimo Raro.
// TODO tuneable: edita los tramos, los pesos o el precio de venta a tu gusto.
// Si añades una rareza nueva al final del enum, añade su peso al final de cada
// tramo donde deba poder salir (los tramos cortos siguen funcionando).
// ─────────────────────────────────────────────────────────────────────────────
public static class TablaDropsEquipo
{
    private struct Tramo
    {
        public int pisoMin;
        public int[] pesos; // por índice de TierEquipo: Comun, Raro, Epico, Legendario, Mitico...

        public Tramo(int pisoMin, int[] pesos)
        {
            this.pisoMin = pisoMin;
            this.pesos = pesos;
        }
    }

    // Ordenados de menor a mayor pisoMin.
    private static readonly Tramo[] Tramos =
    {
        new Tramo(1,    new[] { 100,  0,  0,  0,  0 }),
        new Tramo(100,  new[] {  85, 15,  0,  0,  0 }),
        new Tramo(200,  new[] {  65, 35,  0,  0,  0 }),
        new Tramo(300,  new[] {  45, 45, 10,  0,  0 }),
        new Tramo(500,  new[] {  25, 50, 25,  0,  0 }),
        new Tramo(700,  new[] {  12, 43, 35, 10,  0 }),
        new Tramo(1000, new[] {   5, 30, 40, 22,  3 }),
        new Tramo(1500, new[] {   2, 18, 38, 32, 10 }),
        new Tramo(2500, new[] {   0,  8, 28, 40, 24 }),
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
        if (total <= 0) return TierEquipo.Comun;

        int r = UnityEngine.Random.Range(0, total);
        int acumulado = 0;
        TierEquipo tier = TierEquipo.Comun;

        for (int i = 0; i < pesos.Length; i++)
        {
            acumulado += pesos[i];
            if (r < acumulado) { tier = (TierEquipo)i; break; }
        }

        // Garantía del superjefe: nunca por debajo de Raro.
        if (esSuperjefe && tier < TierEquipo.Raro)
            tier = TierEquipo.Raro;

        return tier;
    }

    // ─── Venta / fundido ─────────────────────────────────────────────────────
    // Precio en Esquirlas Sagradas. Base por tier × (1 + 1% por piso del item).
    public static long PrecioVenta(ItemEquipo item)
    {
        if (item == null) return 0;

        double basePorTier;
        switch (item.tier)
        {
            case TierEquipo.Comun:      basePorTier = 2; break;
            case TierEquipo.Raro:       basePorTier = 5; break;
            case TierEquipo.Epico:      basePorTier = 12; break;
            case TierEquipo.Legendario: basePorTier = 30; break;
            case TierEquipo.Mitico:     basePorTier = 75; break;
            default:                    basePorTier = 2 * Math.Pow(2.5, (int)item.tier); break; // rarezas futuras
        }

        double precio = basePorTier * (1.0 + item.nivelItem * 0.01);
        return (long)Math.Max(1, Math.Floor(precio));
    }
}