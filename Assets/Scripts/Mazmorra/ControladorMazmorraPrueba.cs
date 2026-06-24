using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// CONTROLADOR DE MAZMORRA DE PRUEBA  (puente mínimo motor ↔ juego)
// · Lanza UNA pelea del Dios real (StatsCombate.DesdeDios) contra un jefe de
//   stats fijos configurables, con un botón, y muestra el resultado en un texto.
// · Sin animación, recompensas, niveles ni intentos: solo validar que DesdeDios()
//   lee bien el equipo y que los combates con números reales tienen sentido.
// · NO toca el motor, el idle ni la serialización; solo USA el motor.
// ─────────────────────────────────────────────────────────────────────────────
public class ControladorMazmorraPrueba : MonoBehaviour
{
    [Header("UI")]
    public Button botonPelear;
    public TextMeshProUGUI textoResultado;

    [Header("Stats del jefe (experimenta el balance)")]
    public double jefeAtaque = 60;
    public double jefeVida = 800;
    public double jefeDefensa = 25;
    public double jefeProbCritico = 0.15;     // 0..1
    public double jefeDanoCritico = 0.5;      // multiplicador (0.5 = +50%)
    public double jefeVelocidadAtaque = 1.0;  // ataques por segundo

    [Header("Semilla")]
    public int semilla = 12345;
    public bool semillaAleatoria = true;      // true → semilla nueva cada pelea

    // Referencia opcional al GameManager solo para formatear números grandes.
    private GameManager gameManager;

    private void Awake()
    {
        // Cableamos el botón por código para no depender de la inspección.
        if (botonPelear != null)
            botonPelear.onClick.AddListener(Pelear);
    }

    private void Start()
    {
        // GameManager no es singleton; lo buscamos una vez (puede no existir).
        gameManager = FindAnyObjectByType<GameManager>();
    }

    // ─── Lanza una pelea Dios (A) contra Jefe (B) y muestra el resultado ─────
    public void Pelear()
    {
        // Robustez: si el equipo del Dios no está disponible, avisamos y salimos.
        if (GestorEquipoDios.Instance == null)
        {
            string aviso = "No se puede pelear: GestorEquipoDios.Instance es null.";
            if (textoResultado != null) textoResultado.text = aviso;
            Debug.LogWarning(aviso);
            return;
        }

        // A = Dios real (stats derivados del equipo). B = jefe de stats fijos.
        StatsCombate dios = StatsCombate.DesdeDios();
        StatsCombate jefe = new StatsCombate(
            jefeAtaque, jefeVida, jefeDefensa,
            jefeProbCritico, jefeDanoCritico, jefeVelocidadAtaque);

        // Semilla: aleatoria por pelea o fija (para comprobar determinismo).
        int semillaUsada = semillaAleatoria ? System.Environment.TickCount : semilla;

        ResultadoCombate r = MotorCombate.Simular(dios, jefe, semillaUsada);

        string texto = FormatearResultado(r, semillaUsada);
        if (textoResultado != null) textoResultado.text = texto;
        Debug.Log(texto); // duplicamos en consola por si el panel falla
    }

    // ─── Texto multilínea legible con el desenlace ───────────────────────────
    private string FormatearResultado(ResultadoCombate r, int semillaUsada)
    {
        // Dios = A, Jefe = B.
        string ganador = r.ganador == LadoCombate.A ? "DIOS (A)"
                       : r.ganador == LadoCombate.B ? "JEFE (B)"
                       : "EMPATE";

        // Contamos los golpes críticos del log de eventos.
        int criticos = 0;
        for (int i = 0; i < r.eventos.Count; i++)
            if (r.eventos[i].critico) criticos++;

        return
            $"Ganador: {ganador}\n" +
            $"Vida Dios: {Fmt(r.vidaRestanteA)}  ({r.porcentajeVidaA * 100:0.#}%)\n" +
            $"Vida Jefe: {Fmt(r.vidaRestanteB)}  ({r.porcentajeVidaB * 100:0.#}%)\n" +
            $"Duración: {r.duracionSimulada:0.##}s" +
            (r.terminoPorTiempo ? "  (terminó por tiempo)" : "") + "\n" +
            $"Golpes: {r.eventos.Count}  ·  Críticos: {criticos}\n" +
            $"Semilla: {semillaUsada}";
    }

    // ─── Ayuda de balance: imprime los stats actuales del Dios ───────────────
    [ContextMenu("Log stats del dios")]
    public void LogStatsDios()
    {
        if (GestorEquipoDios.Instance == null)
        {
            Debug.LogWarning("GestorEquipoDios.Instance es null: no hay stats del Dios.");
            return;
        }

        StatsCombate d = StatsCombate.DesdeDios();
        Debug.Log(
            "── Stats del Dios (DesdeDios) ──\n" +
            $"Ataque: {d.ataque:0.##}\n" +
            $"Vida: {d.vida:0.##}\n" +
            $"Defensa: {d.defensa:0.##}\n" +
            $"Prob. crítico: {d.probCritico * 100:0.#}%\n" +
            $"Daño crítico: +{d.danoCritico * 100:0.#}%\n" +
            $"Vel. ataque: {d.velocidadAtaque:0.##} at/s");
    }

    // Usa GameManager.FormatearNumero si está disponible; si no, un formato simple.
    private string Fmt(double v)
    {
        return gameManager != null ? gameManager.FormatearNumero(v) : v.ToString("0.##");
    }
}
