using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIHabilidadActiva : MonoBehaviour
{

    [Header("Configuración")]
    public TipoHabilidadActiva tipoHabilidad = TipoHabilidadActiva.LluviaDeGolpes;

    [Header("Referencias UI")]
    public TextMeshProUGUI textoNombre;
    public TextMeshProUGUI textoDescripcion;
    public TextMeshProUGUI textoEstado;
    public TextMeshProUGUI textoStatDuracion;
    public TextMeshProUGUI textoStatCooldown;

    public Button botonUsar;
    public TextMeshProUGUI textoBotonUsar;

    public Image imagenFondo;   // El marco / fondo de la tarjeta.
    public Image imagenIcono;

    [Header("Estado visual (todo opcional)")]
    [Tooltip("Atenúa la tarjeta cuando la habilidad NO está lista. Añade un CanvasGroup a la raíz y arrástralo aquí.")]
    public CanvasGroup grupoVisual;
    [Tooltip("Brillo/borde que solo se ve cuando la habilidad está LISTA para usar.")]
    public GameObject brilloLista;

    [Range(0f, 1f)] public float alphaLista = 1f;
    [Range(0f, 1f)] public float alphaNoLista = 0.6f;

    [Header("Tinte del marco por estado (fallback si no hay sprites)")]
    public bool tintarMarco = true;
    public Color tinteDisponible = new Color(0.78f, 0.59f, 0.24f, 1f);  // dorado
    public Color tinteCooldown = new Color(0.23f, 0.16f, 0.23f, 1f);    // gris/morado apagado
    public Color tinteActiva = new Color(0.36f, 0.79f, 0.65f, 1f);      // verde esmeralda

    [Header("Sprites del marco por estado (si se asignan, sustituyen al tinte)")]
    public Sprite spriteMarcoDisponible;   // lista para usar
    public Sprite spriteMarcoCooldown;     // recargando
    public Sprite spriteMarcoActiva;       // efecto en curso

    [Header("Sprites del botón")]
    public Sprite spriteBotonActivo;
    public Sprite spriteBotonApagado;
    public Sprite spriteBotonEnEfecto;   // morado (activa)

    [Header("Aparición")]
    [Tooltip("Anima un pequeño 'pop' cuando la habilidad se desbloquea DURANTE la partida.")]
    public bool animarAparicion = true;
    [SerializeField] private float duracionAparicion = 0.25f;
    [SerializeField] private float escalaInicialAparicion = 0.7f;

    private ActiveSkillManager manager;
    private bool desbloqueadaPrevia = false;
    private float tiempoInicio;

    private void Awake()
    {
        tiempoInicio = Time.unscaledTime;

        if (botonUsar == null)
            botonUsar = GetComponentInChildren<Button>();
    }

    private void Start()
    {
        if (manager == null)
        {
            ActiveSkillManager managerEncontrado = FindAnyObjectByType<ActiveSkillManager>();

            if (managerEncontrado != null)
                Configurar(managerEncontrado);
        }
    }

    public void Configurar(ActiveSkillManager nuevoManager)
    {
        manager = nuevoManager;

        if (botonUsar != null)
        {
            botonUsar.onClick.RemoveAllListeners();
            botonUsar.onClick.AddListener(() => manager.UsarHabilidad(tipoHabilidad));
        }

        Actualizar();
    }

    public void Actualizar()
    {
        if (manager == null)
            return;

        // 1. ¿Está desbloqueada? Eso decide si la tarjeta se ve o no.
        bool desbloqueada = manager.EstaDesbloqueada(tipoHabilidad);

        // Detectamos el momento exacto del desbloqueo para animar la aparición.
        // El filtro de "> 1f" evita que las ya compradas hagan 'pop' al cargar la partida.
        bool acabaDeDesbloquearse =
            desbloqueada &&
            !desbloqueadaPrevia &&
            animarAparicion &&
            (Time.unscaledTime - tiempoInicio) > 1f;

        if (gameObject.activeSelf != desbloqueada)
            gameObject.SetActive(desbloqueada);

        desbloqueadaPrevia = desbloqueada;

        // Tarjeta oculta: no hace falta actualizar nada más.
        if (!desbloqueada)
            return;

        if (acabaDeDesbloquearse)
            AnimarAparicion();

        // 2. Rellenar textos.
        if (textoNombre != null)
            textoNombre.text = manager.ObtenerNombre(tipoHabilidad);
        
        if (imagenIcono != null)
        {
            Sprite icono = manager.ObtenerIcono(tipoHabilidad);
            if (icono != null)
                imagenIcono.sprite = icono;
        }

        if (textoDescripcion != null)
            textoDescripcion.text = manager.ObtenerDescripcion(tipoHabilidad);

        // Stats fijos: duración del efecto y cooldown total
        if (textoStatDuracion != null)
        {
            float duracion = manager.ObtenerEfectoTotal(tipoHabilidad);
            textoStatDuracion.text = duracion > 0f ? $"DUR\n{duracion:0}s" : "DUR\n—";
        }

        if (textoStatCooldown != null)
        {
            float cdTotal = manager.ObtenerCooldownTotal(tipoHabilidad);
            textoStatCooldown.text = cdTotal > 0f ? $"CD\n{cdTotal:0}s" : "CD\n—";
        }

        if (textoEstado != null)
        {
            string estado = manager.ObtenerEstado(tipoHabilidad);
            textoEstado.text = estado;
            textoEstado.gameObject.SetActive(!string.IsNullOrWhiteSpace(estado));
        }

        // 3. Botón.
        bool puedeUsarse = manager.PuedeUsarHabilidad(tipoHabilidad);

        if (botonUsar != null)
            botonUsar.interactable = puedeUsarse;

        if (textoBotonUsar != null)
            textoBotonUsar.text = manager.ObtenerTextoBoton(tipoHabilidad);

        // 4. Estado visual según los 3 estados
        bool efectoActivo = manager.EstaEfectoActivo(tipoHabilidad);
        AplicarEstadoVisual(puedeUsarse, efectoActivo);
    }

    private void AplicarEstadoVisual(bool puedeUsarse, bool efectoActivo)
    {
        // Determinar el estado: activa > disponible > cooldown
        Color color;
        float alpha;
        bool mostrarBrillo;
        Sprite spriteMarco;

        if (efectoActivo)
        {
            color = tinteActiva;
            alpha = alphaLista;
            mostrarBrillo = true;
            spriteMarco = spriteMarcoActiva;
        }
        else if (puedeUsarse)
        {
            color = tinteDisponible;
            alpha = alphaLista;
            mostrarBrillo = true;
            spriteMarco = spriteMarcoDisponible;
        }
        else
        {
            color = tinteCooldown;
            alpha = alphaNoLista;
            mostrarBrillo = false;
            spriteMarco = spriteMarcoCooldown;
        }

        if (grupoVisual != null)
            grupoVisual.alpha = alpha;

        if (brilloLista != null)
            brilloLista.SetActive(mostrarBrillo);

        // Marco: si hay sprite para el estado, manda el sprite (sin teñir);
        // si no, caemos al tinte por color como antes.
        if (imagenFondo != null)
        {
            if (spriteMarco != null)
            {
                imagenFondo.sprite = spriteMarco;
                imagenFondo.color = Color.white;
            }
            else if (tintarMarco)
            {
                imagenFondo.color = color;
            }
        }
        
        if (botonUsar != null)
        {
            Image imgBoton = botonUsar.GetComponent<Image>();
            if (imgBoton != null)
            {
                if (efectoActivo && spriteBotonEnEfecto != null)
                    imgBoton.sprite = spriteBotonEnEfecto;        // morado: activa
                else if (puedeUsarse && spriteBotonActivo != null)
                    imgBoton.sprite = spriteBotonActivo;          // dorado: disponible
                else if (spriteBotonApagado != null)
                    imgBoton.sprite = spriteBotonApagado;         // oscuro: cooldown
            }
        }
    }

    private void AnimarAparicion()
    {
        // Evita el error de iniciar corrutinas en objetos inactivos
        // (p. ej. si se desbloquea mientras estás en otra pestaña).
        if (!gameObject.activeInHierarchy)
            return;

        StopAllCoroutines();
        StartCoroutine(RutinaAparicion());
    }

    private IEnumerator RutinaAparicion()
    {
        float t = 0f;
        Vector3 escalaFinal = Vector3.one;

        while (t < duracionAparicion)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duracionAparicion);
            float factor = Mathf.LerpUnclamped(escalaInicialAparicion, 1f, EaseOutBack(p));
            transform.localScale = escalaFinal * factor;
            yield return null;
        }

        transform.localScale = escalaFinal;
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}