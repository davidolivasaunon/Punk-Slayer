using System;
using UnityEngine;

public enum TipoEfectoAmuletoPrestigio
{
    MultiplicadorDPC,
    MultiplicadorDPS,
    MultiplicadorOro,

    // Preparados para futuro.
    MultiplicadorGananciasOffline,
    AumentoTiempoOffline,
    BonusProbabilidadCriticoClick,
    BonusDañoCriticoClick,
    BonusEsquirlasSagradas,
    ReduccionCosteHeroes,
    ReduccionCooldownHabilidades,
    PisoInicialTrasPurga,

    // Añadido al final para no descuadrar la serialización de los anteriores.
    ReduccionVidaMaximaJefe
}

// Cómo se aplica el efecto del amuleto al subir de nivel.
//   Aditivo:        bonus = nivel * valorPorNivel        (ej. 0.10 => +10% por nivel)
//   Multiplicativo: factor = valorPorNivel ^ nivel       (ej. 1.36 => x1.36 por nivel, compone)
public enum ModoEfectoAmuleto { Aditivo, Multiplicativo }

// Cómo crece el coste del siguiente nivel.
//   Exponencial: coste = costeBase * factorCoste ^ nivelActual
//   Polinomico:  coste = costeBase * (nivelActual + 1) ^ exponenteCoste   (grindeable para siempre)
public enum ModoCosteAmuleto { Exponencial, Polinomico }

[Serializable]
public class AmuletoPrestigio
{
    [Header("Identidad")]
    public string id;
    public string nombre;
    [TextArea(2, 4)] public string descripcion;
    public Sprite icono;

    [Header("Efecto")]
    public TipoEfectoAmuletoPrestigio tipoEfecto;
    public ModoEfectoAmuleto modoEfecto = ModoEfectoAmuleto.Aditivo;
    // Aditivo: +valorPorNivel por nivel (ej. 0.10). Multiplicativo: factor por nivel (ej. 1.36).
    public double valorPorNivel = 0.10;

    // Solo se usa si tipoEfecto = ReduccionCooldownHabilidades:
    // indica a qué habilidad concreta reduce el cooldown este amuleto.
    public TipoHabilidadActiva habilidadObjetivo = TipoHabilidadActiva.LluviaDeGolpes;

    [Header("Niveles")]
    public bool sinTope = false;        // si true, ignora nivelMaximo (amuleto infinito)
    public int nivelMaximo = 100;

    [Header("Coste")]
    public ModoCosteAmuleto modoCoste = ModoCosteAmuleto.Exponencial;
    public long costeBase = 1;
    public double factorCoste = 1.6;     // usado si modoCoste = Exponencial
    public double exponenteCoste = 1.35; // usado si modoCoste = Polinomico
}