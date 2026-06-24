using System;

// ─────────────────────────────────────────────────────────────────────────────
// ELO DE ARENA  (lógica pura del cálculo de puntuación)
// · ELO clásico de una cara: solo cambia TU rating (al rival asíncrono no le baja,
//   porque UGS solo deja escribir tu propia entrada del leaderboard).
// · Ganas más venciendo a alguien por encima y poco a uno muy por debajo; al
//   perder restas (más cuanto más débil era el rival).
// · Suelos para que ganar siempre sume algo y perder siempre reste algo.
// Constantes juntas para calibrar.
// ─────────────────────────────────────────────────────────────────────────────
public static class ArenaElo
{
    public const double RATING_BASE = 1000.0; // puntos de salida de un jugador nuevo
    public const double K = 32.0;             // sensibilidad del cambio por combate
    public const int GANANCIA_MINIMA = 5;     // ganar siempre suma al menos esto
    public const int PERDIDA_MINIMA = 1;      // perder siempre resta al menos esto

    // Variación de puntos para el atacante tras un combate.
    public static int Delta(double ratingPropio, double ratingRival, bool victoria)
    {
        double esperado = 1.0 / (1.0 + Math.Pow(10.0, (ratingRival - ratingPropio) / 400.0));
        double s = victoria ? 1.0 : 0.0;
        int delta = (int)Math.Round(K * (s - esperado));

        if (victoria) return Math.Max(GANANCIA_MINIMA, delta);
        return Math.Min(-PERDIDA_MINIMA, delta);
    }

    // Nuevo rating tras aplicar el delta, sin bajar de 0.
    public static double NuevoRating(double ratingPropio, double ratingRival, bool victoria)
    {
        double nuevo = ratingPropio + Delta(ratingPropio, ratingRival, victoria);
        return Math.Max(0.0, nuevo);
    }
}
