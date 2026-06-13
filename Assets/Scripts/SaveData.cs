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

    // Preparado para el futuro sistema de Amuletos.
    // De momento solo guarda id + nivel.
    public List<AmuletoPrestigioSaveData> amuletosPrestigio = new List<AmuletoPrestigioSaveData>();
    // Equipamiento del héroe-dios (permanente, sobrevive a la purga)
    public List<ItemEquipo> inventarioEquipo = new List<ItemEquipo>();
    public List<ItemEquipo> loadoutEquipoPisos = new List<ItemEquipo>();
    public List<ItemEquipo> loadoutEquipoDios = new List<ItemEquipo>();

    // Posiciones exactas de cada pieza equipada (paralelas a las listas de arriba).
    // Permite restaurar p. ej. un anillo en Anillo2. Campos nuevos AL FINAL para
    // retrocompatibilidad: los saves viejos los traen vacíos y se coloca automático.
    public List<int> posicionesEquipoPisos = new List<int>();
    public List<int> posicionesEquipoDios = new List<int>();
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