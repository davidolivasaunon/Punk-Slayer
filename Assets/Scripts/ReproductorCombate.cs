using System;
using System.Collections;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// REPRODUCTOR DE COMBATE  (reproduce visualmente un ResultadoCombate ya calculado)
// · NO calcula nada: recorre la lista de eventos (ResultadoCombate.eventos) y, por
//   cada golpe, ordena a los CombatienteVisual que ataquen / reciban / mueran,
//   bajando las barras de vida y mostrando los números de daño.
// · TIEMPO REAL: respeta los segundos simulados entre golpes, escalados por
//   Velocidad (x1/x2/x4…). El multiplicador se puede cambiar en mitad de la pelea.
// · Al terminar avisa con un callback (ganador) para que la UI muestre el resultado.
// ─────────────────────────────────────────────────────────────────────────────
public class ReproductorCombate : MonoBehaviour
{
    [Header("Luchadores")]
    [SerializeField] private CombatienteVisual dios;     // lado A (mira a la derecha)
    [SerializeField] private CombatienteVisual enemigo;  // lado B (mira a la izquierda)

    [Header("Ritmo")]
    [Tooltip("Multiplicador de velocidad de reproducción (1 = tiempo real).")]
    [SerializeField] private float velocidad = 1f;
    [Tooltip("Pequeña espera entre que el atacante 'lanza' y el golpe impacta.")]
    [SerializeField] private float retardoImpacto = 0.12f;

    public bool Reproduciendo { get; private set; }
    public float Velocidad => velocidad;

    private Coroutine corrutina;
    private Action<LadoCombate> alTerminar;
    private LadoCombate ganadorFinal;

    // Cambiar la velocidad (botones x1/x2/x4). Se aplica al instante.
    public void EstablecerVelocidad(float v)
    {
        velocidad = Mathf.Max(0.1f, v);
    }

    // Reproduce el combate. statsA/statsB se usan para la vida máxima de las barras.
    public void Reproducir(StatsCombate statsA, StatsCombate statsB, ResultadoCombate resultado,
                           Action<LadoCombate> onTerminado)
    {
        if (resultado == null) { onTerminado?.Invoke(LadoCombate.A); return; }

        if (corrutina != null) StopCoroutine(corrutina);
        alTerminar = onTerminado;
        ganadorFinal = resultado.ganador;

        if (dios != null) { dios.Configurar(+1); dios.Preparar(statsA.vida); }
        if (enemigo != null) { enemigo.Configurar(-1); enemigo.Preparar(statsB.vida); }

        corrutina = StartCoroutine(Rutina(resultado));
    }

    private IEnumerator Rutina(ResultadoCombate r)
    {
        Reproduciendo = true;
        double tiempoPrevio = 0;

        if (r.eventos != null)
        {
            for (int i = 0; i < r.eventos.Count; i++)
            {
                EventoCombate e = r.eventos[i];

                // Espera el hueco hasta este golpe, en tiempo real escalado por velocidad.
                yield return EsperarSimulado(e.tiempo - tiempoPrevio);
                tiempoPrevio = e.tiempo;

                CombatienteVisual atacante = e.atacante == LadoCombate.A ? dios : enemigo;
                CombatienteVisual defensor = e.atacante == LadoCombate.A ? enemigo : dios;

                if (atacante != null) atacante.Atacar();

                // Pequeño "wind-up" antes del impacto.
                yield return EsperarReal(retardoImpacto);

                if (defensor != null) defensor.RecibirGolpe(e.vidaRestanteObjetivo, e.dano, e.critico);
                if (e.muerte && defensor != null) defensor.Morir();
            }
        }

        // Margen para que se vea el golpe/muerte final.
        yield return EsperarReal(0.5f);

        Reproduciendo = false;
        corrutina = null;
        alTerminar?.Invoke(ganadorFinal);
    }

    // Espera 'segundosSimulados' de tiempo de COMBATE, consumiéndolos a Velocidad×
    // (lee la velocidad cada frame, así cambiarla a media pelea funciona al instante).
    private IEnumerator EsperarSimulado(double segundosSimulados)
    {
        if (segundosSimulados <= 0) yield break;
        float restante = (float)segundosSimulados;
        while (restante > 0f)
        {
            restante -= Time.deltaTime * velocidad;
            yield return null;
        }
    }

    // Espera 'segundos' de tiempo REAL, también escalado por velocidad.
    private IEnumerator EsperarReal(float segundos)
    {
        float restante = segundos;
        while (restante > 0f)
        {
            restante -= Time.deltaTime * velocidad;
            yield return null;
        }
    }

    // Salta al final (botón "saltar"): corta la reproducción y avisa el ganador.
    public void Saltar()
    {
        if (!Reproduciendo) return;
        if (corrutina != null) StopCoroutine(corrutina);

        if (dios != null && ganadorFinal == LadoCombate.B) dios.Morir();
        if (enemigo != null && ganadorFinal == LadoCombate.A) enemigo.Morir();

        Reproduciendo = false;
        corrutina = null;
        alTerminar?.Invoke(ganadorFinal);
    }
}
