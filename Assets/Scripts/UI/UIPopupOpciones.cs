using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// MENÚ DE OPCIONES con dos pestañas: PERFIL y AJUSTES.
//
// CÓMO ABRIR/CERRAR (importante):
//   El popup se ABRE activando este GameObject y se CIERRA desactivándolo.
//   • Deja este GameObject DESACTIVADO en la escena (para que arranque oculto).
//   • El botón de opciones del HUD debe ACTIVARLO. La forma más simple, sin código:
//       OnClick → arrastra este GameObject → función GameObject.SetActive → ✔ marcado.
//     (También puedes llamar por código a Abrir() desde un script del HUD.)
//   • El BotonCerrar (dentro del popup) ya se cablea solo a Cerrar().
//
// La vista se prepara sola en OnEnable cada vez que se abre (muestra Perfil y
// refresca estado), así que no hace falta que esté activo de antemano.
// ─────────────────────────────────────────────────────────────────────────────
public class UIPopupOpciones : MonoBehaviour
{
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

    [Header("Avatar del jugador")]
    [Tooltip("Imagen del personaje del jugador en el perfil (muestra el avatar elegido).")]
    [SerializeField] private Image imagenAvatar;
    [Tooltip("Botón sobre esa imagen: al tocarlo abre el selector de avatar.")]
    [SerializeField] private Button botonAvatar;
    [Tooltip("Popup del selector de personaje.")]
    [SerializeField] private UISelectorAvatar selectorAvatar;

    [Header("Cuenta")]
    [SerializeField] private TextMeshProUGUI textoEstadoCuenta;
    [SerializeField] private TextMeshProUGUI textoMensaje;
    [SerializeField] private Button botonVincularCuenta;
    [SerializeField] private Button botonRecuperarCuenta;
    [SerializeField] private Button botonCerrarSesion;
    [SerializeField] private TextMeshProUGUI textoBotonVincular;
    [SerializeField] private TextMeshProUGUI textoBotonRecuperar;
    [SerializeField] private TextMeshProUGUI textoBotonCerrarSesion;

    [Header("Cerrar")]
    [SerializeField] private Button botonCerrar;

    private bool _operacionEnCurso = false;
    private bool _cableado = false;

    // Doble toque para cerrar sesión: hasta cuándo vale la confirmación armada.
    private float _confirmarCierreHasta = -1f;

    private void Awake()
    {
        Cablear();
    }

    // Cablea los botones internos del popup. Idempotente (solo una vez).
    private void Cablear()
    {
        if (_cableado) return;
        _cableado = true;

        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();

        if (botonCerrar != null) botonCerrar.onClick.AddListener(Cerrar);
        if (botonPestanaPerfil != null) botonPestanaPerfil.onClick.AddListener(MostrarPerfil);
        if (botonPestanaAjustes != null) botonPestanaAjustes.onClick.AddListener(MostrarAjustes);
        if (botonRanking != null) botonRanking.onClick.AddListener(AbrirRanking);
        if (botonVincularCuenta != null) botonVincularCuenta.onClick.AddListener(OnBotonVincular);
        if (botonRecuperarCuenta != null) botonRecuperarCuenta.onClick.AddListener(OnBotonRecuperar);
        if (botonCerrarSesion != null) botonCerrarSesion.onClick.AddListener(OnBotonCerrarSesion);
        if (botonAvatar != null) botonAvatar.onClick.AddListener(AbrirSelectorAvatar);
    }

    private void OnEnable()
    {
        Cablear(); // por seguridad, por si se activa antes de un Awake previo

        if (GestorNube.Instancia != null)
        {
            GestorNube.Instancia.AlVincularCuenta += OnCuentaVinculada;
            GestorNube.Instancia.AlCerrarSesion += OnSesionCerrada;
            GestorNube.Instancia.AlOcurrirError += OnError;
        }
        if (gameManager != null)
            gameManager.OnNickCambiado += ActualizarNick;
        if (PerfilJugador.Instance != null)
            PerfilJugador.Instance.OnAvatarCambiado += ActualizarAvatar;

        // Preparar la vista cada vez que se abre.
        LimpiarMensaje();
        MostrarPerfil();
    }

    private void OnDisable()
    {
        if (GestorNube.Instancia != null)
        {
            GestorNube.Instancia.AlVincularCuenta -= OnCuentaVinculada;
            GestorNube.Instancia.AlCerrarSesion -= OnSesionCerrada;
            GestorNube.Instancia.AlOcurrirError -= OnError;
        }
        if (gameManager != null)
            gameManager.OnNickCambiado -= ActualizarNick;
        if (PerfilJugador.Instance != null)
            PerfilJugador.Instance.OnAvatarCambiado -= ActualizarAvatar;
    }

    // ── Abrir / Cerrar ──────────────────────────────────────────────────
    // Abrir = activar este objeto (OnEnable hace el resto). Útil si lo llamas por código.
    public void Abrir()  { gameObject.SetActive(true); }
    public void Cerrar() { gameObject.SetActive(false); }

    // ── Pestañas ────────────────────────────────────────────────────────
    public void MostrarPerfil()
    {
        if (panelPerfil != null) panelPerfil.SetActive(true);
        if (panelOpciones != null) panelOpciones.SetActive(false);
        PintarPestanas(true);
        ActualizarNick();
        ActualizarAvatar();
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

    // ── Avatar ──────────────────────────────────────────────────────────
    // Refresca la imagen del perfil con el icono del avatar elegido.
    private void ActualizarAvatar()
    {
        if (imagenAvatar == null || PerfilJugador.Instance == null) return;
        FichaCombatiente ficha = PerfilJugador.Instance.Avatar;
        if (ficha != null && ficha.icono != null) imagenAvatar.sprite = ficha.icono;
    }

    // Abre el popup del selector de personaje.
    private void AbrirSelectorAvatar()
    {
        if (selectorAvatar != null) selectorAvatar.Abrir();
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

        await GestorNube.Instancia.IniciarVinculacionCuenta();

        _operacionEnCurso = false;
        ActualizarBotones(true);
        ActualizarEstado();
    }

    // ── Cerrar sesión (doble toque para confirmar) ──────────────────────
    private async void OnBotonCerrarSesion()
    {
        if (_operacionEnCurso || GestorNube.Instancia == null) return;

        // Primer toque: solo avisa. El segundo (antes de 5 s) ejecuta.
        if (Time.unscaledTime > _confirmarCierreHasta)
        {
            _confirmarCierreHasta = Time.unscaledTime + 5f;
            if (textoBotonCerrarSesion != null) textoBotonCerrarSesion.text = "¿SEGURO?";
            MostrarMensaje("Saldrás de esta cuenta y empezarás una PARTIDA NUEVA. Tu progreso queda a salvo en la cuenta. Toca de nuevo para confirmar.");
            return;
        }

        _confirmarCierreHasta = -1f;
        _operacionEnCurso = true;
        MostrarMensaje("Cerrando sesión...");
        ActualizarBotones(false);

        await GestorNube.Instancia.CerrarSesion();

        // Si fue bien, el GameManager recarga la escena (partida nueva) y este
        // popup puede haber sido destruido: no tocar nada. Seguimos solo si
        // hubo error (la sesión sigue viva y el popup también).
        if (this == null) return;

        _operacionEnCurso = false;
        ActualizarBotones(true);
        ActualizarEstado();
    }

    // Se cierra sesión → partida nueva vía recarga de escena. Solo dejamos
    // constancia; la escena (y este popup) se reinician de inmediato.
    private void OnSesionCerrada()
    {
        MostrarMensaje("✓ Sesión cerrada. Empezando partida nueva...");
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

        // Sin cuenta: GUARDAR + RECUPERAR. Con cuenta: solo CERRAR SESIÓN
        // (el viejo "CAMBIAR CUENTA" reutilizaba el token cacheado y no dejaba
        // elegir otro correo; ahora el cambio es: cerrar sesión → recuperar).
        if (botonVincularCuenta != null)
            botonVincularCuenta.gameObject.SetActive(!vinculada);

        if (botonRecuperarCuenta != null)
            botonRecuperarCuenta.gameObject.SetActive(!vinculada);

        if (botonCerrarSesion != null)
            botonCerrarSesion.gameObject.SetActive(vinculada);

        if (textoBotonVincular != null)
            textoBotonVincular.text = "GUARDAR CUENTA";

        if (textoBotonRecuperar != null)
            textoBotonRecuperar.text = "RECUPERAR CUENTA";

        // Desarma la confirmación de cierre pendiente, si la había.
        _confirmarCierreHasta = -1f;
        if (textoBotonCerrarSesion != null)
            textoBotonCerrarSesion.text = "CERRAR SESIÓN";
    }

    private void ActualizarBotones(bool activos)
    {
        if (botonVincularCuenta != null) botonVincularCuenta.interactable = activos;
        if (botonRecuperarCuenta != null) botonRecuperarCuenta.interactable = activos;
        if (botonCerrarSesion != null) botonCerrarSesion.interactable = activos;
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