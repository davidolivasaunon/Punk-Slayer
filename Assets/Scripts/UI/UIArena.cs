using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// UI DE LA ARENA PvP  (dos pantallas)
// · Pestaña Arena: ranking de arena, combates restantes (X/5), botón "Pelear" y
//   botón de salir.
// · Popup de selección de rival (al pulsar "Pelear"): hasta 4 rivales propuestos
//   (2 por encima + 2 por debajo) con su info, un botón de pelear por rival y
//   un botón de cerrar.
// · Panel de resultado tras el combate.
// La lógica vive en ControladorArena/GestorRankingArena; aquí solo se pinta y se
// cablea. Asigna las referencias [SerializeField] en el inspector.
// ─────────────────────────────────────────────────────────────────────────────
public class UIArena : MonoBehaviour
{
    [Header("Lógica")]
    [SerializeField] private ControladorArena controlador; // si null, se busca
    [SerializeField] private GameManager gameManager;      // para formatear números

    [Header("Pestaña Arena (pantalla 1)")]
    [SerializeField] private GameObject panelArena;        // la pestaña en sí
    [SerializeField] private GameObject popupRaiz;         // todo el popup (botón salir)
    [SerializeField] private TextMeshProUGUI textoMiPuesto;  // "Tu puesto: #5 · 1023 pts" (pill antigua, opcional)
    [SerializeField] private TextMeshProUGUI textoCombates;  // "3/5"
    [SerializeField] private Button botonPelear;           // abre el popup de selección
    [SerializeField] private Button botonRefrescar;        // opcional
    [SerializeField] private Button botonSalir;            // cierra todo el popup
    [Tooltip("Cabecera + ranking + pie de la pestaña Arena (Cabecera, RankingArena, Pie). " +
             "Comparten fondo con panelSeleccionRival (mismo PantallaArena): al no tener cada " +
             "uno su propio fondo, hay que ocultarlos a mano mientras la lista de rivales está " +
             "abierta o se ven todos superpuestos.")]
    [SerializeField] private GameObject[] contenidoPestana;

    [Header("Tickets de Arena (combate extra; la pill la monta el menú Punk Slayer/Arena)")]
    [Tooltip("Pill del contador de tickets (junto a la de intentos). El saldo SOLO se muestra aquí; el botón PELEAR enseña el precio. Opcional.")]
    [SerializeField] private GameObject raizTickets;
    [Tooltip("Número de tickets dentro de la pill.")]
    [SerializeField] private TextMeshProUGUI textoTickets;
    [Tooltip("Etiqueta del botón PELEAR, para ponerle el precio ('Pelear · 1 Ticket'). Opcional.")]
    [SerializeField] private TextMeshProUGUI textoBotonPelear;
    [Tooltip("Color del número con tickets disponibles (morado del tema).")]
    [SerializeField] private Color colorTickets = new Color(0.72f, 0.60f, 1.00f);
    [Tooltip("Color del número a 0 tickets (pill apagada).")]
    [SerializeField] private Color colorTicketsCero = new Color(1f, 1f, 1f, 0.35f);

    [Header("Tarjeta 'Tu puesto' (fija sobre el ranking; la monta el menú Punk Slayer/Arena)")]
    // Si la tarjeta está cableada, tu fila deja de añadirse al final del scroll:
    // vives siempre en la tarjeta (y resaltado en la lista si entras en el top).
    [SerializeField] private GameObject tarjetaMiPuesto;
    [SerializeField] private TextMeshProUGUI textoMiPuestoNum; // "#27"
    [SerializeField] private TextMeshProUGUI textoMiNombre;
    [SerializeField] private TextMeshProUGUI textoMiPoder;     // "Poder 1.2M"
    [SerializeField] private TextMeshProUGUI textoMiPuntos;    // "1000 pts"
    [SerializeField] private Image imagenMiAvatar;

    [Header("Ranking de arena")]
    [SerializeField] private Transform contenedorRanking;  // Content del ScrollView
    [SerializeField] private UIFilaRanking prefabFilaRanking; // reutiliza el prefab del ranking
    [SerializeField] private GameObject textoCargandoRanking;
    [SerializeField] private GameObject textoVacioRanking;
    [SerializeField] private int cuantosRanking = 20;

    [Header("Selección de rival (pantalla 2)")]
    [SerializeField] private GameObject panelSeleccionRival;
    [SerializeField] private Transform contenedorRivales;
    [Tooltip("Reutiliza el MISMO prefab de fila del ranking: los rivales se ven idénticos " +
             "(puesto, avatar, nombre, poder, pts). La fila entera pelea al tocarla.")]
    [SerializeField] private UIFilaRanking prefabFilaRival;
    [SerializeField] private GameObject textoCargandoRivales;
    [SerializeField] private GameObject textoVacioRivales;
    [SerializeField] private Button botonCerrarSeleccion;

    [Header("Resultado")]
    [SerializeField] private GameObject panelResultado;
    [SerializeField] private TextMeshProUGUI textoTituloResultado; // "¡VICTORIA!" / "Derrota"
    [SerializeField] private TextMeshProUGUI textoDetalleResultado;
    [SerializeField] private TextMeshProUGUI textoDelta;           // "+18 pts · 1041"
    [SerializeField] private Button botonCerrarResultado;

    [Header("Combate animado")]
    [Tooltip("Reproductor de combate (AnimadorCombate). Si está, los combates se ven animados.")]
    [SerializeField] private AnimadorCombate reproductorCombate;
    [Tooltip("Panel del combate (escenario con cámaras/RawImages) que se muestra durante la pelea.")]
    [SerializeField] private GameObject panelCombate;
    [Tooltip("Botón para saltar la animación e ir directo al resultado.")]
    [SerializeField] private Button botonSaltarCombate;
    [Tooltip("Avatar por defecto del rival si su snapshot es antiguo y no trae avatarId.")]
    [SerializeField] private FichaCombatiente fichaRivalPorDefecto;

    private ResultadoArena resultadoPendiente; // resultado a pintar tras la animación
    private readonly List<UIFilaRanking> filasRival = new List<UIFilaRanking>();
    private List<GestorRankingArena.EntradaArena> rivalesCacheados = null;
    private int tokenRanking = 0;
    private int tokenRivales = 0;
    private bool peleando = false;

    private void Awake()
    {
        if (controlador == null) controlador = FindAnyObjectByType<ControladorArena>();
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();

        // El nick puede ser larguísimo: una línea con elipsis en la tarjeta fija.
        UIFilaRanking.SinDesbordes(textoMiNombre);

        if (botonPelear != null) botonPelear.onClick.AddListener(AbrirSeleccion);
        if (botonRefrescar != null) botonRefrescar.onClick.AddListener(Refrescar);
        if (botonSalir != null) botonSalir.onClick.AddListener(Salir);
        if (botonCerrarSeleccion != null) botonCerrarSeleccion.onClick.AddListener(CerrarSeleccion);
        if (botonCerrarResultado != null) botonCerrarResultado.onClick.AddListener(CerrarResultado);
        if (botonSaltarCombate != null) botonSaltarCombate.onClick.AddListener(SaltarCombate);
    }

    private void OnEnable()
    {
        if (controlador != null)
        {
            controlador.OnResultado += MostrarResultado;
            controlador.OnEstadoCambiado += RefrescarCabecera;
            controlador.OnSinCombates += AvisarSinCombates;
        }
        // Los tickets pueden caer desde fuera (recompensas de atención) con la
        // pantalla abierta; el GameManager avisa.
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        if (gameManager != null) gameManager.OnTicketsArenaCambiados += RefrescarCabecera;
    }

    private void OnDisable()
    {
        if (controlador != null)
        {
            controlador.OnResultado -= MostrarResultado;
            controlador.OnEstadoCambiado -= RefrescarCabecera;
            controlador.OnSinCombates -= AvisarSinCombates;
        }
        if (gameManager != null) gameManager.OnTicketsArenaCambiados -= RefrescarCabecera;
    }

    // ─── Apertura de la pestaña (la llama el botón "Arena" / la barra de pestañas)
    public void Abrir()
    {
        if (panelArena != null) panelArena.SetActive(true);
        if (panelSeleccionRival != null) panelSeleccionRival.SetActive(false);
        if (panelResultado != null) panelResultado.SetActive(false);
        MostrarContenidoPestana(true); // por si se cerró el popup con la selección de rival abierta
        Refrescar();
    }

    public void Salir()
    {
        if (popupRaiz != null) popupRaiz.SetActive(false);
        else if (panelArena != null) panelArena.SetActive(false);
    }

    public void Refrescar()
    {
        RefrescarCabecera();
        _ = CargarRanking();
        _ = PrecargarRivales(); // carga rivales en background para que estén listos al pulsar "Pelear"
    }

    private async System.Threading.Tasks.Task PrecargarRivales()
    {
        if (controlador == null) return;
        var opciones = await controlador.ObtenerOpciones();
        if (rivalesCacheados == null) rivalesCacheados = opciones; // no sobreescribe si CargarRivales terminó antes
    }

    private void RefrescarCabecera()
    {
        if (textoCombates != null)
        {
            int c = controlador != null ? controlador.CombatesRestantes() : 0;
            textoCombates.text = $"{c}/{ControladorArena.MAX_COMBATES_ARENA}";
        }

        // Tickets: la pill es el ÚNICO sitio donde se ve el saldo (el botón
        // PELEAR solo muestra el precio cuando toca pagar con ticket).
        long tickets = controlador != null ? controlador.TicketsDisponibles() : 0;
        if (textoTickets != null)
        {
            textoTickets.text = tickets.ToString();
            textoTickets.color = tickets > 0 ? colorTickets : colorTicketsCero;
        }

        bool conTicket = controlador != null && controlador.PeleariaConTicket();
        if (textoBotonPelear != null)
            textoBotonPelear.text = conTicket ? "Pelear · 1 Ticket" : "Pelear";

        if (botonPelear != null)
            botonPelear.interactable = controlador != null && controlador.PuedePelear();

        _ = RefrescarMiPuesto();
    }

    private async System.Threading.Tasks.Task RefrescarMiPuesto()
    {
        if (GestorRankingArena.Instance == null) return;
        var mia = await GestorRankingArena.Instance.ObtenerMiEntrada();

        // Pill antigua (se mantiene por si la tarjeta no está montada).
        if (textoMiPuesto != null)
        {
            textoMiPuesto.text = mia.HasValue
                ? $"Tu puesto: #{mia.Value.puesto}  ·  {(long)mia.Value.rating} pts"
                : "Aún no estás en la arena";
        }

        // Tarjeta fija: puesto/nombre/pts del leaderboard; poder y avatar LOCALES
        // (siempre al día, aunque el snapshot subido sea más viejo).
        if (textoMiPuestoNum != null) textoMiPuestoNum.text = mia.HasValue ? $"#{mia.Value.puesto}" : "—";
        if (textoMiNombre != null)
            textoMiNombre.text = mia.HasValue ? UIFilaRanking.AcortarNick(mia.Value.nombre) : "Tú";
        if (textoMiPuntos != null) textoMiPuntos.text = mia.HasValue ? $"{(long)mia.Value.rating} pts" : "Sin ranking";
        if (textoMiPoder != null) textoMiPoder.text = PoderPropio();
        if (imagenMiAvatar != null)
        {
            Sprite sp = ResolverIconoAvatar(PerfilJugador.Instance != null ? PerfilJugador.Instance.AvatarId : "");
            imagenMiAvatar.sprite = sp;
            imagenMiAvatar.enabled = sp != null;
        }
    }

    // "Poder 1.2M" con el equipo actual (o "" si no hay gestor de equipo).
    private string PoderPropio()
    {
        if (GestorEquipoDios.Instance == null) return "";
        return "Poder " + Fmt(GestorEquipoDios.Instance.CalcularPoderEquipo());
    }

    // ─── Ranking de arena (pantalla 1) ───────────────────────────────────────
    private async System.Threading.Tasks.Task CargarRanking()
    {
        if (controlador == null || GestorRankingArena.Instance == null) return;

        int miToken = ++tokenRanking;
        if (textoCargandoRanking != null) textoCargandoRanking.SetActive(true);
        if (textoVacioRanking != null) textoVacioRanking.SetActive(false);

        // Me aseguro de existir en el leaderboard y lanzo ambas consultas en paralelo.
        await controlador.AsegurarEntrada();
        var tareaTop = GestorRankingArena.Instance.ObtenerTop(cuantosRanking);
        var tareaYo  = GestorRankingArena.Instance.ObtenerMiEntrada();
        await System.Threading.Tasks.Task.WhenAll(tareaTop, tareaYo);
        var top       = tareaTop.Result;
        var miEntrada = tareaYo.Result;

        if (miToken != tokenRanking) return; // entró otro refresco

        // Sin tarjeta fija (montaje antiguo): si no estás en el top visible, tu fila
        // se añade al final. Con la tarjeta, tú ya vives siempre encima de la lista.
        bool yoEnTop = false;
        foreach (var e in top) { if (e.esYo) { yoEnTop = true; break; } }
        if (tarjetaMiPuesto == null && !yoEnTop && miEntrada.HasValue) top.Add(miEntrada.Value);

        LimpiarHijos(contenedorRanking);
        if (textoCargandoRanking != null) textoCargandoRanking.SetActive(false);

        if (contenedorRanking != null && prefabFilaRanking != null)
        {
            foreach (var e in top)
            {
                // Mi fila usa mis datos locales (lo más actual); el resto, su snapshot.
                string idAvatar = e.esYo
                    ? (PerfilJugador.Instance != null ? PerfilJugador.Instance.AvatarId : "")
                    : (e.snapshot != null ? e.snapshot.avatarId : "");
                string poder = e.esYo
                    ? PoderPropio()
                    : (e.snapshot != null && e.snapshot.poder > 0 ? "Poder " + Fmt(e.snapshot.poder) : "");
                UIFilaRanking fila = Instantiate(prefabFilaRanking, contenedorRanking);
                fila.Configurar(e.puesto, e.nombre, $"{(long)e.rating} pts", e.esYo, ResolverIconoAvatar(idAvatar), poder);
            }
        }

        if (textoVacioRanking != null) textoVacioRanking.SetActive(top.Count == 0);
    }

    // Resuelve un id de avatar a su sprite vía el catálogo central. Null si no hay.
    private Sprite ResolverIconoAvatar(string avatarId)
    {
        if (string.IsNullOrEmpty(avatarId)) return null;
        if (PerfilJugador.Instance == null || PerfilJugador.Instance.Catalogo == null) return null;
        FichaCombatiente ficha = PerfilJugador.Instance.Catalogo.Buscar(avatarId);
        return ficha != null ? ficha.icono : null;
    }

    // ─── Popup de selección de rival (pantalla 2) ────────────────────────────
    private void AbrirSeleccion()
    {
        MostrarContenidoPestana(false); // si no, se ve la cabecera/ranking/pie detrás
        if (panelSeleccionRival != null) panelSeleccionRival.SetActive(true);
        // Si ya hay datos en caché los muestra de inmediato; CargarRivales actualiza en background.
        if (rivalesCacheados != null) PintarRivales(rivalesCacheados);
        _ = CargarRivales();
    }

    private void CerrarSeleccion()
    {
        if (panelSeleccionRival != null) panelSeleccionRival.SetActive(false);
        MostrarContenidoPestana(true);
    }

    // Cabecera/ranking/pie de la pestaña Arena: se ocultan mientras panelSeleccionRival
    // está abierto (comparten fondo, ver el tooltip de contenidoPestana).
    private void MostrarContenidoPestana(bool visible)
    {
        if (contenidoPestana == null) return;
        for (int i = 0; i < contenidoPestana.Length; i++)
            if (contenidoPestana[i] != null) contenidoPestana[i].SetActive(visible);
    }

    private async System.Threading.Tasks.Task CargarRivales()
    {
        if (controlador == null) return;

        int miToken = ++tokenRivales;
        // Muestra el spinner solo si no hay caché que mostrar mientras se carga.
        if (textoCargandoRivales != null) textoCargandoRivales.SetActive(rivalesCacheados == null);
        if (textoVacioRivales != null) textoVacioRivales.SetActive(false);

        List<GestorRankingArena.EntradaArena> opciones = await controlador.ObtenerOpciones();

        if (miToken != tokenRivales) return;

        rivalesCacheados = opciones;
        if (textoCargandoRivales != null) textoCargandoRivales.SetActive(false);
        PintarRivales(opciones);
    }

    private void PintarRivales(List<GestorRankingArena.EntradaArena> opciones)
    {
        bool puede = controlador != null && controlador.PuedePelear() && !peleando;

        int idx = 0;
        for (; idx < opciones.Count; idx++)
        {
            UIFilaRanking fila = ObtenerFilaRival(idx);
            if (fila == null) continue;

            GestorRankingArena.EntradaArena rival = opciones[idx]; // captura por valor

            // Misma info y formato que el ranking: puesto, avatar, nombre, poder, pts.
            string idAvatar = rival.snapshot != null ? rival.snapshot.avatarId : "";
            string poder = rival.snapshot != null && rival.snapshot.poder > 0
                ? "Poder " + Fmt(rival.snapshot.poder) : "";
            fila.Configurar(rival.puesto, rival.nombre, $"{(long)rival.rating} pts",
                            rival.esYo, ResolverIconoAvatar(idAvatar), poder);
            fila.ConfigurarBotonPelear(() => Pelear(rival), puede);
        }

        for (int i = idx; i < filasRival.Count; i++)
            if (filasRival[i] != null) filasRival[i].gameObject.SetActive(false);

        if (textoVacioRivales != null) textoVacioRivales.SetActive(opciones.Count == 0);
    }

    private UIFilaRanking ObtenerFilaRival(int idx)
    {
        if (prefabFilaRival == null || contenedorRivales == null) return null;

        if (idx < filasRival.Count)
        {
            filasRival[idx].gameObject.SetActive(true);
            return filasRival[idx];
        }

        UIFilaRanking nueva = Instantiate(prefabFilaRival, contenedorRivales);
        nueva.gameObject.SetActive(true);
        filasRival.Add(nueva);
        return nueva;
    }

    // ─── Pelear ──────────────────────────────────────────────────────────────
    private async void Pelear(GestorRankingArena.EntradaArena rival)
    {
        if (controlador == null || peleando) return;
        if (!controlador.PuedePelear()) { AvisarSinCombates(); return; }

        peleando = true;
        BloquearBotonesRival();

        await controlador.Pelear(rival); // dispara OnResultado

        peleando = false;
        RefrescarCabecera();       // combates/rating cambiaron
        _ = CargarRanking();       // el ranking pudo moverse
        _ = CargarRivales();       // nuevos rivales / ratings
    }

    private void BloquearBotonesRival()
    {
        for (int i = 0; i < filasRival.Count; i++)
            if (filasRival[i] != null) filasRival[i].SetInteractable(false);
    }

    // ─── Resultado ───────────────────────────────────────────────────────────
    private void MostrarResultado(ResultadoArena res)
    {
        if (res == null) return;

        // Ficha del rival = su avatar (resuelto por avatarId del snapshot), o el
        // por defecto si su snapshot es antiguo / no se encuentra.
        FichaCombatiente fichaRival = null;
        if (res.rival.snapshot != null && PerfilJugador.Instance != null && PerfilJugador.Instance.Catalogo != null)
            fichaRival = PerfilJugador.Instance.Catalogo.Buscar(res.rival.snapshot.avatarId);
        if (fichaRival == null) fichaRival = fichaRivalPorDefecto;

        bool puedeAnimar = res.resultado != null
                           && reproductorCombate != null
                           && fichaRival != null
                           && PerfilJugador.Instance != null
                           && PerfilJugador.Instance.Avatar != null;

        if (puedeAnimar) ReproducirCombate(res, fichaRival);
        else PintarResultado(res);
    }

    // Abre el panel de combate y reproduce (tu avatar vs el avatar del rival).
    // Al terminar —o al Saltar— se pinta el panel de resultado.
    private void ReproducirCombate(ResultadoArena res, FichaCombatiente fichaRival)
    {
        resultadoPendiente = res;
        if (panelResultado != null) panelResultado.SetActive(false);
        if (panelCombate != null) panelCombate.SetActive(true);
        if (botonSaltarCombate != null) botonSaltarCombate.gameObject.SetActive(true);

        FichaCombatiente heroe = PerfilJugador.Instance.Avatar;
        reproductorCombate.Reproducir(res.resultado, heroe, fichaRival, AlTerminarCombate);
    }

    private void SaltarCombate()
    {
        if (reproductorCombate != null) reproductorCombate.Saltar();
    }

    private void AlTerminarCombate()
    {
        if (panelCombate != null) panelCombate.SetActive(false);
        if (botonSaltarCombate != null) botonSaltarCombate.gameObject.SetActive(false);
        if (resultadoPendiente != null)
        {
            PintarResultado(resultadoPendiente);
            resultadoPendiente = null;
        }
    }

    private void PintarResultado(ResultadoArena res)
    {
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
            textoDetalleResultado.text = "Sin combates ni tickets por hoy.\nVuelve mañana (reset diario) o consigue tickets en las recompensas.";
        if (textoDelta != null) textoDelta.text = "";
    }

    private void CerrarResultado()
    {
        if (panelResultado != null) panelResultado.SetActive(false);
    }

    // ─── Utilidades ──────────────────────────────────────────────────────────
    private string Fmt(double v)
    {
        return gameManager != null ? gameManager.FormatearNumero(v) : v.ToString("0.##");
    }

    private void LimpiarHijos(Transform t)
    {
        if (t == null) return;
        for (int i = t.childCount - 1; i >= 0; i--)
            Destroy(t.GetChild(i).gameObject);
    }
}
