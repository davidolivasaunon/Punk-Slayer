using System;
using System.Collections.Generic;

[Serializable]
public class SaveData
{
    public int saveVersion = 1;

    // Pensado para futuro online/rankings
    public string playerId;

    // Progreso principal
    public double oroActual;
    public int nivelActual;
    public int punksDerrotados;
    public int nivelMaximoDesbloqueado = 1;
    public bool avanceAutomatico = true;

    // Estado de jefe
    public bool esNivelDeJefe;
    public float tiempoJefeRestante;

    // Fecha del último guardado, útil para ganancias offline más adelante
    public long ultimaFechaGuardadoUtcTicks;

    // Héroes y mejoras
   public List<HeroeSaveData> heroes = new List<HeroeSaveData>();

    // Cooldowns de habilidades activas
    public List<ActiveSkillCooldownSaveData> habilidadesActivas = new List<ActiveSkillCooldownSaveData>();

    // Prestigio / Purga Sagrada
    public long esquirlasSagradas = 0;
    public int totalPurgasRealizadas = 0;
    public bool primeraPurgaRealizada = false;

    // Amuletos de prestigio (id + nivel).
    public List<AmuletoPrestigioSaveData> amuletosPrestigio = new List<AmuletoPrestigioSaveData>();

    // Equipamiento del héroe-dios (UN solo loadout, permanente, sobrevive a la purga).
    // Campos renombrados respecto a la versión de dos loadouts: los saves antiguos
    // no los rellenan, así que el equipo arranca limpio sin tocar el resto del progreso.
    public List<ItemEquipo> equipoInventario = new List<ItemEquipo>();
    public List<ItemEquipo> equipoEquipado = new List<ItemEquipo>();
    public List<int> equipoPosiciones = new List<int>();

    // Nick del jugador para el ranking (campo nuevo al final, retrocompatible).
    public string nick = "";

    // Avatar/personaje elegido por el jugador (id de FichaCombatiente). Campo nuevo
    // al final → retrocompatible: un save antiguo lo trae vacío y PerfilJugador cae
    // al héroe por defecto. NO se resetea con la Purga (es cosmético/identidad).
    public string avatarSeleccionado = "";
    // Chatarra: moneda obtenida al vender equipo. Servirá para re-rolear SOLO los bonus
    // de las piezas (re-roll futuro, aún no implementado). Campo nuevo, retrocompatible.
    public long chatarra = 0;

    // ─── Mazmorras PvE ────────────────────────────────────────────────────────
    // Estado POR mazmorra (intentos y progreso propios de cada tipo). Campo nuevo
    // al final → retrocompatible: un save antiguo trae la lista vacía y los estados
    // se crean al vuelo con defaults (nivel 0, 3 intentos). NO se resetea con la
    // Purga Sagrada (el progreso de mazmorra sobrevive al prestigio).
    public List<EstadoMazmorra> mazmorras = new List<EstadoMazmorra>();

    // ─── Arena PvP ────────────────────────────────────────────────────────────
    // Solo los combates diarios y su fecha de reset (la PUNTUACIÓN vive en el
    // leaderboard de arena de UGS). Campo nuevo al final → retrocompatible.
    // NO se resetea con la Purga Sagrada.
    public EstadoArena arena = new EstadoArena();
}

// Estado persistente de UNA mazmorra (identificada por su id de tipo).
[Serializable]
public class EstadoMazmorra
{
    public string id;               // identificador del tipo, ej. "equipo"
    public int nivelSuperado = 0;   // nivel más alto completado (0 = ninguno)
    public int intentos = 3;        // intentos restantes hoy
    public string fechaReset = "";  // "yyyy-MM-dd" (UTC) del último reset
}

// Estado persistente de la Arena (combates diarios; la puntuación está en UGS).
[Serializable]
public class EstadoArena
{
    public int combates = 5;        // combates restantes hoy
    public string fechaReset = "";  // "yyyy-MM-dd" (UTC) del último reset
}

[Serializable]
public class HeroeSaveData
{
    public int idHeroe;
    public int nivel;
    public bool desbloqueado;

    public List<bool> mejorasCompradas = new List<bool>();
}

[Serializable]
public class ActiveSkillCooldownSaveData
{
    public TipoHabilidadActiva tipoHabilidad;
    public long cooldownFinalUtcTicks;
    public long efectoFinalUtcTicks;

    // Para habilidades con cargas, como Sobrecarga Heroica.
    public int cargas;
}
[Serializable]
public class AmuletoPrestigioSaveData
{
    public string idAmuleto;
    public int nivel;
}