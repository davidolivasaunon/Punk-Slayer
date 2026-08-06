using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Botón circular compacto para usar una habilidad activa desde el HUD de combate
/// (los 6 botones a la derecha del enemigo).
///
/// Estructura esperada (la monta Tools/Idle/Cablear marcos de habilidad):
///   BotonHabilidadN (Button + este script, sin máscara)
///   ├── Marco            ← anillo neón exterior, SIN recortar, tintado por estado
///   ├── ContenedorIcono  ← círculo con Mask: recorta la imagen y el quesito
///   │   ├── ImagenIcono  ← arte de la habilidad, en círculo dentro del marco
///   │   └── Quesito      ← sombra radial SOLO durante el cooldown
///   ├── Tiempo           ← contador (activa y cooldown)
///   └── Candado          ← solo mientras está bloqueada
///
/// Reparto de la comunicación visual:
///   - Marco:   su color indica el estado (bloqueada / disponible / activa / cooldown).
///   - Icono:   iluminado siempre salvo bloqueada (oscuro). En cooldown NO se oscurece.
///   - Quesito: SOLO en cooldown — sombra bien opaca que se vacía revelando el icono
///              a color normal (ese contraste es lo que hace legible el progreso).
///              Cuando la habilidad está ACTIVA no hay quesito: lo dicen el contador
///              y el color del marco.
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
    [Tooltip("Imagen con el arte de la habilidad (dentro del contenedor circular con máscara).")]
    public Image imagenIcono;

    [Tooltip("Imagen del 'quesito'. Debe estar en modo Image Type = Filled, Fill Method = Radial 360. Solo se ve durante el cooldown.")]
    public Image imagenQuesito;

    [Tooltip("Anillo neón exterior. Se tinta según el estado (bloqueada/disponible/activa/cooldown).")]
    public Image imagenMarco;

    [Tooltip("Opcional: candado que solo se ve mientras la habilidad está BLOQUEADA.")]
    public GameObject candado;

    [Tooltip("Opcional: texto con los segundos restantes (efecto activo o cooldown).")]
    public TextMeshProUGUI textoTiempo;

    [Header("Colores del icono")]
    [Tooltip("Tinte del icono en cualquier estado desbloqueado. En cooldown el icono NO se oscurece: lo tapa el quesito, y lo que este va revelando se ve a color normal.")]
    public Color tinteIluminado = Color.white;
    [Tooltip("Tinte del icono cuando está BLOQUEADA.")]
    public Color tinteOscuro = new Color(0.35f, 0.35f, 0.35f, 1f);

    [Header("Colores del marco")]
    [Tooltip("Tintes multiplicativos sobre el sprite (que ya es morado): 'blanco' = su morado neón natural, los grises lo van apagando. Retócalos libremente desde el Inspector.")]
    public Color colorMarcoBloqueada = new Color(0.32f, 0.32f, 0.35f, 1f);      // mismo apagado que cooldown; manda el candado
    public Color colorMarcoDisponible = new Color(0.62f, 0.62f, 0.68f, 1f);     // "metálico": lavanda apagado
    public Color colorMarcoActiva = Color.white;                                // morado neón a tope
    public Color colorMarcoCooldown = new Color(0.32f, 0.32f, 0.35f, 1f);       // apagado de verdad

    [Header("Quesito")]
    [Tooltip("Color de la sombra radial durante el cooldown. Bien opaca: el contraste con el icono a color normal es lo que hace legible el progreso.")]
    public Color colorQuesito = new Color(0f, 0f, 0f, 0.93f);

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
    private bool enCooldown;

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

        // Refresco inmediato para que el cambio de estado se vea al instante.
        RefrescarEstado();
        ActualizarTiempos();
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

        // Quesito y contador se actualizan cada frame para que se muevan suaves.
        if (desbloqueada)
            ActualizarTiempos();
    }

    /// <summary>
    /// Recalcula los flags lógicos y aplica icono / marco / candado / interactividad.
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
        enCooldown = desbloqueada && !efectoActivo && manager.ObtenerCooldownRestante(tipoHabilidad) > 0f;

        // Icono: oscuro solo si está bloqueada. En cooldown se queda a color normal —
        // el oscurecimiento lo pone el quesito, y así lo que este revela al vaciarse
        // contrasta y el progreso se lee de un vistazo.
        if (imagenIcono != null)
        {
            Sprite icono = manager.ObtenerIcono(tipoHabilidad);
            if (icono != null)
                imagenIcono.sprite = icono;

            imagenIcono.color = desbloqueada ? tinteIluminado : tinteOscuro;
        }

        // Marco: su color es quien comunica el estado.
        // Prioridad: bloqueada > activa > cooldown > disponible.
        if (imagenMarco != null)
        {
            if (!desbloqueada)
                imagenMarco.color = colorMarcoBloqueada;
            else if (efectoActivo)
                imagenMarco.color = colorMarcoActiva;
            else if (enCooldown)
                imagenMarco.color = colorMarcoCooldown;
            else
                imagenMarco.color = colorMarcoDisponible;
        }

        // Candado: solo mientras está bloqueada.
        if (candado != null)
            candado.SetActive(!desbloqueada);

        // Si está bloqueada, ni quesito ni contador.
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
    /// Ajusta cada frame el quesito (solo cooldown) y el contador (activa o cooldown).
    /// </summary>
    private void ActualizarTiempos()
    {
        if (imagenQuesito == null && textoTiempo == null)
            return;

        float segundosRestantes = 0f;
        bool hayContador = false;
        bool hayQuesito = false;
        float fill = 0f;

        if (efectoActivo)
        {
            // ACTIVA: solo contador. El estado lo canta el color del marco.
            float restante = manager.ObtenerEfectoRestante(tipoHabilidad);
            if (restante > 0f)
            {
                segundosRestantes = restante;
                hayContador = true;
            }
        }
        else
        {
            // COOLDOWN: sombra radial que se vacía + contador.
            float restante = manager.ObtenerCooldownRestante(tipoHabilidad);
            float total = manager.ObtenerCooldownTotal(tipoHabilidad);

            if (restante > 0f && total > 0f)
            {
                fill = Mathf.Clamp01(restante / total);
                segundosRestantes = restante;
                hayContador = true;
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
                imagenQuesito.color = colorQuesito;
            }
        }

        if (textoTiempo != null)
        {
            if (textoTiempo.gameObject.activeSelf != hayContador)
                textoTiempo.gameObject.SetActive(hayContador);

            if (hayContador)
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
