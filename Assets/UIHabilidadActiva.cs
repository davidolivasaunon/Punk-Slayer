using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIHabilidadActiva : MonoBehaviour
{
    private enum EstadoVisual { Lista, NoLista }

    [Header("Configuración")]
    public TipoHabilidadActiva tipoHabilidad = TipoHabilidadActiva.LluviaDeGolpes;

    [Header("Referencias UI")]
    public TextMeshProUGUI textoNombre;
    public TextMeshProUGUI textoDescripcion;
    public TextMeshProUGUI textoEstado;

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

    [Header("Tinte del marco (opcional)")]
    [Tooltip("Si está desactivado, el sprite del marco se muestra tal cual, sin recolorear.")]
    public bool tintarMarco = false;
    public Color tinteLista = Color.white;
    public Color tinteNoLista = new Color(0.7f, 0.7f, 0.7f, 1f);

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

        if (textoDescripcion != null)
            textoDescripcion.text = manager.ObtenerDescripcion(tipoHabilidad);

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

        // 4. Estado visual: lista (brillante) o no lista (atenuada).
        AplicarEstadoVisual(puedeUsarse ? EstadoVisual.Lista : EstadoVisual.NoLista);
    }

    private void AplicarEstadoVisual(EstadoVisual estado)
    {
        if (grupoVisual != null)
            grupoVisual.alpha = (estado == EstadoVisual.Lista) ? alphaLista : alphaNoLista;

        if (brilloLista != null)
            brilloLista.SetActive(estado == EstadoVisual.Lista);

        if (tintarMarco && imagenFondo != null)
            imagenFondo.color = (estado == EstadoVisual.Lista) ? tinteLista : tinteNoLista;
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
