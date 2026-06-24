using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// SCRIPT DE PRUEBA DEL MOTOR DE COMBATE  (solo para editor / depuración)
// · Pon este componente en cualquier GameObject de una escena y usa el menú
//   contextual (los tres puntos del Inspector) para lanzar cada caso.
// · Usa StatsCombate con valores FIJOS: no depende del Dios ni del idle.
// · No forma parte del bucle de juego; es una herramienta de verificación
//   manual de los criterios de aceptación del motor.
// ─────────────────────────────────────────────────────────────────────────────
public class TestMotorCombate : MonoBehaviour
{
    [ContextMenu("Probar TODOS los casos")]
    public void ProbarTodos()
    {
        CasoIdenticos();
        CasoMuchoAtaque();
        CasoTanques();
        CasoDeterminismo();
    }

    // ─── Caso 1: dos combatientes idénticos → gana A y es reproducible ────────
    [ContextMenu("Caso 1 · Idénticos (gana A, reproducible)")]
    public void CasoIdenticos()
    {
        StatsCombate a = new StatsCombate(
            ataque: 50, vida: 500, defensa: 20,
            probCritico: 0.2, danoCritico: 0.5, velocidadAtaque: 1.0);
        StatsCombate b = a; // copia idéntica (struct)

        const int semilla = 12345;
        ResultadoCombate r1 = MotorCombate.Simular(a, b, semilla);
        ResultadoCombate r2 = MotorCombate.Simular(a, b, semilla);

        Debug.Log("── CASO 1: combatientes idénticos ──");
        LogResultado(r1);

        bool ganaA = r1.ganador == LadoCombate.A;
        bool reproducible = CoincidenResultados(r1, r2);
        Debug.Log($"[CASO 1] Gana A: {ganaA} (esperado: True) · Reproducible: {reproducible} (esperado: True)");
    }

    // ─── Caso 2: mucho más ataque → gana rápido, terminoPorTiempo = false ─────
    [ContextMenu("Caso 2 · Mucho ataque (gana rápido)")]
    public void CasoMuchoAtaque()
    {
        StatsCombate fuerte = new StatsCombate(
            ataque: 500, vida: 500, defensa: 20,
            probCritico: 0.2, danoCritico: 0.5, velocidadAtaque: 1.5);
        StatsCombate debil = new StatsCombate(
            ataque: 20, vida: 500, defensa: 20,
            probCritico: 0.0, danoCritico: 0.0, velocidadAtaque: 1.0);

        ResultadoCombate r = MotorCombate.Simular(fuerte, debil, semilla: 777);

        Debug.Log("── CASO 2: A con mucho más ataque ──");
        LogResultado(r);
        Debug.Log($"[CASO 2] Gana A: {r.ganador == LadoCombate.A} (esperado: True) · " +
                  $"terminoPorTiempo: {r.terminoPorTiempo} (esperado: False)");
    }

    // ─── Caso 3: dos tanques → terminoPorTiempo = true, gana mayor % vida ─────
    [ContextMenu("Caso 3 · Tanques (termina por tiempo)")]
    public void CasoTanques()
    {
        // Vida enorme y defensa alta frente a ataque bajo: no se matan en 30 s.
        // A tiene algo más de vida → debería quedar con mayor % al acabar.
        StatsCombate tanqueA = new StatsCombate(
            ataque: 30, vida: 1_000_000, defensa: 500,
            probCritico: 0.0, danoCritico: 0.0, velocidadAtaque: 1.0);
        StatsCombate tanqueB = new StatsCombate(
            ataque: 30, vida: 900_000, defensa: 500,
            probCritico: 0.0, danoCritico: 0.0, velocidadAtaque: 1.0);

        ResultadoCombate r = MotorCombate.Simular(tanqueA, tanqueB, semilla: 2024);

        Debug.Log("── CASO 3: dos tanques ──");
        LogResultado(r);
        bool ganaMayorPct = r.ganador == (r.porcentajeVidaA >= r.porcentajeVidaB ? LadoCombate.A : LadoCombate.B);
        Debug.Log($"[CASO 3] terminoPorTiempo: {r.terminoPorTiempo} (esperado: True) · " +
                  $"Gana el de mayor % vida: {ganaMayorPct} (esperado: True) · ganador: {r.ganador}");
    }

    // ─── Caso 4: determinismo → misma semilla ⇒ mismo resultado ──────────────
    [ContextMenu("Caso 4 · Determinismo (misma semilla)")]
    public void CasoDeterminismo()
    {
        StatsCombate a = new StatsCombate(
            ataque: 80, vida: 600, defensa: 35,
            probCritico: 0.35, danoCritico: 0.75, velocidadAtaque: 1.3);
        StatsCombate b = new StatsCombate(
            ataque: 70, vida: 650, defensa: 40,
            probCritico: 0.25, danoCritico: 0.6, velocidadAtaque: 1.1);

        const int semilla = 999;
        ResultadoCombate r1 = MotorCombate.Simular(a, b, semilla);
        ResultadoCombate r2 = MotorCombate.Simular(a, b, semilla);

        Debug.Log("── CASO 4: determinismo ──");
        Debug.Log($"[CASO 4] Llamada 1 → {Resumen(r1)}");
        Debug.Log($"[CASO 4] Llamada 2 → {Resumen(r2)}");

        bool mismoGanador = r1.ganador == r2.ganador;
        bool mismasVidas = r1.vidaRestanteA == r2.vidaRestanteA && r1.vidaRestanteB == r2.vidaRestanteB;
        bool mismosEventos = r1.eventos.Count == r2.eventos.Count;
        bool ok = mismoGanador && mismasVidas && mismosEventos;
        Debug.Log($"[CASO 4] Coincide ganador: {mismoGanador} · Coinciden vidas: {mismasVidas} · " +
                  $"Mismo nº eventos: {mismosEventos} → Determinista: {ok} (esperado: True)");
    }

    // ─── Utilidades de log ───────────────────────────────────────────────────
    private static void LogResultado(ResultadoCombate r)
    {
        Debug.Log($"  Ganador: {r.ganador} · " +
                  $"Vida A: {r.vidaRestanteA:0.##} ({r.porcentajeVidaA * 100:0.#}%) · " +
                  $"Vida B: {r.vidaRestanteB:0.##} ({r.porcentajeVidaB * 100:0.#}%) · " +
                  $"Eventos: {r.eventos.Count} · " +
                  $"Duración: {r.duracionSimulada:0.##}s · terminoPorTiempo: {r.terminoPorTiempo}");
    }

    private static string Resumen(ResultadoCombate r)
    {
        return $"ganador={r.ganador}, vidaA={r.vidaRestanteA:0.####}, vidaB={r.vidaRestanteB:0.####}, " +
               $"%A={r.porcentajeVidaA * 100:0.##}, %B={r.porcentajeVidaB * 100:0.##}, eventos={r.eventos.Count}";
    }

    // Compara dos resultados golpe a golpe para confirmar reproducibilidad total.
    private static bool CoincidenResultados(ResultadoCombate r1, ResultadoCombate r2)
    {
        if (r1.ganador != r2.ganador) return false;
        if (r1.vidaRestanteA != r2.vidaRestanteA) return false;
        if (r1.vidaRestanteB != r2.vidaRestanteB) return false;
        if (r1.eventos.Count != r2.eventos.Count) return false;

        for (int i = 0; i < r1.eventos.Count; i++)
        {
            EventoCombate e1 = r1.eventos[i];
            EventoCombate e2 = r2.eventos[i];
            if (e1.tiempo != e2.tiempo) return false;
            if (e1.atacante != e2.atacante) return false;
            if (e1.dano != e2.dano) return false;
            if (e1.critico != e2.critico) return false;
            if (e1.vidaRestanteObjetivo != e2.vidaRestanteObjetivo) return false;
            if (e1.muerte != e2.muerte) return false;
        }
        return true;
    }
}
