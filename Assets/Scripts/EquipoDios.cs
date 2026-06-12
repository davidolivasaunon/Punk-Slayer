using System;
using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────────────────────
// MODELO DE DATOS DEL EQUIPAMIENTO DEL HÉROE-DIOS
// Solo datos y helpers. La generación, el gestor, la persistencia y la UI van aparte.
// ─────────────────────────────────────────────────────────────────────────────

// Los 9 slots. Los dos anillos son slots distintos para poder equipar dos a la vez.
// Tipo de pieza. El anillo es UN solo tipo; puede ir en cualquiera de los dos
// huecos de anillo del loadout (ver PosicionEquipo más abajo).
public enum SlotEquipo
{
    Arma,
    Casco,
    Torso,
    Guantes,
    Pantalones,
    Botas,
    Collar,
    Anillo
}

// Posición concreta dentro de un loadout (9 huecos). Anillo1/Anillo2 son dos
// posiciones que ambas aceptan piezas de tipo SlotEquipo.Anillo.
public enum PosicionEquipo
{
    Arma,
    Casco,
    Torso,
    Guantes,
    Pantalones,
    Botas,
    Collar,
    Anillo1,
    Anillo2
}

// Rareza. Más tier = más bonus rolados y mayor magnitud.
// Para añadir una rareza nueva: añádela AL FINAL (para no romper saves) y extiende
// los pesos de la tabla de drops. El nº de bonus y el multiplicador se auto-ajustan.
public enum TierEquipo
{
    Comun,
    Raro,
    Epico,
    Legendario,
    Mitico
}

// Los dos loadouts. Del de Pisos se aplican los bonus globales (idle);
// del de Dios se aplican los stats de combate (arena/mazmorras).
public enum TipoLoadout
{
    Pisos,
    Dios
}

// Stat de combate BASE que lleva toda pieza (según su slot).
public enum StatCombate
{
    Dano,
    Vida,
    Defensa,
    DanoCritico,
    ProbCritico
}

// Bonus rolados. Dos familias: Global* (afectan al idle) y Combate* (afectan al dios).
public enum TipoBonusEquipo
{
    // Globales (idle) ─ se aplican desde el loadout de Pisos
    GlobalDPS,
    GlobalDPC,
    GlobalOro,
    GlobalEsquirlas,
    GlobalDanoJefes,
    GlobalProbCritico,
    GlobalDanoCritico,

    // Combate (dios) ─ se aplican desde el loadout del Dios
    CombateAtaque,
    CombateVida,
    CombateDefensa,
    CombateAtaquePct,
    CombateVidaPct,
    CombateDefensaPct,
    CombateProbCritico,
    CombateVelocidadAtaque,
    CombateDanoCritico
}

// Un bonus concreto rolado en una pieza.
[Serializable]
public class BonusEquipo
{
    public TipoBonusEquipo tipo;
    public double valor;

    public BonusEquipo() { }

    public BonusEquipo(TipoBonusEquipo tipo, double valor)
    {
        this.tipo = tipo;
        this.valor = valor;
    }
}

// Una pieza de equipo. Guarda los valores YA tirados (para reproducirla al cargar).
[Serializable]
public class ItemEquipo
{
    public string id;               // identificador único (para equipar/localizar)
    public SlotEquipo slot;
    public TierEquipo tier;
    public int nivelItem;           // piso en el que cayó: escala las magnitudes
    public int idArte;              // índice del sprite en la pool de su slot (CatalogoArteEquipo)

    public StatCombate statBaseTipo; // stat de combate base (según slot)
    public double statBaseValor;

    public List<BonusEquipo> bonus = new List<BonusEquipo>();
}

// ─────────────────────────────────────────────────────────────────────────────
// HELPERS de configuración (consultas puras, sin estado)
// ─────────────────────────────────────────────────────────────────────────────
public static class EquipoUtils
{
    // Stat de combate base según el slot.
    // Collar y anillos devuelven null (su stat base es aleatorio, lo decide el generador).
    public static StatCombate? StatBasePorSlot(SlotEquipo slot)
    {
        switch (slot)
        {
            case SlotEquipo.Arma:
                return StatCombate.Dano;

            case SlotEquipo.Torso:
            case SlotEquipo.Pantalones:
                return StatCombate.Defensa;

            case SlotEquipo.Casco:
            case SlotEquipo.Guantes:
            case SlotEquipo.Botas:
                return StatCombate.Vida;

            // Accesorios: stat base aleatorio entre el set de abajo.
            case SlotEquipo.Collar:
            case SlotEquipo.Anillo:
            default:
                return null;
        }
    }

    // Posibles stats base para accesorios (collar y anillos).
    public static readonly StatCombate[] StatsBaseAccesorio =
    {
        StatCombate.Dano,
        StatCombate.Defensa,
        StatCombate.Vida,
        StatCombate.DanoCritico,
        StatCombate.ProbCritico
    };

    // Salto de magnitud entre rareza y rareza (cada tier vale ×RATIO_TIER del anterior).
    // Una sola palanca para todo el escalado de rarezas. 1.6 = +60% por tier.
    public const double RATIO_TIER = 1.6;

    // Número de bonus rolados según el tier. Auto-extensible: índice + 1.
    // (Común=1, Raro=2, Épico=3, Legendario=4, Mítico=5, y cualquier rareza futura sigue la cuenta.)
    public static int NumBonusPorTier(TierEquipo tier)
    {
        return (int)tier + 1;
    }

    // Multiplicador de magnitud por tier (afecta stat base y bonus). Auto-extensible: RATIO_TIER^índice.
    // Común ×1, Raro ×1.6, Épico ×2.56, Legendario ×4.1, Mítico ×6.55...
    public static double MultiplicadorTier(TierEquipo tier)
    {
        return System.Math.Pow(RATIO_TIER, (int)tier);
    }

    // El tipo de pieza que admite una posición del loadout.
    public static SlotEquipo SlotDePosicion(PosicionEquipo pos)
    {
        switch (pos)
        {
            case PosicionEquipo.Arma:       return SlotEquipo.Arma;
            case PosicionEquipo.Casco:      return SlotEquipo.Casco;
            case PosicionEquipo.Torso:      return SlotEquipo.Torso;
            case PosicionEquipo.Guantes:    return SlotEquipo.Guantes;
            case PosicionEquipo.Pantalones: return SlotEquipo.Pantalones;
            case PosicionEquipo.Botas:      return SlotEquipo.Botas;
            case PosicionEquipo.Collar:     return SlotEquipo.Collar;
            case PosicionEquipo.Anillo1:
            case PosicionEquipo.Anillo2:    return SlotEquipo.Anillo;
            default:                        return SlotEquipo.Arma;
        }
    }

    // Las posiciones del loadout donde puede ir una pieza de cierto tipo.
    public static PosicionEquipo[] PosicionesValidas(SlotEquipo slot)
    {
        if (slot == SlotEquipo.Anillo)
            return new[] { PosicionEquipo.Anillo1, PosicionEquipo.Anillo2 };

        switch (slot)
        {
            case SlotEquipo.Arma:       return new[] { PosicionEquipo.Arma };
            case SlotEquipo.Casco:      return new[] { PosicionEquipo.Casco };
            case SlotEquipo.Torso:      return new[] { PosicionEquipo.Torso };
            case SlotEquipo.Guantes:    return new[] { PosicionEquipo.Guantes };
            case SlotEquipo.Pantalones: return new[] { PosicionEquipo.Pantalones };
            case SlotEquipo.Botas:      return new[] { PosicionEquipo.Botas };
            case SlotEquipo.Collar:     return new[] { PosicionEquipo.Collar };
            default:                    return new PosicionEquipo[0];
        }
    }

    // Nº total de posiciones de un loadout (para dimensionar arrays).
    public static int NumPosiciones()
    {
        return System.Enum.GetValues(typeof(PosicionEquipo)).Length;
    }

    // True si el bonus pertenece a la familia global (idle); false si es de combate (dios).
    public static bool EsBonusGlobal(TipoBonusEquipo tipo)
    {
        switch (tipo)
        {
            case TipoBonusEquipo.GlobalDPS:
            case TipoBonusEquipo.GlobalDPC:
            case TipoBonusEquipo.GlobalOro:
            case TipoBonusEquipo.GlobalEsquirlas:
            case TipoBonusEquipo.GlobalDanoJefes:
            case TipoBonusEquipo.GlobalProbCritico:
            case TipoBonusEquipo.GlobalDanoCritico:
                return true;
            default:
                return false;
        }
    }

    // Listas de tipos por familia, útiles para el generador.
    public static readonly TipoBonusEquipo[] BonusGlobales =
    {
        TipoBonusEquipo.GlobalDPS,
        TipoBonusEquipo.GlobalDPC,
        TipoBonusEquipo.GlobalOro,
        TipoBonusEquipo.GlobalEsquirlas,
        TipoBonusEquipo.GlobalDanoJefes,
        TipoBonusEquipo.GlobalProbCritico,
        TipoBonusEquipo.GlobalDanoCritico
    };

    public static readonly TipoBonusEquipo[] BonusCombate =
    {
        TipoBonusEquipo.CombateAtaque,
        TipoBonusEquipo.CombateVida,
        TipoBonusEquipo.CombateDefensa,
        TipoBonusEquipo.CombateAtaquePct,
        TipoBonusEquipo.CombateVidaPct,
        TipoBonusEquipo.CombateDefensaPct,
        TipoBonusEquipo.CombateProbCritico,
        TipoBonusEquipo.CombateVelocidadAtaque,
        TipoBonusEquipo.CombateDanoCritico
    };
}