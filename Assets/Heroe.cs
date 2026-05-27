using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Mejora
{
    public string nombre;
    public double coste;
    public float multiplicador; // Ej: 2.0f para duplicar el daño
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
        
        // Multiplicamos por cada mejora de daño comprada
        foreach (Mejora m in listaMejoras)
        {
            if (m.comprada) dañoTotal *= m.multiplicador;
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