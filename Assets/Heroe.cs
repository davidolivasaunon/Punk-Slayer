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
    BonusClickPorcentajeDpsGlobal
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
    public double dañoBase;          // ANTES: produccionBase
    public double factorCrecimiento;
    public bool desbloqueado = false;

    [Header("Aspecto Visual")]
    public Sprite fotoDelHeroe; 

    public List<Mejora> listaMejoras = new List<Mejora>();

    public double ObtenerPrecioActual()
    {
        return precioBase * System.Math.Pow(factorCrecimiento, nivel);
    }

    // NUEVO: Ahora calcula el daño que este aliado aporta a la banda
    public double ObtenerDañoActual()
    {
        double dañoTotal = dañoBase * nivel;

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