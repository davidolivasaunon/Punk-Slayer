using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// UI DE LA ARENA PvP
// · Cabecera: tu puesto/rating de arena y combates restantes (X/5).
// · Lista de hasta 4 rivales propuestos (2 por encima + 2 por debajo) con su info
//   detallada y un botón de pelear por rival.
// · Panel de resultado tras el combate (victoria/derrota + cambio de puntos).
// La lógica vive en ControladorArena; aquí solo se pinta y se cablea. Asigna las
// referencias [SerializeField] en el inspector.
// ─────────────────────────────────────────────────────────────────────────────
public class UIArena : MonoBehaviour
{
    [Header("Lógica")]
    [SerializeField] private ControladorArena controlador; // si null, se busca
    [SerializeField] private GameManager gameManager;      // para formatear números

    [Header("Cabecera")]
    [SerializeField] private GameObject panelArena;        // la pantalla en sí
    [SerializeField] private GameObject popupRaiz;         // todo el popup (cerrar del todo)
    [SerializeField] private TextMeshProUGUI textoMiPuesto;  // "Tu puesto: #5 · 1023"
    [SerializeField] private TextMeshProUGUI textoCombates;  // "3/5"
    [SerializeField] private Button botonRefrescar;
    [SerializeField] private Button botonCerrar;

    [Header("Lista de rivales")]
    [SerializeField] private Transform contenedorRivales;
    [SerializeField] private UIFilaRivalArena prefabFilaRival;
    [SerializeField] private GameObject textoCargando;
    [SerializeField] private GameObject textoVacio;

    [Header("Resultado")]
    [SerializeField] private GameObject panelResultado;
    [SerializeField] private TextMeshProUGUI textoTituloResultado; // "¡VICTORIA!" / "Derrota"
    [SerializeField] private TextMeshProUGUI textoDetalleResultado;
    [SerializeField] private TextMeshProUGUI textoDelta;           // "+18  (1041)"
    [SerializeField] private Button botonCerrarResultado;

    private readonly List<UIFilaRivalArena> filas = new List<UIFilaRivalArena>();
    private int tokenRefresco = 0;
    private bool peleando = false;

    private void Awake()
    {
        if (controlador == null) controlador = FindAnyObjectByType<ControladorArena>();
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();

        if (botonRefrescar != null) botonRefrescar.onClick.AddListener(Refrescar);
        if (botonCerrar != null) botonCerrar.onClick.AddListener(CerrarPopup);
        if (botonCerrarResultado != null) botonCerrarResultado.onClick.AddListener(CerrarResultado);
    }

    private void OnEnable()
    {
        if (controlador != null)
        {
            controlador.OnResultado += MostrarResultado;
            controlador.OnEstadoCambiado += RefrescarCabecera;
            controlador.OnSinCombates += AvisarSinCombates;
        }
    }

    private void OnDisable()
    {
        if (controlador != null)
        {
            controlador.OnResultado -= MostrarResultado;
            controlador.OnEstadoCambiado -= RefrescarCabecera;
            controlador.OnSinCombates -= AvisarSinCombates;
        }
    }

    // La abre el selector/botón de la pestaña de arena.
    public void Abrir()
    {
        if (panelArena != null) panelArena.SetActive(true);
        if (panelResultado != null) panelResultado.SetActive(false);
        Refrescar();
    }

    public void CerrarPopup()
    {
        if (popupRaiz != null) popupRaiz.SetActive(false);
        else if (panelArena != null) panelArena.SetActive(false);
    }

    public void Refrescar()
    {
        RefrescarCabecera();
        _ = CargarRivales();
    }

    private void RefrescarCabecera()
    {
        if (textoCombates != null)
        {
            int c = controlador != null ? controlador.CombatesRestantes() : 0;
            textoCombates.text = $"{c}/{ControladorArena.MAX_COMBATES_ARENA}";
        }
        _ = RefrescarMiPuesto();
    }

    private async System.Threading.Tasks.Task RefrescarMiPuesto()
    {
        if (GestorRankingArena.Instance == null || textoMiPuesto == null) return;
        var mia = await GestorRankingArena.Instance.ObtenerMiEntrada();
        if (mia.HasValue)
            textoMiPuesto.text = $"Tu puesto: #{mia.Value.puesto}  ·  {(long)mia.Value.rating} pts";
        else
            textoMiPuesto.text = "Aún no estás en la arena";
    }

    // ─── Carga de rivales propuestos ─────────────────────────────────────────
    private async System.Threading.Tasks.Task CargarRivales()
    {
        if (controlador == null) return;

        int miToken = ++tokenRefresco;
        if (textoCargando != null) textoCargando.SetActive(true);
        if (textoVacio != null) textoVacio.SetActive(false);

        List<GestorRankingArena.EntradaArena> opciones = await controlador.ObtenerOpciones();

        // Si entró otro refresco mientras esperábamos, abortamos.
        if (miToken != tokenRefresco) return;

        if (textoCargando != null) textoCargando.SetActive(false);
        PintarRivales(opciones);
    }

    private void PintarRivales(List<GestorRankingArena.EntradaArena> opciones)
    {
        int idx = 0;
        bool puede = controlador != null && controlador.PuedePelear();

        for (; idx < opciones.Count; idx++)
        {
            UIFilaRivalArena fila = ObtenerFila(idx);
            if (fila == null) continue;

            GestorRankingArena.EntradaArena rival = opciones[idx]; // captura por valor
            fila.Configurar(rival, gameManager, () => Pelear(rival));
            fila.SetInteractable(puede && !peleando);
        }

        for (int i = idx; i < filas.Count; i++)
            if (filas[i] != null) filas[i].gameObject.SetActive(false);

        if (textoVacio != null) textoVacio.SetActive(opciones.Count == 0);
    }

    private UIFilaRivalArena ObtenerFila(int idx)
    {
        if (prefabFilaRival == null || contenedorRivales == null) return null;

        if (idx < filas.Count)
        {
            filas[idx].gameObject.SetActive(true);
            return filas[idx];
        }

        UIFilaRivalArena nueva = Instantiate(prefabFilaRival, contenedorRivales);
        nueva.gameObject.SetActive(true);
        filas.Add(nueva);
        return nueva;
    }

    // ─── Pelear ──────────────────────────────────────────────────────────────
    private async void Pelear(GestorRankingArena.EntradaArena rival)
    {
        if (controlador == null || peleando) return;
        if (!controlador.PuedePelear()) { AvisarSinCombates(); return; }

        // Bloquea los botones mientras se resuelve (evita doble gasto).
        peleando = true;
        BloquearBotonesRivales();

        await controlador.Pelear(rival); // dispara OnResultado al terminar

        peleando = false;
        // Tras pelear, recargamos rivales y cabecera (rating/combates cambiaron).
        Refrescar();
    }

    private void BloquearBotonesRivales()
    {
        for (int i = 0; i < filas.Count; i++)
            if (filas[i] != null) filas[i].SetInteractable(false);
    }

    // ─── Resultado ───────────────────────────────────────────────────────────
    private void MostrarResultado(ResultadoArena res)
    {
        if (res == null) return;
        if (panelResultado != null) panelResultado.SetActive(true);

        if (textoTituloResultado != null)
            textoTituloResultado.text = res.victoria ? "¡VICTORIA!" : "Derrota";

        if (textoDetalleResultado != null && res.resultado != null)
        {
            ResultadoCombate r = res.resultado;
            textoDetalleResultado.text =
                $"vs {res.rival.nombre}\n" +
                $"Tu vida: {Fmt(r.vidaRestanteA)} ({r.porcentajeVidaA * 100:0.#}%)\n" +
                $"Vida rival: {Fmt(r.vidaRestanteB)} ({r.porcentajeVidaB * 100:0.#}%)\n" +
                $"Duración: {r.duracionSimulada:0.##}s" + (r.terminoPorTiempo ? " (por tiempo)" : "");
        }

        if (textoDelta != null)
        {
            string signo = res.delta >= 0 ? "+" : "";
            textoDelta.text = $"{signo}{res.delta} pts  ·  {(long)res.nuevoRating}";
        }
    }

    private void AvisarSinCombates()
    {
        if (panelResultado != null) panelResultado.SetActive(true);
        if (textoTituloResultado != null) textoTituloResultado.text = "Sin combates";
        if (textoDetalleResultado != null)
            textoDetalleResultado.text = "No te quedan combates por hoy.\nVuelve mañana (reset diario).";
        if (textoDelta != null) textoDelta.text = "";
    }

    private void CerrarResultado()
    {
        if (panelResultado != null) panelResultado.SetActive(false);
    }

    private string Fmt(double v)
    {
        return gameManager != null ? gameManager.FormatearNumero(v) : v.ToString("0.##");
    }
}
