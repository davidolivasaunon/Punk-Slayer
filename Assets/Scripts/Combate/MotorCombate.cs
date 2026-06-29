using System;
using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────────────────────
// MOTOR DE COMBATE POR STATS  (lógica PURA, determinista, event-driven)
// · Enfrenta a dos combatientes (StatsCombate) y devuelve un ResultadoCombate
//   con un log de eventos reproducible.
// · Cimiento compartido de Mazmorras (PvE) y Arena (PvP asíncrono).
// · NO usa MonoBehaviour, UI, el bucle idle ni UnityEngine.Random. El azar viene
//   de System.Random sembrado: misma entrada + misma semilla ⇒ mismo resultado.
// · Arquitectura abierta a aliados en el futuro, pero AHORA solo pelea el Dios
//   (un combatiente por bando).
// ─────────────────────────────────────────────────────────────────────────────

// Bando de un combatiente / lado ganador.
public enum LadoCombate { A, B, Empate }

// Un único golpe registrado, suficiente para que una capa visual lo reproduzca.
public struct EventoCombate
{
    public double tiempo;               // segundos simulados en que ocurre el golpe
    public LadoCombate atacante;        // quién pega (A o B)
    public double dano;                 // daño aplicado tras mitigación y crítico
    public bool critico;                // true si fue golpe crítico
    public double vidaRestanteObjetivo; // vida del defensor tras recibir el golpe
    public bool muerte;                 // true si este golpe deja al objetivo a 0
}

// Resultado completo de un combate.
public class ResultadoCombate
{
    public LadoCombate ganador;
    public double vidaMaxA;         // vida máxima (inicial) de A; base del % de su barra
    public double vidaMaxB;         // vida máxima (inicial) de B; base del % de su barra
    public double vidaRestanteA;
    public double vidaRestanteB;
    public double porcentajeVidaA;  // 0..1 respecto a su vida máxima
    public double porcentajeVidaB;  // 0..1 respecto a su vida máxima
    public double duracionSimulada; // segundos simulados hasta el desenlace
    public bool terminoPorTiempo;   // true si se alcanzó el tope de tiempo
    public List<EventoCombate> eventos = new List<EventoCombate>();
}

// Parámetros de balance, con valores por defecto. Aquí caben futuros ajustes
// sin tener que tocar el motor.
public class ParametrosCombate
{
    public double duracionMaxSegundos = 30.0; // tope de tiempo simulado
    public double danoMinimo = 1.0;           // suelo de daño por golpe (nunca 0)
}

// Motor sin estado mutable global: todo vive en variables locales de Simular.
public static class MotorCombate
{
    // ─────────────────────────────────────────────────────────────────────────
    // Simula el combate entre A y B con la semilla dada y devuelve el resultado.
    //
    // El motor es EVENT-DRIVEN: no avanza frame a frame, sino que salta al
    // instante del próximo ataque. Cada combatiente ataca cada 1/velocidad
    // segundos; en cada iteración pega el que tenga su próximo ataque más cerca
    // en el tiempo. Así un combate de 30 s se resuelve en microsegundos.
    // ─────────────────────────────────────────────────────────────────────────
    public static ResultadoCombate Simular(StatsCombate a, StatsCombate b, int semilla,
                                           ParametrosCombate parametros = null)
    {
        if (parametros == null) parametros = new ParametrosCombate();

        // Azar determinista: la MISMA semilla reproduce EXACTAMENTE el combate.
        // Imprescindible para la arena asíncrona (se reproduce desde el snapshot).
        System.Random rng = new System.Random(semilla);

        ResultadoCombate resultado = new ResultadoCombate();

        double vidaA = a.vida;
        double vidaB = b.vida;

        // Intervalo entre ataques de cada bando (StatsCombate garantiza
        // velocidad ≥ VELOCIDAD_MINIMA, así que estos valores son finitos).
        double intervaloA = 1.0 / a.velocidadAtaque;
        double intervaloB = 1.0 / b.velocidadAtaque;

        // Instante del PRÓXIMO ataque de cada bando.
        double tA = intervaloA;
        double tB = intervaloB;

        double t = 0.0;                 // reloj de la simulación
        bool terminoPorTiempo = false;

        // Bucle principal: mientras ambos vivan y no superemos el tope de tiempo.
        while (vidaA > 0.0 && vidaB > 0.0)
        {
            // El próximo evento es el ataque más temprano. En empate de tiempos
            // ataca A primero (criterio fijo de determinismo).
            double tProximo = Math.Min(tA, tB);

            // Si el próximo ataque cae más allá del tope, el combate termina por
            // tiempo (nadie llegó a matar al otro dentro del límite).
            if (tProximo > parametros.duracionMaxSegundos)
            {
                terminoPorTiempo = true;
                t = parametros.duracionMaxSegundos;
                break;
            }

            if (tA <= tB)
            {
                // ── Ataca A → B ──
                t = tA;
                bool critico;
                double dano = CalcularDano(a, b, rng, parametros, out critico);
                vidaB -= dano;
                if (vidaB < 0.0) vidaB = 0.0;

                bool muerte = vidaB <= 0.0;
                resultado.eventos.Add(new EventoCombate
                {
                    tiempo = t,
                    atacante = LadoCombate.A,
                    dano = dano,
                    critico = critico,
                    vidaRestanteObjetivo = vidaB,
                    muerte = muerte
                });

                tA += intervaloA; // programa el siguiente ataque de A
            }
            else
            {
                // ── Ataca B → A ──
                t = tB;
                bool critico;
                double dano = CalcularDano(b, a, rng, parametros, out critico);
                vidaA -= dano;
                if (vidaA < 0.0) vidaA = 0.0;

                bool muerte = vidaA <= 0.0;
                resultado.eventos.Add(new EventoCombate
                {
                    tiempo = t,
                    atacante = LadoCombate.B,
                    dano = dano,
                    critico = critico,
                    vidaRestanteObjetivo = vidaA,
                    muerte = muerte
                });

                tB += intervaloB; // programa el siguiente ataque de B
            }
        }

        // ─── Resolución del ganador ──────────────────────────────────────────
        resultado.vidaMaxA = a.vida;       // StatsCombate garantiza vida ≥ 1
        resultado.vidaMaxB = b.vida;
        resultado.vidaRestanteA = vidaA;
        resultado.vidaRestanteB = vidaB;
        resultado.porcentajeVidaA = vidaA / a.vida; // a.vida ≥ 1 (sin /0)
        resultado.porcentajeVidaB = vidaB / b.vida;
        resultado.duracionSimulada = t;
        resultado.terminoPorTiempo = terminoPorTiempo;

        if (!terminoPorTiempo)
        {
            // Alguien llegó a 0: gana quien siga en pie. (No pueden morir ambos:
            // los golpes se aplican de uno en uno y se comprueba muerte al vuelo.)
            resultado.ganador = (vidaA <= 0.0) ? LadoCombate.B : LadoCombate.A;
        }
        else
        {
            // Desempate por tope de tiempo: mayor % de vida restante. Si hay
            // empate exacto de %, gana A (criterio fijo de determinismo).
            resultado.ganador = (resultado.porcentajeVidaB > resultado.porcentajeVidaA)
                ? LadoCombate.B
                : LadoCombate.A;
        }

        return resultado;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Cálculo de un ataque (atacante → defensor).
    //
    // Mitigación PORCENTUAL para escalar a números "infinitos" del idle:
    //     dañoBase = ataque² / (ataque + defensa)
    // Con defensa 0 el daño es el ataque íntegro; a más defensa, menos daño,
    // pero nunca negativo y sin un "muro" duro. Un crítico multiplica el daño
    // por (1 + danoCritico). Por último se aplica el suelo danoMinimo para que
    // ningún golpe sea 0 (evita combates que no avanzan).
    // ─────────────────────────────────────────────────────────────────────────
    private static double CalcularDano(StatsCombate atacante, StatsCombate defensor,
                                       System.Random rng, ParametrosCombate parametros,
                                       out bool critico)
    {
        double danoBase = (atacante.ataque * atacante.ataque)
                          / (atacante.ataque + defensor.defensa);

        critico = rng.NextDouble() < atacante.probCritico;
        double dano = critico ? danoBase * (1.0 + atacante.danoCritico) : danoBase;

        return Math.Max(parametros.danoMinimo, dano);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // #region EJEMPLO DE USO  (referencia; no se ejecuta en el juego)
    //
    // // Dios del jugador contra un enemigo de prueba de mazmorra:
    // StatsCombate dios = StatsCombate.DesdeDios();
    // StatsCombate enemigo = new StatsCombate(
    //     ataque: 50, vida: 800, defensa: 20,
    //     probCritico: 0.1,   // 10%
    //     danoCritico: 0.5,   // +50% en crítico
    //     velocidadAtaque: 1.2 // ataques por segundo
    // );
    //
    // var parametros = new ParametrosCombate { duracionMaxSegundos = 30.0, danoMinimo = 1.0 };
    // ResultadoCombate r = MotorCombate.Simular(dios, enemigo, semilla: 12345, parametros);
    //
    // // El resultado es determinista: con la MISMA semilla y los MISMOS stats,
    // // r.ganador, r.vidaRestanteA/B y r.eventos serán idénticos cada vez.
    // bool ganaJugador = (r.ganador == LadoCombate.A);
    // foreach (EventoCombate e in r.eventos)
    // {
    //     // e.tiempo, e.atacante, e.dano, e.critico, e.vidaRestanteObjetivo, e.muerte
    //     // → una capa visual podrá reproducir el combate desde aquí.
    // }
    // #endregion
    // ─────────────────────────────────────────────────────────────────────────
}
