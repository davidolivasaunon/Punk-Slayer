using System;
using System.Collections.Generic;
using UnityEngine;

// Tipos de buff temporal (multiplicadores globales con caducidad).
//   Oro  → ×oro ganado al matar enemigos.
//   Dano → ×todo el daño infligido (auto + clic), en AtacarEnemigo.
// Ampliable (Botín, hallazgo de Núcleos…) añadiendo el tipo y su hook en GameManager.
public enum TipoBuff { Oro, Dano }

// Gestor de buffs temporales. Sin UI: pura lógica. GameManager lo crea al arrancar y
// consulta ObtenerMultiplicador en los puntos de oro/daño. Caducidad en tiempo REAL
// (UTC), así que un buff sobrevive a un recargado (se guarda en SaveData.buffs).
public class GestorBuffs : MonoBehaviour
{
    public static GestorBuffs Instance { get; private set; }

    private struct BuffActivo { public double mult; public long finTicks; }

    private readonly Dictionary<TipoBuff, BuffActivo> activos = new Dictionary<TipoBuff, BuffActivo>();

    // ANTI-WIPE (patrón de GestorEquipoDios/GestorInvestigacion): true cuando el
    // estado en memoria es AUTORITATIVO (se cargó de un save o se confirmó jugador
    // nuevo). Mientras sea false, GameManager.ConstruirSaveData NO lo vuelca:
    // preserva los buffs del guardado previo en vez de escribir lista vacía.
    public bool EstadoCargado { get; private set; }

    private static List<BuffSaveData> estadoPendiente;
    private static bool _hayCargaPendiente;
    private static bool _hayConfirmacionPendiente;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        if (_hayCargaPendiente)
        {
            Importar(estadoPendiente);
            estadoPendiente = null;
            _hayCargaPendiente = false;
            _hayConfirmacionPendiente = false;
        }
        else if (_hayConfirmacionPendiente)
        {
            EstadoCargado = true;
            _hayConfirmacionPendiente = false;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Al acumularse los buffs (#51), el tiempo restante no puede pasar de este tope.
    private const double MAX_HORAS_BUFF = 24.0;

    // Activa o EXTIENDE un buff (#51): con uno del mismo tipo en marcha, la duración
    // nueva se SUMA a su tiempo restante (un popup de +10 min sobre un cofre de 30
    // deja 40, y al revés igual) y se conserva el mayor multiplicador. Sin buff
    // activo, empieza uno nuevo desde ahora. Tope: 24 h de restante.
    public void ActivarBuff(TipoBuff tipo, double mult, float segundos)
    {
        if (mult <= 1.0 || segundos <= 0f) return;

        long ahora = DateTime.UtcNow.Ticks;
        long extra = (long)(segundos * TimeSpan.TicksPerSecond);
        long topeFin = ahora + (long)(MAX_HORAS_BUFF * 3600.0 * TimeSpan.TicksPerSecond);

        long fin;
        double multFinal;
        if (activos.TryGetValue(tipo, out BuffActivo prev) && prev.finTicks > ahora)
        {
            fin = prev.finTicks + extra;
            multFinal = Math.Max(prev.mult, mult);
        }
        else
        {
            fin = ahora + extra;
            multFinal = mult;
        }

        activos[tipo] = new BuffActivo { mult = multFinal, finTicks = Math.Min(fin, topeFin) };
    }

    // Multiplicador activo del tipo (1.0 si no hay buff o ya caducó).
    public double ObtenerMultiplicador(TipoBuff tipo)
    {
        if (activos.TryGetValue(tipo, out BuffActivo b) && b.finTicks > DateTime.UtcNow.Ticks)
            return b.mult;
        return 1.0;
    }

    public bool Activo(TipoBuff tipo) => ObtenerMultiplicador(tipo) > 1.0;

    public float SegundosRestantes(TipoBuff tipo)
    {
        if (activos.TryGetValue(tipo, out BuffActivo b))
        {
            double s = (b.finTicks - DateTime.UtcNow.Ticks) / (double)TimeSpan.TicksPerSecond;
            return (float)Math.Max(0, s);
        }
        return 0f;
    }

    // ── Debug (en Play: menú contextual del GameObject "GestorBuffs") ────────────
    [ContextMenu("Debug · ×2 Oro 60s")]
    private void DebugBuffOro() { ActivarBuff(TipoBuff.Oro, 2.0, 60f); }

    [ContextMenu("Debug · ×2 Daño 60s")]
    private void DebugBuffDano() { ActivarBuff(TipoBuff.Dano, 2.0, 60f); }

    // ── Persistencia (store-static, como el equipo/cofres) ───────────────────────
    public static void AplicarEstadoCargado(List<BuffSaveData> data)
    {
        if (Instance != null) Instance.Importar(data);
        else
        {
            estadoPendiente = data;
            _hayCargaPendiente = true;
            _hayConfirmacionPendiente = false;
        }
    }

    // Confirma que el estado ACTUAL en memoria es autoritativo (jugador nuevo /
    // cuenta sin partida previa). Si el singleton aún no existe, se confirma en Awake.
    public static void ConfirmarEstadoCargado()
    {
        if (Instance != null) Instance.EstadoCargado = true;
        else if (!_hayCargaPendiente) _hayConfirmacionPendiente = true;
    }

    public void Importar(List<BuffSaveData> data)
    {
        activos.Clear();
        // El estado en memoria pasa a ser AUTORITATIVO: ya se puede persistir.
        EstadoCargado = true;
        if (data == null) return;

        long ahora = DateTime.UtcNow.Ticks;
        for (int i = 0; i < data.Count; i++)
        {
            BuffSaveData b = data[i];
            if (b == null || b.multiplicador <= 1.0 || b.finUtcTicks <= ahora) continue;
            activos[b.tipo] = new BuffActivo { mult = b.multiplicador, finTicks = b.finUtcTicks };
        }
    }

    public List<BuffSaveData> Exportar()
    {
        List<BuffSaveData> lista = new List<BuffSaveData>();
        long ahora = DateTime.UtcNow.Ticks;
        foreach (KeyValuePair<TipoBuff, BuffActivo> kv in activos)
        {
            if (kv.Value.finTicks <= ahora) continue;
            lista.Add(new BuffSaveData
            {
                tipo = kv.Key,
                multiplicador = kv.Value.mult,
                finUtcTicks = kv.Value.finTicks
            });
        }
        return lista;
    }
}
