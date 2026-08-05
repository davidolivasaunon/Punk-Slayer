using System.Collections.Generic;
using UnityEngine;

public enum TipoMejora
{
    MultiplicadorDañoPropio,
    MultiplicadorClickGlobal,
    MultiplicadorDpsGlobal,
    MultiplicadorOroGlobal,
    MultiplicadorGananciasOffline,
    AumentoTiempoMaximoOffline,
    BonusProbabilidadCriticoClick,
    BonusDañoCriticoClick,
    AutoClickPasivo,
    BonusClickPorcentajeDpsGlobal,

    DesbloquearHabilidadActiva
}
public enum TipoHeroe
{
    Clicks,
    DpsPuro,
    Hibrido,
    Support
}

[System.Serializable]
public class Mejora
{
    public string nombre;
    public double coste;

    [Header("Tipo de mejora")]
    public TipoMejora tipoMejora = TipoMejora.MultiplicadorDañoPropio;

    [Tooltip("Valor principal de la mejora. Ej: 2 = x2, 1.5 = x1.5, 0.05 = 5%, 1 = 1 autoclick/s, 4 = 4 horas offline.")]
    public double valorEfecto = 1;
    [Header("Habilidad activa")]
    public TipoHabilidadActiva habilidadActivaADesbloquear = TipoHabilidadActiva.LluviaDeGolpes;

    public bool comprada = false;
    public int nivelNecesario;
    public Sprite iconoMejora;

    [TextArea(2, 4)]
    public string descripcion;
}

[System.Serializable]
public class Heroe
{
    public string nombre;
    public int nivel;
    public double precioBase;
    public double dañoBase;
    public double factorCrecimiento;
    public bool desbloqueado = false;

    [Header("Tipo de héroe")]
    public TipoHeroe tipoHeroe = TipoHeroe.DpsPuro;

    [Header("Aspecto Visual")]
    public Sprite fotoDelHeroe; 

    public List<Mejora> listaMejoras = new List<Mejora>();

    public double ObtenerPrecioActual()
    {
        return precioBase * System.Math.Pow(factorCrecimiento, nivel);
    }

    // Coste de comprar 'cantidad' niveles seguidos desde el nivel actual.
    // Suma geométrica cerrada: costeActual * (f^cantidad - 1) / (f - 1).
    public double ObtenerCosteParaNiveles(int cantidad)
    {
        if (cantidad <= 0) return 0;

        double factor = factorCrecimiento;
        double costeActual = ObtenerPrecioActual();

        if (System.Math.Abs(factor - 1.0) < 1e-9)
            return costeActual * cantidad;

        return costeActual * (System.Math.Pow(factor, cantidad) - 1.0) / (factor - 1.0);
    }

    // Máximo de niveles que se pueden comprar con 'oroDisponible' (para el modo MAX).
    public int ObtenerMaxNivelesComprables(double oroDisponible)
    {
        if (oroDisponible <= 0) return 0;

        double factor = factorCrecimiento;
        double costeActual = ObtenerPrecioActual();
        if (costeActual <= 0) return 0;

        int m;
        if (System.Math.Abs(factor - 1.0) < 1e-9)
        {
            m = (int)System.Math.Floor(oroDisponible / costeActual);
        }
        else
        {
            double ratio = 1.0 + (oroDisponible * (factor - 1.0)) / costeActual;
            if (ratio <= 1.0) return 0;
            m = (int)System.Math.Floor(System.Math.Log(ratio) / System.Math.Log(factor));
        }

        if (m < 0) m = 0;

        // Ajuste fino por redondeo en coma flotante (1-2 iteraciones como mucho).
        while (m > 0 && ObtenerCosteParaNiveles(m) > oroDisponible)
            m--;
        while (ObtenerCosteParaNiveles(m + 1) <= oroDisponible)
            m++;

        // Tope de seguridad para evitar desbordes de int en casos patológicos.
        const int TOPE_MAX = 100000;
        if (m > TOPE_MAX) m = TOPE_MAX;

        return m;
    }

    // Escalado automático del daño según el nivel del héroe.
    //
    // Sistema:
    //   - Por debajo del nivel 1000: SIN escalado (multiplicador = 1).
    //     El daño es lineal: dañoBase * nivel.
    //   - A partir del nivel 1000: una mejora cada 25 niveles, con base según el tipo.
    //
    // Convención EXACTA:
    //   multiplicador = base ^ floor((nivel - 1000) / 25)
    //   - En el nivel 1000 el exponente es 0  -> multiplicador = 1 (todavía sin salto).
    //   - El primer salto cae en el 1025, el segundo en el 1050, etc.
    //   Ejemplos:
    //     DpsPuro nivel 2000 -> 3 ^ ((2000-1000)/25) = 3 ^ 40
    //     Hibrido nivel 1100 -> 2 ^ ((1100-1000)/25) = 2 ^ 4 = 16
    // Constantes públicas para que la UI pueda explicar la regla sin duplicar números mágicos.
    public const int NIVEL_INICIO_ESCALADO = 1000;
    public const int INTERVALO_MEJORA_ESCALADO = 25;

    // Base del escalado según el tipo de héroe (1.0 = ese héroe no escala).
    public double ObtenerBaseEscaladoAutomatico()
    {
        switch (tipoHeroe)
        {
            case TipoHeroe.DpsPuro: return 2.5;
            case TipoHeroe.Hibrido: return 2.0;
            case TipoHeroe.Support: return 1.5;
            case TipoHeroe.Clicks:  return 1.0; // x1 = sin escalado
            default:                return 1.0;
        }
    }

    // Nivel en el que caerá el PRÓXIMO salto de escalado (el primero por encima
    // del nivel actual). Útil para la UI aunque el héroe todavía no haya llegado a 1000.
    public int ObtenerProximoNivelSaltoEscalado()
    {
        if (nivel < NIVEL_INICIO_ESCALADO)
            return NIVEL_INICIO_ESCALADO + INTERVALO_MEJORA_ESCALADO;

        int saltos = (nivel - NIVEL_INICIO_ESCALADO) / INTERVALO_MEJORA_ESCALADO;
        return NIVEL_INICIO_ESCALADO + (saltos + 1) * INTERVALO_MEJORA_ESCALADO;
    }

    // Multiplicador de escalado automático vigente al nivel actual (público: lo usa
    // tanto el cálculo de daño como la UI para mostrar "multiplicador actual").
    public double ObtenerMultiplicadorEscaladoActual()
    {
        // Por debajo del nivel de inicio: daño lineal, sin escalado.
        if (nivel < NIVEL_INICIO_ESCALADO)
            return 1;

        double baseEscalado = ObtenerBaseEscaladoAutomatico();

        // (nivel - 1000) >= 0 garantizado aquí, así que la división entera == floor.
        int saltos = (nivel - NIVEL_INICIO_ESCALADO) / INTERVALO_MEJORA_ESCALADO;

        return System.Math.Pow(baseEscalado, saltos);
    }

    // Calcula el daño que este héroe aporta antes de multiplicadores globales.
    public double ObtenerDañoActual()
    {
        if (nivel <= 0)
            return 0;

        double dañoTotal = dañoBase * nivel;

        dañoTotal *= ObtenerMultiplicadorEscaladoActual();

        foreach (Mejora m in listaMejoras)
        {
            if (m.comprada && m.tipoMejora == TipoMejora.MultiplicadorDañoPropio)
            {
                dañoTotal *= m.valorEfecto;
            }
        }

        return dañoTotal;
    }

    public int ObtenerMejorasCompradas()
    {
        int cantidad = 0;
        foreach (Mejora m in listaMejoras)
        {
            if (m.comprada) cantidad++;
        }
        return cantidad;
    }
}