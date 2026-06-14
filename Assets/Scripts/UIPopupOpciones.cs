using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// MENÚ DE OPCIONES con dos pestañas: PERFIL y AJUSTES.
//   • Perfil: muestra el nick e icono, y abre el ranking. El nick se EDITA con el
//     componente UINick (ponlo en el PanelPerfil con su input/botón/aviso).
//   • Ajustes: cuenta (vincular / recuperar) vía GestorNube. Las "Opcion X" son
//     placeholders futuros: NO se tocan aquí.
//
// Pon este componente en un objeto SIEMPRE ACTIVO (p. ej. el propio PopupOpciones,
// que no se desactiva a sí mismo) y asigna como "panelPopup"/"fondoOscuro" lo que
// se muestra/oculta al abrir y cerrar.
// ─────────────────────────────────────────────────────────────────────────────
public class UIPopupOpciones : MonoBehaviour
{
    [Header("Mostrar / ocultar (se activan juntos)")]
    [SerializeField] private GameObject panelPopup;    // PanelCentral
    [SerializeField] private GameObject fondoOscuro;   // FondoOscuro (opcional)

    [Header("Pestañas")]
    [SerializeField] private Button botonPestanaPerfil;
    [SerializeField] private Button botonPestanaAjustes;
    [SerializeField] private GameObject panelPerfil;
    [SerializeField] private GameObject panelOpciones;   // panel de Ajustes (cuenta + opciones)
    [SerializeField] private Color colorPestanaActiva = new Color(0.69f, 0.49f, 1f);
    [SerializeField] private Color colorPestanaInactiva = new Color(0.25f, 0.22f, 0.32f);

    [Header("Perfil")]
    [SerializeField] private TextMeshProUGUI textoNickPerfil; // muestra el nick actual (opcional)
    [SerializeField] private Button botonRanking;
    [SerializeField] private UIRanking panelRanking;
    [SerializeField] private GameManager gameManager;

    [Header("Cuenta")]
    [SerializeField] private TextMeshProUGUI textoEstadoCuenta;
    [SerializeField] private TextMeshProUGUI textoMensaje;
    [SerializeField] private Button botonVincularCuenta;
    [SerializeField] private Button botonRecuperarCuenta;
    [SerializeField] private TextMeshProUGUI textoBotonVincular;
    [SerializeField] private TextMeshProUGUI textoBotonRecuperar;

    [Header("Abrir / Cerrar")]
    [SerializeField] private Button botonAbrirOpciones;
    [SerializeField] private Button botonCerrar;

    private bool _operacionEnCurso = false;

    private void Awake()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();

        if (botonAbrirOpciones != null) botonAbrirOpciones.onClick.AddListener(Abrir);
        if (botonCerrar != null) botonCerrar.onClick.AddListener(Cerrar);

        if (botonPestanaPerfil != null) botonPestanaPerfil.onClick.AddListener(MostrarPerfil);
        if (botonPestanaAjustes != null) botonPestanaAjustes.onClick.AddListener(MostrarAjustes);

        if (botonRanking != null) botonRanking.onClick.AddListener(AbrirRanking);
        if (botonVincularCuenta != null) botonVincularCuenta.onClick.AddListener(OnBotonVincular);
        if (botonRecuperarCuenta != null) botonRecuperarCuenta.onClick.AddListener(OnBotonRecuperar);

        Cerrar();
    }

    private void OnEnable()
    {
        if (GestorNube.Instancia != null)
        {
            GestorNube.Instancia.AlVincularCuenta += OnCuentaVinculada;
            GestorNube.Instancia.AlOcurrirError += OnError;
        }

        if (gameManager != null)
            gameManager.OnNickCambiado += ActualizarNick;
    }

    private void OnDisable()
    {
        if (GestorNube.Instancia != null)
        {
            GestorNube.Instancia.AlVincularCuenta -= OnCuentaVinculada;
            GestorNube.Instancia.AlOcurrirError -= OnError;
        }

        if (gameManager != null)
            gameManager.OnNickCambiado -= ActualizarNick;
    }

    // ── Abrir / Cerrar ──────────────────────────────────────────────────
    public void Abrir()
    {
        if (panelPopup != null) panelPopup.SetActive(true);
        if (fondoOscuro != null) fondoOscuro.SetActive(true);

        LimpiarMensaje();
        MostrarPerfil();      // pestaña por defecto
    }

    public void Cerrar()
    {
        if (panelPopup != null) panelPopup.SetActive(false);
        if (fondoOscuro != null) fondoOscuro.SetActive(false);
    }

    // ── Pestañas ────────────────────────────────────────────────────────
    public void MostrarPerfil()
    {
        if (panelPerfil != null) panelPerfil.SetActive(true);
        if (panelOpciones != null) panelOpciones.SetActive(false);
        PintarPestanas(true);
        ActualizarNick();
    }

    public void MostrarAjustes()
    {
        if (panelPerfil != null) panelPerfil.SetActive(false);
        if (panelOpciones != null) panelOpciones.SetActive(true);
        PintarPestanas(false);
        ActualizarEstado();
    }

    public void AbrirRanking()
    {
        if (panelRanking != null) panelRanking.Abrir();
    }

    // ── Perfil ──────────────────────────────────────────────────────────
    private void ActualizarNick()
    {
        if (textoNickPerfil == null || gameManager == null) return;
        string nick = gameManager.ObtenerNick();
        textoNickPerfil.text = string.IsNullOrEmpty(nick) ? "Sin nick" : nick;
    }

    private void PintarPestanas(bool perfilActiva)
    {
        SetColorTab(botonPestanaPerfil, perfilActiva);
        SetColorTab(botonPestanaAjustes, !perfilActiva);
    }

    private void SetColorTab(Button b, bool activa)
    {
        if (b == null) return;
        Image img = b.GetComponent<Image>();
        if (img != null) img.color = activa ? colorPestanaActiva : colorPestanaInactiva;
    }

    // ── Cuenta (vincular / recuperar) ───────────────────────────────────
    private async void OnBotonVincular()
    {
        if (_operacionEnCurso || GestorNube.Instancia == null) return;

        _operacionEnCurso = true;
        MostrarMensaje("Abriendo navegador...");
        ActualizarBotones(false);

        await GestorNube.Instancia.IniciarVinculacionCuenta();

        _operacionEnCurso = false;
        ActualizarBotones(true);
        ActualizarEstado();
    }

    private async void OnBotonRecuperar()
    {
        if (_operacionEnCurso || GestorNube.Instancia == null) return;

        _operacionEnCurso = true;
        MostrarMensaje("Abriendo navegador...");
        ActualizarBotones(false);

        // Recuperar = mismo flujo de login; Unity Auth reconoce la cuenta vinculada
        // y carga esa partida de la nube.
        await GestorNube.Instancia.IniciarVinculacionCuenta();

        _operacionEnCurso = false;
        ActualizarBotones(true);
        ActualizarEstado();
    }

    private void OnCuentaVinculada()
    {
        MostrarMensaje("✓ Cuenta vinculada. Tu progreso está protegido.");
        Invoke(nameof(ActualizarEstado), 0.5f);
    }

    private void OnError(string mensaje)
    {
        _operacionEnCurso = false;
        MostrarMensaje($"✗ {mensaje}");
        ActualizarBotones(true);
        ActualizarEstado();
    }

    private void ActualizarEstado()
    {
        if (GestorNube.Instancia == null) return;

        bool vinculada = GestorNube.Instancia.TieneCuentaVinculada;

        if (textoEstadoCuenta != null)
            textoEstadoCuenta.text = vinculada
                ? "Estado: Cuenta guardada ✓"
                : "Estado: Sesión anónima (sin cuenta)";

        if (botonVincularCuenta != null)
            botonVincularCuenta.gameObject.SetActive(!vinculada);

        if (botonRecuperarCuenta != null)
            botonRecuperarCuenta.gameObject.SetActive(true);

        if (textoBotonVincular != null)
            textoBotonVincular.text = "GUARDAR CUENTA";

        if (textoBotonRecuperar != null)
            textoBotonRecuperar.text = vinculada ? "CAMBIAR CUENTA" : "RECUPERAR CUENTA";
    }

    private void ActualizarBotones(bool activos)
    {
        if (botonVincularCuenta != null) botonVincularCuenta.interactable = activos;
        if (botonRecuperarCuenta != null) botonRecuperarCuenta.interactable = activos;
        if (botonCerrar != null) botonCerrar.interactable = activos;
    }

    private void MostrarMensaje(string msg)
    {
        if (textoMensaje != null) textoMensaje.text = msg;
    }

    private void LimpiarMensaje()
    {
        if (textoMensaje != null) textoMensaje.text = "";
    }
}