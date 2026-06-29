using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Botón circular compacto para usar una habilidad activa desde el HUD de combate
/// (los 6 botones a la derecha del enemigo).
///
/// Muestra tres estados:
///   - LISTA:    círculo con su icono iluminado, sin quesito.
///   - ACTIVA:   icono iluminado + quesito que se vacía mostrando el tiempo de efecto restante.
///   - COOLDOWN: icono oscurecido + quesito que se vacía mostrando el cooldown restante.
///
/// Se refresca solo cada frame para que el quesito radial se mueva suave (no depende
/// del refresco "lento" del ActiveSkillManager).
/// </summary>
[RequireComponent(typeof(Button))]
public class UIBotonHabilidadRadial : MonoBehaviour
{
    [Header("Configuración")]
    public TipoHabilidadActiva tipoHabilidad = TipoHabilidadActiva.LluviaDeGolpes;

    [Tooltip("Si está marcado, oculta por completo el botón mientras la habilidad no esté desbloqueada. Si lo desmarcas, se queda visible (oscurecida + candado).")]
    public bool ocultarSiBloqueada = false;

    [Header("Referencias UI")]
    [Tooltip("Imagen con el icono de la habilidad (el círculo).")]
    public Image imagenIcono;

    [Tooltip("Imagen del 'quesito'. Debe estar en modo Image Type = Filled, Fill Method = Radial 360.")]
    public Image imagenQuesito;

    [Tooltip("Opcional: brillo/halo que solo se ve cuando la habilidad está LISTA o ACTIVA.")]
    public GameObject brillo;

    [Tooltip("Opcional: candado que solo se ve mientras la habilidad está BLOQUEADA.")]
    public GameObject candado;

    [Tooltip("Opcional: texto con los segundos restantes (cooldown o efecto).")]
    public TextMeshProUGUI textoTiempo;

    [Header("Colores del icono")]
    [Tooltip("Tinte del icono cuando la habilidad está DESBLOQUEADA (lista, activa o en cooldown). Se deja a color real para que el quesito de cooldown 'revele' el color al vaciarse.")]
    public Color tinteIluminado = Color.white;
    [Tooltip("Tinte del icono cuando la habilidad está BLOQUEADA y aun así se muestra (ocultarSiBloqueada = false).")]
    public Color tinteBloqueado = new Color(0.35f, 0.35f, 0.35f, 1f);

    [Header("Colores del quesito")]
    [Tooltip("Color del quesito mientras la habilidad está ACTIVA (efecto en curso).")]
    public Color colorQuesitoActiva = new Color(0.36f, 0.79f, 0.65f, 0.7f);  // verde esmeralda translúcido
    [Tooltip("Color del quesito mientras la habilidad está en COOLDOWN (sombra que tapa el icono y se va vaciando).")]
    public Color colorQuesitoCooldown = new Color(0f, 0f, 0f, 0.7f);          // sombra oscura

    [Header("Rendimiento")]
    [Tooltip("Cada cuánto se recalcula el estado lógico (lista/activa/cd). El quesito se interpola cada frame igual.")]
    [SerializeField] private float intervaloRefrescoEstado = 0.1f;

    private Button boton;
    private ActiveSkillManager manager;

    private float temporizadorRefresco;

    // Estado cacheado entre refrescos para no llamar a la lógica pesada cada frame.
    private bool desbloqueada;
    private bool puedeUsarse;
    private bool efectoActivo;

    private void Awake()
    {
        boton = GetComponent<Button>();
    }

    private void Start()
    {
        if (manager == null)
            manager = FindAnyObjectByType<ActiveSkillManager>();

        if (boton != null)
        {
            boton.onClick.RemoveAllListeners();
            boton.onClick.AddListener(OnClick);
        }

        if (imagenQuesito != null)
        {
            imagenQuesito.type = Image.Type.Filled;
            imagenQuesito.fillMethod = Image.FillMethod.Radial360;
        }

        RefrescarEstado();
    }

    private void OnClick()
    {
        if (manager != null)
            manager.UsarHabilidad(tipoHabilidad);

        // Refresco inmediato para que el quesito de cooldown aparezca al instante.
        RefrescarEstado();
    }

    private void Update()
    {
        // Si no encontramos el manager en Start (orden de inicialización, objeto
        // instanciado más tarde, etc.), seguimos reintentando en vez de quedarnos muertos.
        if (manager == null)
        {
            manager = FindAnyObjectByType<ActiveSkillManager>();

            if (manager == null)
                return;

            RefrescarEstado();
        }

        temporizadorRefresco += Time.deltaTime;
        if (temporizadorRefresco >= intervaloRefrescoEstado)
        {
            temporizadorRefresco = 0f;
            RefrescarEstado();
        }

        // El quesito se actualiza cada frame para que el barrido sea suave.
        if (desbloqueada)
            ActualizarQuesito();
    }

    /// <summary>
    /// Recalcula los flags lógicos y aplica icono / visibilidad / interactividad.
    /// </summary>
    private void RefrescarEstado()
    {
        if (manager == null)
            return;

        desbloqueada = manager.EstaDesbloqueada(tipoHabilidad);

        if (ocultarSiBloqueada)
        {
            if (gameObject.activeSelf != desbloqueada)
                gameObject.SetActive(desbloqueada);

            if (!desbloqueada)
                return;
        }

        puedeUsarse = desbloqueada && manager.PuedeUsarHabilidad(tipoHabilidad);
        efectoActivo = desbloqueada && manager.EstaEfectoActivo(tipoHabilidad);

        // Icono: si está desbloqueada se ve siempre a color real (incluso en cooldown).
        // El cooldown NO oscurece el icono; lo tapa el quesito oscuro, que al vaciarse
        // va revelando el color real de la habilidad.
        if (imagenIcono != null)
        {
            Sprite icono = manager.ObtenerIcono(tipoHabilidad);
            if (icono != null)
                imagenIcono.sprite = icono;

            imagenIcono.color = desbloqueada ? tinteIluminado : tinteBloqueado;
        }

        // Brillo: solo cuando está lista o activa (no en cooldown).
        if (brillo != null)
            brillo.SetActive(desbloqueada && (efectoActivo || puedeUsarse));

        // Candado: solo mientras está bloqueada.
        if (candado != null)
            candado.SetActive(!desbloqueada);

        // Si está bloqueada, no hay quesito ni tiempo (ActualizarQuesito no corre en ese caso).
        if (!desbloqueada)
        {
            if (imagenQuesito != null && imagenQuesito.gameObject.activeSelf)
                imagenQuesito.gameObject.SetActive(false);

            if (textoTiempo != null && textoTiempo.gameObject.activeSelf)
                textoTiempo.gameObject.SetActive(false);
        }

        // El botón es interactuable mientras la habilidad esté desbloqueada, así NO se
        // pone gris/apagado durante el cooldown. Si se pulsa en cooldown, el manager
        // simplemente la ignora.
        if (boton != null)
            boton.interactable = desbloqueada;
    }

    /// <summary>
    /// Ajusta el quesito radial cada frame según el tiempo restante del estado actual.
    /// Prioridad: activa > cooldown > lista (sin quesito).
    /// </summary>
    private void ActualizarQuesito()
    {
        if (imagenQuesito == null && textoTiempo == null)
            return;

        float fill = 0f;
        float segundosRestantes = 0f;
        Color color = colorQuesitoCooldown;
        bool hayQuesito = false;

        if (efectoActivo)
        {
            float restante = manager.ObtenerEfectoRestante(tipoHabilidad);
            float total = manager.ObtenerEfectoTotal(tipoHabilidad);

            if (restante > 0f && total > 0f)
            {
                fill = Mathf.Clamp01(restante / total);
                segundosRestantes = restante;
                color = colorQuesitoActiva;
                hayQuesito = true;
            }
        }
        else
        {
            float restante = manager.ObtenerCooldownRestante(tipoHabilidad);
            float total = manager.ObtenerCooldownTotal(tipoHabilidad);

            if (restante > 0f && total > 0f)
            {
                fill = Mathf.Clamp01(restante / total);
                segundosRestantes = restante;
                color = colorQuesitoCooldown;
                hayQuesito = true;
            }
        }

        if (imagenQuesito != null)
        {
            if (imagenQuesito.gameObject.activeSelf != hayQuesito)
                imagenQuesito.gameObject.SetActive(hayQuesito);

            if (hayQuesito)
            {
                imagenQuesito.fillAmount = fill;
                imagenQuesito.color = color;
            }
        }

        if (textoTiempo != null)
        {
            if (textoTiempo.gameObject.activeSelf != hayQuesito)
                textoTiempo.gameObject.SetActive(hayQuesito);

            if (hayQuesito)
                textoTiempo.text = FormatearTiempo(segundosRestantes);
        }
    }

    private static string FormatearTiempo(float segundos)
    {
        int segundosEnteros = Mathf.CeilToInt(segundos);
        int minutos = segundosEnteros / 60;
        int resto = segundosEnteros % 60;

        if (minutos > 0)
            return $"{minutos}:{resto:00}";

        return $"{resto}s";
    }
}
