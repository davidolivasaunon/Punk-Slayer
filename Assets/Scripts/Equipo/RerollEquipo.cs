using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// REROLL DE EQUIPO  (lógica PURA, sin MonoBehaviour)
// · Re-rola los substats (bonus) NO bloqueados de una pieza, con las mismas reglas
//   de generación. Los bloqueados no se tocan.
// · Coste por roll en chatarra: 100 × 2^(substats bloqueados). Con TODOS los
//   substats bloqueados no se permite rolear.
//     1 substat:  0 bloq → 100
//     2 substats: 0 → 100 · 1 → 200
//     3 substats: 0 → 100 · 1 → 200 · 2 → 400
//     …y así (cada bloqueo dobla el coste).
// ─────────────────────────────────────────────────────────────────────────────
public static class RerollEquipo
{
    // Coste base de un roll sin nada bloqueado. (Tuneable.)
    public const long COSTO_BASE = 100;

    // Coste de un roll según cuántos substats hay bloqueados: COSTO_BASE × 2^bloq.
    public static long Costo(int bloqueados)
    {
        int b = Mathf.Clamp(bloqueados, 0, 40); // tope para no desbordar el shift
        return COSTO_BASE * (1L << b);
    }

    // Cuenta cuántos substats están bloqueados.
    public static int ContarBloqueados(IReadOnlyList<bool> bloqueados)
    {
        if (bloqueados == null) return 0;
        int n = 0;
        for (int i = 0; i < bloqueados.Count; i++)
            if (bloqueados[i]) n++;
        return n;
    }

    // ¿Se puede rolear? Hace falta al menos un substat y que NO estén todos bloqueados.
    public static bool PuedeRolear(ItemEquipo item, int bloqueados)
    {
        if (item == null || item.bonus == null) return false;
        int n = item.bonus.Count;
        if (n <= 0) return false;
        return bloqueados < n;
    }

    // Re-rola in place los substats NO bloqueados (tipo + valor). No cambia el
    // número de substats. Devuelve cuántos se cambiaron.
    public static int Rerolear(ItemEquipo item, IReadOnlyList<bool> bloqueados)
    {
        if (item == null || item.bonus == null) return 0;

        int cambiados = 0;
        for (int i = 0; i < item.bonus.Count; i++)
        {
            bool bloqueado = bloqueados != null && i < bloqueados.Count && bloqueados[i];
            if (bloqueado) continue;

            item.bonus[i] = GeneradorEquipo.GenerarBonusSuelto(item.slot, item.tier, item.nivelItem);
            cambiados++;
        }
        return cambiados;
    }
}
