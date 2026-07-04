using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// POPUP DE DETALLE DE UNA INVESTIGACIÓN
// · Lo abre un nodo al pulsarlo (UIPanelInvestigacion.AbrirDetalle → Mostrar).
// · Enseña icono, nombre, descripción, nivel, efecto, coste y DURACIÓN.
// · Botón "Investigar/Mejorar": inicia la investigación temporizada (cobra Núcleos
//   y arranca el reloj). Mientras corre, muestra la cuenta atrás; opcionalmente un
//   botón "Cancelar" (reembolsa). Botón "Cerrar" solo oculta el popup.
// Puede ser ÚNICO y compartido por todos los paneles de categoría.
// ─────────────────────────────────────────────────────────────────────────────
public class UIPopupDetalleInvestigacion : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameManager gameManager;

    [Header("Datos")]
    [SerializeField] private Image imagenIcono;
    [SerializeField] private TextMeshProUGUI textoNombre;
    [SerializeField] private TextMeshProUGUI textoDescripcion;
    [SerializeField] private TextMeshProUGUI textoNivel;
    [SerializeField] private TextMeshProUGUI textoEfecto;
    [SerializeField] private TextMeshProUGUI textoCoste;
    [SerializeField] private TextMeshProUGUI textoDuracion;
    [Tooltip("Estado: 'Disponible' / 'Investigando 04:59' / 'Bloqueado' / 'Otra en curso' / 'MAX'.")]
    [SerializeField] private TextMeshProUGUI textoEstado;

    [Header("Botones")]
    [SerializeField] private Button botonInvestigar;
    [SerializeField] private TextMeshProUGUI textoBotonInvestigar;
    [Tooltip("Opcional: solo se muestra mientras hay investigación en curso de este nodo.")]
    [SerializeField] private Button botonCancelar;
    [SerializeField] private Button botonCerrar;

    private NodoInvestigacion nodo;

    private void Awake()
    {
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        if (botonInvestigar != null) botonInvestigar.onClick.AddListener(Investigar);
        if (botonCancelar != null) botonCancelar.onClick.AddListener(Cancelar);
        if (botonCerrar != null) botonCerrar.onClick.AddListener(Cerrar);
        gameObject.SetActive(false); // arranca oculto
    }

    private void OnEnable()
    {
        if (GestorInvestigacion.Instance != null)
            GestorInvestigacion.Instance.OnCambiado += Refrescar;
    }

    private void OnDisable()
    {
        if (GestorInvestigacion.Instance != null)
            GestorInvestigacion.Instance.OnCambiado -= Refrescar;
    }

    // Refresca la cuenta atrás mientras el popup está abierto y hay algo en curso.
    private void Update()
    {
        if (nodo == null || GestorInvestigacion.Instance == null) return;
        if (GestorInvestigacion.Instance.EstaInvestigando(nodo.id)) RefrescarEstadoYBoton();
    }

    public void Mostrar(NodoInvestigacion nuevoNodo)
    {
        nodo = nuevoNodo;
        gameObject.SetActive(true);
        Refrescar();
    }

    public void Cerrar() { gameObject.SetActive(false); }

    private void Investigar()
    {
        if (nodo == null || GestorInvestigacion.Instance == null) return;
        GestorInvestigacion.Instance.IniciarInvestigacion(nodo.id);
        Refrescar();
    }

    private void Cancelar()
    {
        if (nodo == null || GestorInvestigacion.Instance == null) return;
        GestorInvestigacion.Instance.CancelarInvestigacion(nodo.id);
        Refrescar();
    }

    private void Refrescar()
    {
        GestorInvestigacion g = GestorInvestigacion.Instance;
        if (g == null || nodo == null) return;

        int nivel = g.ObtenerNivel(nodo.id);
        bool maximo = g.EstaAlMaximo(nodo.id);
        long coste = g.CalcularCosteSiguiente(nodo.id);
        double dur = g.DuracionSiguienteSegundos(nodo.id);

        if (imagenIcono != null && nodo.icono != null) imagenIcono.sprite = nodo.icono;
        if (textoNombre != null) textoNombre.text = nodo.nombre;
        if (textoDescripcion != null) textoDescripcion.text = nodo.descripcion;
        if (textoNivel != null)
            textoNivel.text = nodo.sinTope ? $"Nivel {nivel}" : $"Nivel {nivel}/{nodo.nivelMaximo}";
        if (textoEfecto != null) textoEfecto.text = DescribirEfecto(nivel);
        if (textoCoste != null) textoCoste.text = maximo ? "Coste: MAX" : $"Coste: {coste} Núcleos";
        if (textoDuracion != null) textoDuracion.text = maximo ? "" : $"Duración: {FormatearTiempo(dur)}";

        RefrescarEstadoYBoton();
    }

    private void RefrescarEstadoYBoton()
    {
        GestorInvestigacion g = GestorInvestigacion.Instance;
        if (g == null || nodo == null) return;

        int nivel = g.ObtenerNivel(nodo.id);
        bool desbloqueado = g.EstaDesbloqueado(nodo.id);
        bool maximo = g.EstaAlMaximo(nodo.id);
        bool investigando = g.EstaInvestigando(nodo.id);
        bool otraEnCurso = g.HayInvestigacionEnCurso() && !investigando;
        bool puede = g.PuedeIniciar(nodo.id);

        if (textoEstado != null)
        {
            if (!desbloqueado) textoEstado.text = "Bloqueado";
            else if (maximo) textoEstado.text = "Nivel máximo";
            else if (investigando) textoEstado.text = $"Investigando… {FormatearTiempo(g.SegundosRestantes(nodo.id))}";
            else if (otraEnCurso) textoEstado.text = "Otra investigación en curso";
            else if (puede) textoEstado.text = "Disponible";
            else textoEstado.text = "Te faltan Núcleos";
        }

        if (botonInvestigar != null) botonInvestigar.interactable = puede;
        if (textoBotonInvestigar != null)
            textoBotonInvestigar.text = investigando ? "En curso…" : (nivel <= 0 ? "Investigar" : "Mejorar");

        if (botonCancelar != null) botonCancelar.gameObject.SetActive(investigando);
    }

    // Texto del efecto acumulado: "×1.44 (×1.20/nivel)", "−15% (−5%/nivel)" o, para los
    // que van en unidades planas (autoclicks/s, horas, intentos…), "+20/s (+1/s por nivel)".
    private string DescribirEfecto(int nivel)
    {
        if (nodo.tipoEfecto == TipoEfectoInvestigacion.Ninguno) return "";

        // Cascada de Fallos: el valor son "doblajes" del tope de vulnerabilidad del Hackeo
        // (V_max = 2^niveles), no un porcentaje ni una suma.
        if (nodo.tipoEfecto == TipoEfectoInvestigacion.VulnerabilidadApilable)
        {
            double topeTotal = System.Math.Pow(2.0, nivel * nodo.valorPorNivel);
            double topePorNivel = System.Math.Pow(2.0, nodo.valorPorNivel);
            return $"×{topeTotal:0.##} al tope de vulnerabilidad (×{topePorNivel:0.##}/nivel)";
        }

        if (nodo.modoEfecto == ModoEfectoInvestigacion.Multiplicativo)
        {
            double factor = System.Math.Pow(nodo.valorPorNivel, nivel);
            return $"×{factor:0.##} (×{nodo.valorPorNivel:0.##}/nivel)";
        }

        string signo = EsReductor(nodo.tipoEfecto) ? "−" : "+";

        // Aditivos con UNIDAD PLANA (no porcentaje): autoclicks/s, horas, intentos, enemigos.
        string unidad = UnidadPlana(nodo.tipoEfecto);
        if (unidad != null)
        {
            double porNivelU = nodo.valorPorNivel;
            double totalU = nivel * porNivelU;
            return $"{signo}{totalU:0.##}{unidad} ({signo}{porNivelU:0.##}{unidad} por nivel)";
        }

        // Aditivos en PORCENTAJE.
        double porNivel = nodo.valorPorNivel * 100.0;
        double total = nivel * porNivel;
        return $"{signo}{total:0.#}% ({signo}{porNivel:0.#}%/nivel)";
    }

    // ¿El efecto RESTA (se muestra con signo −)?
    private static bool EsReductor(TipoEfectoInvestigacion t)
    {
        return t == TipoEfectoInvestigacion.ReduccionVidaJefe
            || t == TipoEfectoInvestigacion.ReduccionCosteHeroes
            || t == TipoEfectoInvestigacion.ReduccionCooldownHabilidades
            || t == TipoEfectoInvestigacion.ReduccionCosteInvestigacion
            || t == TipoEfectoInvestigacion.ReduccionTiempoInvestigacion
            || t == TipoEfectoInvestigacion.ReduccionPunksParaJefe;
    }

    // Sufijo de unidad para los aditivos que NO son porcentaje; null = va en %.
    private static string UnidadPlana(TipoEfectoInvestigacion t)
    {
        switch (t)
        {
            case TipoEfectoInvestigacion.AutoClickPasivo: return "/s";
            case TipoEfectoInvestigacion.HorasOfflineExtra: return " h";
            case TipoEfectoInvestigacion.IntentosMazmorraExtra: return " intentos";
            case TipoEfectoInvestigacion.ReduccionPunksParaJefe: return " enemigos";
            // Habilidades: aditivos que van en conteo/segundos, NO en porcentaje.
            case TipoEfectoInvestigacion.MasDuracionHabilidad: return " s";
            case TipoEfectoInvestigacion.LluviaGolpesReales: return " golpes";
            case TipoEfectoInvestigacion.CargasMaxSobrecarga: return " cargas";
            case TipoEfectoInvestigacion.CargasInicialesSobrecarga: return " cargas";
            default: return null;
        }
    }

    // Duración legible: "45s", "12m 30s", "2h 05m", "3d 04h".
    private static string FormatearTiempo(double seg)
    {
        if (seg <= 0) return "instantánea";
        int s = Mathf.CeilToInt((float)seg);
        int d = s / 86400, h = (s % 86400) / 3600, m = (s % 3600) / 60, sec = s % 60;
        if (d > 0) return $"{d}d {h:00}h";
        if (h > 0) return $"{h}h {m:00}m";
        if (m > 0) return $"{m}m {sec:00}s";
        return $"{sec}s";
    }
}
