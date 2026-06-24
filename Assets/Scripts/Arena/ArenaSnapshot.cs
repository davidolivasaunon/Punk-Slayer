using System;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// SNAPSHOT DE ARENA  (foto del equipo del dios de un jugador, para PvP asíncrono)
// · Es lo que se guarda como METADATA en el leaderboard de arena, para que otros
//   jugadores puedan pelear contra tu equipo sin acceder a tu partida.
// · Serializable y plano (JsonUtility) → viaja como JSON en la metadata.
// · Incluye los 6 stats de combate (ya normalizados) + el poder de equipo, para
//   poder mostrar la info del rival y reconstruir su StatsCombate al pelear.
// ─────────────────────────────────────────────────────────────────────────────
[Serializable]
public class ArenaSnapshot
{
    public double ataque;
    public double vida;
    public double defensa;
    public double probCritico;
    public double danoCritico;
    public double velocidadAtaque;
    public long poder;   // CalcularPoderEquipo (para mostrar/ordenar)

    public ArenaSnapshot() { }

    // Construye el snapshot del Dios LOCAL (mi equipo actual).
    public static ArenaSnapshot DesdeDios()
    {
        StatsCombate s = StatsCombate.DesdeDios();
        long poder = GestorEquipoDios.Instance != null
            ? GestorEquipoDios.Instance.CalcularPoderEquipo()
            : 0;

        return new ArenaSnapshot
        {
            ataque = s.ataque,
            vida = s.vida,
            defensa = s.defensa,
            probCritico = s.probCritico,
            danoCritico = s.danoCritico,
            velocidadAtaque = s.velocidadAtaque,
            poder = poder
        };
    }

    // Reconstruye los StatsCombate del rival para meterlo en el motor de combate.
    // El constructor de StatsCombate ya aplica los mínimos de robustez.
    public StatsCombate AStatsCombate()
    {
        return new StatsCombate(ataque, vida, defensa, probCritico, danoCritico, velocidadAtaque);
    }

    public string ToJson()
    {
        return JsonUtility.ToJson(this);
    }

    // Parsea un snapshot desde la metadata (string JSON). Devuelve null si falla.
    public static ArenaSnapshot FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonUtility.FromJson<ArenaSnapshot>(json); }
        catch { return null; }
    }
}
