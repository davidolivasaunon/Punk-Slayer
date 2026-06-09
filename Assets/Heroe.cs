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
    private double ObtenerMultiplicadorEscaladoAutomatico()
    {
        const int nivelInicioEscalado = 1000;
        const int intervaloMejora = 25;

        // Por debajo del nivel de inicio: daño lineal, sin escalado.
        if (nivel < nivelInicioEscalado)
            return 1;

        // Base del escalado según el tipo de héroe.
        double baseEscalado;
        switch (tipoHeroe)
        {
            case TipoHeroe.DpsPuro: baseEscalado = 3.0; break;
            case TipoHeroe.Hibrido: baseEscalado = 2.0; break;
            case TipoHeroe.Support: baseEscalado = 1.5; break;
            case TipoHeroe.Clicks:  baseEscalado = 1.0; break; // x1 = sin escalado
            default:                baseEscalado = 1.0; break;
        }

        // (nivel - 1000) >= 0 garantizado aquí, así que la división entera == floor.
        int saltos = (nivel - nivelInicioEscalado) / intervaloMejora;

        return System.Math.Pow(baseEscalado, saltos);
    }

    // Calcula el daño que este héroe aporta antes de multiplicadores globales.
    public double ObtenerDañoActual()
    {
        if (nivel <= 0)
            return 0;

        double dañoTotal = dañoBase * nivel;

        dañoTotal *= ObtenerMultiplicadorEscaladoAutomatico();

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