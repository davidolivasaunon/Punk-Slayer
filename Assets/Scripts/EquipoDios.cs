using System;
using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────────────────────
// MODELO DE DATOS DEL EQUIPAMIENTO DEL HÉROE-DIOS
// UN SOLO loadout: las piezas dan stats de combate del Dios (para arena/mazmorras
// futuras) y, como única global por ahora, aumento de Esquirlas (solo accesorios).
// Solo datos y helpers. Generación, gestor, persistencia y UI van aparte.
// ─────────────────────────────────────────────────────────────────────────────

// Tipo de pieza. El anillo es UN solo tipo; puede ir en cualquiera de los dos
// huecos de anillo (ver PosicionEquipo).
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

// Posición concreta del equipo (9 huecos). Anillo1/Anillo2 aceptan piezas Anillo.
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

// Stat de combate BASE que lleva toda pieza (según su slot).
public enum StatCombate
{
    Dano,
    Vida,
    Defensa,
    DanoCritico,
    ProbCritico
}

// Bonus rolados. Dos familias: Combate* (stats del Dios, para arena) y Global*
// (afectan al idle). Por ahora la única global es Esquirlas; el enum queda listo
// para añadir más globales en el futuro (siempre AL FINAL para no romper saves).
public enum TipoBonusEquipo
{
    // Combate (Dios) ─ para la arena/mazmorras futuras
    CombateAtaque,
    CombateVida,
    CombateDefensa,
    CombateAtaquePct,
    CombateVidaPct,
    CombateDefensaPct,
    CombateProbCritico,
    CombateVelocidadAtaque,
    CombateDanoCritico,

    // Globales (idle) ─ aumento de Esquirlas (solo accesorios). Ampliable.
    GlobalEsquirlas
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

    // True si una pieza de este slot puede rolar el bonus global de Esquirlas.
    public static bool SlotPermiteEsquirlas(SlotEquipo slot)
    {
        return slot == SlotEquipo.Collar || slot == SlotEquipo.Anillo;
    }

    // Salto de magnitud entre rareza y rareza (cada tier vale ×RATIO_TIER del anterior).
    // Una sola palanca para todo el escalado de rarezas. 1.6 = +60% por tier.
    public const double RATIO_TIER = 1.6;

    // Número de bonus rolados según el tier. Auto-extensible: índice + 1.
    public static int NumBonusPorTier(TierEquipo tier)
    {
        return (int)tier + 1;
    }

    // Multiplicador de magnitud por tier (afecta stat base y bonus). RATIO_TIER^índice.
    public static double MultiplicadorTier(TierEquipo tier)
    {
        return System.Math.Pow(RATIO_TIER, (int)tier);
    }

    // El tipo de pieza que admite una posición del equipo.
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

    // Las posiciones donde puede ir una pieza de cierto tipo.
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

    // Nº total de posiciones del equipo (para dimensionar arrays).
    public static int NumPosiciones()
    {
        return System.Enum.GetValues(typeof(PosicionEquipo)).Length;
    }

    // True si el bonus pertenece a la familia global (idle); false si es de combate (Dios).
    public static bool EsBonusGlobal(TipoBonusEquipo tipo)
    {
        return tipo == TipoBonusEquipo.GlobalEsquirlas;
    }

    // Tipos por familia, útiles para el generador.
    public static readonly TipoBonusEquipo[] BonusGlobales =
    {
        TipoBonusEquipo.GlobalEsquirlas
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