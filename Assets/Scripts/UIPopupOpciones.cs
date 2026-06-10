using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Popup de opciones: vinculación/recuperación de cuenta con Unity Player Accounts.
/// Sigue el mismo patrón que UIPopupPurgaSagrada.
/// 
/// JERARQUÍA EN LA ESCENA (crear manualmente):
/// 
/// Canvas
/// └── BtnOpciones          (Button, esquina superior izquierda)
/// └── PopupOpciones        (Panel con Image oscurecida, SetActive false al inicio)
///     ├── PanelFondo       (Image con fondo del popup, estilo gótico)
///     │   ├── TxtTitulo    (TextMeshProUGUI → "OPCIONES")
///     │   ├── TxtEstado    (TextMeshProUGUI → estado de la cuenta)
///     │   ├── BtnVincular  (Button → "GUARDAR CUENTA")
///     │   ├── BtnRecuperar (Button → "RECUPERAR CUENTA")
///     │   ├── BtnCerrar    (Button → "X")
///     │   └── TxtMensaje   (TextMeshProUGUI → feedback de operaciones)
/// </summary>
public class UIPopupOpciones : MonoBehaviour
{
    [Header("Panel principal")]
    [SerializeField] private GameObject panelPopup;

    [Header("Textos")]
    [SerializeField] private TextMeshProUGUI textoEstadoCuenta;
    [SerializeField] private TextMeshProUGUI textoMensaje;

    [Header("Botones")]
    [SerializeField] private Button botonAbrirOpciones;
    [SerializeField] private Button botonVincularCuenta;
    [SerializeField] private Button botonRecuperarCuenta;
    [SerializeField] private Button botonCerrar;

    [Header("Textos de botones")]
    [SerializeField] private TextMeshProUGUI textoBotonVincular;
    [SerializeField] private TextMeshProUGUI textoBotonRecuperar;

    private bool _operacionEnCurso = false;

    private void Awake()
    {
        if (botonAbrirOpciones != null)
            botonAbrirOpciones.onClick.AddListener(Abrir);

        if (botonCerrar != null)
            botonCerrar.onClick.AddListener(Cerrar);

        if (botonVincularCuenta != null)
            botonVincularCuenta.onClick.AddListener(OnBotonVincular);

        if (botonRecuperarCuenta != null)
            botonRecuperarCuenta.onClick.AddListener(OnBotonRecuperar);

        Cerrar();
    }

    private void OnEnable()
    {
        if (GestorNube.Instancia != null)
        {
            GestorNube.Instancia.AlVincularCuenta += OnCuentaVinculada;
            GestorNube.Instancia.AlOcurrirError += OnError;
        }
    }

    private void OnDisable()
    {
        if (GestorNube.Instancia != null)
        {
            GestorNube.Instancia.AlVincularCuenta -= OnCuentaVinculada;
            GestorNube.Instancia.AlOcurrirError -= OnError;
        }
    }

    // ── Abrir / Cerrar ──────────────────────────────────────────────────

    public void Abrir()
    {
        if (panelPopup != null)
            panelPopup.SetActive(true);

        LimpiarMensaje();
        ActualizarEstado();
    }

    public void Cerrar()
    {
        if (panelPopup != null)
            panelPopup.SetActive(false);
    }

    // ── Lógica de botones ───────────────────────────────────────────────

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

        // Recuperar = mismo flujo de login; si ya tiene cuenta vinculada
        // Unity Auth la reconoce y carga esa partida de la nube.
        await GestorNube.Instancia.IniciarVinculacionCuenta();

        _operacionEnCurso = false;
        ActualizarBotones(true);
        ActualizarEstado();
    }

    // ── Eventos del GestorNube ──────────────────────────────────────────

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

    // ── UI helpers ──────────────────────────────────────────────────────

    private void ActualizarEstado()
    {
        if (GestorNube.Instancia == null) return;

        bool vinculada = GestorNube.Instancia.TieneCuentaVinculada;

        // Texto de estado
        if (textoEstadoCuenta != null)
        {
            textoEstadoCuenta.text = vinculada
                ? "Estado: Cuenta guardada ✓"
                : "Estado: Sesión anónima (sin cuenta)";
        }

        // Botón vincular: visible si NO tiene cuenta vinculada
        if (botonVincularCuenta != null)
            botonVincularCuenta.gameObject.SetActive(!vinculada);

        // Botón recuperar: visible SIEMPRE (puede querer recuperar en un móvil nuevo)
        if (botonRecuperarCuenta != null)
            botonRecuperarCuenta.gameObject.SetActive(true);

        // Textos de los botones
        if (textoBotonVincular != null)
            textoBotonVincular.text = "GUARDAR CUENTA";

        if (textoBotonRecuperar != null)
            textoBotonRecuperar.text = vinculada ? "CAMBIAR CUENTA" : "RECUPERAR CUENTA";
    }

    private void ActualizarBotones(bool activos)
    {
        if (botonVincularCuenta != null)
            botonVincularCuenta.interactable = activos;
        if (botonRecuperarCuenta != null)
            botonRecuperarCuenta.interactable = activos;
        if (botonCerrar != null)
            botonCerrar.interactable = activos;
    }

    private void MostrarMensaje(string msg)
    {
        if (textoMensaje != null)
            textoMensaje.text = msg;
    }

    private void LimpiarMensaje()
    {
        if (textoMensaje != null)
            textoMensaje.text = "";
    }
}