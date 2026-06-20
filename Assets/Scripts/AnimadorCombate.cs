using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PrimeTween;

// ─────────────────────────────────────────────────────────────────────────────
// ANIMADOR DE COMBATE  (capa de PRESENTACIÓN pura)
// · Reproduce VISUALMENTE un ResultadoCombate ya calculado por el MotorCombate:
//   recorre sus eventos en orden y, por cada golpe, hace una embestida del
//   atacante y muestra un número de daño flotante sobre el objetivo.
// · NO toca el motor, ni el estado, ni la lógica de arena/mazmorras. Solo LEE el
//   resultado (clases/struct reales del motor) y lo dibuja. Mueve con PrimeTween.
// · Robusto: si faltan referencias serializadas, AVISA por consola y sigue (no peta).
// · Incluye una pelea de prueba aislada (ProbarPelea) con stats FIJOS, sin
//   depender del Dios real, para validar la animación con un botón.
// ─────────────────────────────────────────────────────────────────────────────
[DisallowMultipleComponent]
public class AnimadorCombate : MonoBehaviour
{
    [Header("Combatientes")]
    [Tooltip("RectTransform del héroe (lado A).")]
    [SerializeField] private RectTransform heroeRect;
    [Tooltip("Image del héroe (lado A); se usa para un destello al recibir golpe.")]
    [SerializeField] private Image heroeImagen;
    [Tooltip("RectTransform del monstruo (lado B).")]
    [SerializeField] private RectTransform monstruoRect;
    [Tooltip("Image del monstruo (lado B); se usa para un destello al recibir golpe.")]
    [SerializeField] private Image monstruoImagen;

    [Header("Números de daño")]
    [Tooltip("Contenedor (RectTransform) donde aparecen los números de daño.")]
    [SerializeField] private RectTransform capaNumeros;
    [Tooltip("Prefab OPCIONAL del número de daño (TextMeshProUGUI). Si es null, se crea por código.")]
    [SerializeField] private TextMeshProUGUI prefabNumero;

    [Header("Prueba aislada")]
    [Tooltip("Panel de combate que se activa al lanzar la pelea de prueba (opcional).")]
    [SerializeField] private GameObject panelCombate;
    [Tooltip("Botón que lanza una pelea de prueba con stats fijos.")]
    [SerializeField] private Button botonProbar;
    [Tooltip("Semilla de la pelea de prueba (mismo valor ⇒ misma pelea).")]
    [SerializeField] private int semillaPrueba = 12345;

    // ─── Constantes de TIMING (ajusta aquí el ritmo de TODA la animación) ──────
    private const float RITMO_POR_GOLPE    = 0.35f; // pausa fija entre golpe y golpe
    private const float DURACION_EMBESTIDA = 0.18f; // ida del atacante hacia el objetivo
    private const float DURACION_RETROCESO = 0.18f; // vuelta del atacante a su base
    private const float DURACION_NUMERO    = 0.60f; // tiempo en pantalla del número de daño
    private const float DURACION_DESTELLO  = 0.18f; // destello del objetivo al ser golpeado

    // ─── Constantes de COLOCACIÓN/MOVIMIENTO en píxeles ────────────────────────
    private const float FRACCION_EMBESTIDA = 0.45f; // % del camino hacia el objetivo (0..1)
    private const float SUBIDA_NUMERO      = 60f;   // px que asciende el número al desvanecerse
    private const float OFFSET_NUMERO      = 40f;   // px por encima del objetivo donde nace

    // ─── Constantes de ESTILO del número de daño ───────────────────────────────
    private const float TAMANO_NUMERO_NORMAL  = 36f; // tamaño de fuente normal
    private const float TAMANO_NUMERO_CRITICO = 52f; // tamaño de fuente en crítico (más grande)
    private static readonly Color COLOR_NUMERO_NORMAL  = Color.white;
    private static readonly Color COLOR_NUMERO_CRITICO = new Color(1f, 0.78f, 0.2f); // ámbar
    private static readonly Color COLOR_DESTELLO       = new Color(1f, 0.5f, 0.5f);  // rojizo

    // Se dispara cuando termina de reproducirse la lista COMPLETA de eventos.
    public event System.Action OnReproduccionTerminada;

    // Posiciones base (anchoredPosition) capturadas en Awake para resetear/embestir.
    private Vector2 baseHeroe;
    private Vector2 baseMonstruo;
    // Colores base de las Image, para volver tras el destello.
    private Color colorBaseHeroe = Color.white;
    private Color colorBaseMonstruo = Color.white;

    // GameManager NO es singleton: se busca una vez y SOLO para formatear números.
    private GameManager gameManager;

    // Corrutina de reproducción en curso (para no solapar dos peleas).
    private Coroutine rutinaActual;

    // Esperas cacheadas (evitan generar basura por golpe).
    private WaitForSeconds esperaImpacto;
    private WaitForSeconds esperaRitmo;

    private void Awake()
    {
        // Guardamos la posición base de cada combatiente (si está asignado).
        if (heroeRect != null) baseHeroe = heroeRect.anchoredPosition;
        if (monstruoRect != null) baseMonstruo = monstruoRect.anchoredPosition;

        // Guardamos el color base de cada Image para restaurarlo tras el destello.
        if (heroeImagen != null) colorBaseHeroe = heroeImagen.color;
        if (monstruoImagen != null) colorBaseMonstruo = monstruoImagen.color;

        // Cableamos el botón de prueba por código (no dependemos del inspector).
        if (botonProbar != null) botonProbar.onClick.AddListener(ProbarPelea);

        // Pre-construimos las esperas a partir de las constantes de timing.
        esperaImpacto = new WaitForSeconds(DURACION_EMBESTIDA);
        esperaRitmo = new WaitForSeconds(RITMO_POR_GOLPE);
    }

    private void Start()
    {
        // GameManager no es singleton; lo buscamos una vez (puede no existir).
        gameManager = FindAnyObjectByType<GameManager>();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // API PÚBLICA: reproduce visualmente un resultado ya calculado por el motor.
    // ─────────────────────────────────────────────────────────────────────────
    public void Reproducir(ResultadoCombate resultado)
    {
        if (resultado == null)
        {
            Debug.LogWarning("[AnimadorCombate] Reproducir recibió un resultado null; no hay nada que animar.");
            return;
        }

        // Si había una reproducción en curso, la cortamos para no solapar.
        if (rutinaActual != null) StopCoroutine(rutinaActual);

        // Antes de empezar, SIEMPRE arrancamos desde las posiciones base.
        ResetearPosiciones();

        rutinaActual = StartCoroutine(RutinaReproducir(resultado));
    }

    // Devuelve a héroe y monstruo a su anchoredPosition base y detiene sus tweens.
    private void ResetearPosiciones()
    {
        if (heroeRect != null)
        {
            Tween.StopAll(heroeRect);
            heroeRect.anchoredPosition = baseHeroe;
        }
        if (monstruoRect != null)
        {
            Tween.StopAll(monstruoRect);
            monstruoRect.anchoredPosition = baseMonstruo;
        }
    }

    // ─── Corrutina que recorre los eventos EN ORDEN y los anima uno a uno ──────
    private IEnumerator RutinaReproducir(ResultadoCombate resultado)
    {
        // Aviso ÚNICO (no spam) si faltan referencias clave; aun así seguimos.
        bool hayCapa = capaNumeros != null;
        if (heroeRect == null || monstruoRect == null || !hayCapa)
        {
            Debug.LogWarning("[AnimadorCombate] Faltan referencias: " +
                (heroeRect == null ? "heroeRect " : "") +
                (monstruoRect == null ? "monstruoRect " : "") +
                (!hayCapa ? "capaNumeros " : "") +
                "→ se anima lo posible sin reventar.");
        }

        for (int i = 0; i < resultado.eventos.Count; i++)
        {
            EventoCombate evento = resultado.eventos[i];

            // Atacante y objetivo según el lado que pega (A = héroe, B = monstruo).
            bool atacaHeroe = evento.atacante == LadoCombate.A;
            RectTransform atacanteRect = atacaHeroe ? heroeRect : monstruoRect;
            RectTransform objetivoRect = atacaHeroe ? monstruoRect : heroeRect;
            Vector2 baseAtacante = atacaHeroe ? baseHeroe : baseMonstruo;
            Vector2 baseObjetivo = atacaHeroe ? baseMonstruo : baseHeroe;
            Image objetivoImagen = atacaHeroe ? monstruoImagen : heroeImagen;
            Color colorBaseObjetivo = atacaHeroe ? colorBaseMonstruo : colorBaseHeroe;

            // Embestida del atacante hacia el objetivo (no bloquea la corrutina).
            Embestir(atacanteRect, baseAtacante, baseObjetivo);

            // Esperamos a que la "ida" llegue al objetivo: ese es el IMPACTO.
            yield return esperaImpacto;

            // En el impacto: destello del objetivo + número de daño flotante.
            Destellar(objetivoImagen, colorBaseObjetivo);
            if (hayCapa) MostrarNumeroDano(objetivoRect, baseObjetivo, evento);

            // Ritmo FIJO entre golpes (la vuelta del atacante ocurre en paralelo).
            yield return esperaRitmo;
        }

        rutinaActual = null;
        OnReproduccionTerminada?.Invoke();
    }

    // ─── Embestida: el atacante va hacia el objetivo y vuelve a su base ────────
    private void Embestir(RectTransform atacanteRect, Vector2 baseAtacante, Vector2 baseObjetivo)
    {
        if (atacanteRect == null) return; // robustez: sin rect no hay embestida

        // Punto de destino: una fracción del camino hacia el objetivo.
        Vector2 destino = Vector2.LerpUnclamped(baseAtacante, baseObjetivo, FRACCION_EMBESTIDA);

        // Partimos SIEMPRE desde la base (cancela cualquier embestida previa).
        Tween.StopAll(atacanteRect);
        atacanteRect.anchoredPosition = baseAtacante;

        // Ida rápida hacia el objetivo y vuelta suave a la base (PrimeTween).
        Sequence.Create()
            .Chain(Tween.UIAnchoredPosition(atacanteRect, destino, DURACION_EMBESTIDA, Ease.OutQuad))
            .Chain(Tween.UIAnchoredPosition(atacanteRect, baseAtacante, DURACION_RETROCESO, Ease.InOutQuad));
    }

    // ─── Destello del objetivo al recibir el golpe (uso de la Image) ───────────
    private void Destellar(Image objetivoImagen, Color colorBase)
    {
        if (objetivoImagen == null) return; // robustez: sin Image, sin destello

        Tween.StopAll(objetivoImagen);
        objetivoImagen.color = COLOR_DESTELLO;
        Tween.Color(objetivoImagen, colorBase, DURACION_DESTELLO, Ease.OutQuad);
    }

    // ─── Número de daño flotante sobre el objetivo ─────────────────────────────
    private void MostrarNumeroDano(RectTransform objetivoRect, Vector2 baseObjetivo, EventoCombate evento)
    {
        TextMeshProUGUI numero = CrearNumero();
        if (numero == null) return; // CrearNumero ya avisó

        // Texto del daño, formateado con GameManager si está disponible.
        numero.text = FormatearDano(evento.dano);

        // Estilo según crítico: más grande y de otro color.
        numero.fontSize = evento.critico ? TAMANO_NUMERO_CRITICO : TAMANO_NUMERO_NORMAL;
        numero.color = evento.critico ? COLOR_NUMERO_CRITICO : COLOR_NUMERO_NORMAL;

        // Posición inicial: sobre el objetivo (si existe el rect) o su base.
        RectTransform numRect = numero.rectTransform;
        ColocarSobreObjetivo(numRect, objetivoRect, baseObjetivo);

        Vector2 inicio = numRect.anchoredPosition;
        Vector2 fin = inicio + Vector2.up * SUBIDA_NUMERO;

        // Sube unos píxeles y se desvanece; al terminar se DESTRUYE.
        Tween.UIAnchoredPosition(numRect, fin, DURACION_NUMERO, Ease.OutCubic);
        Tween.Alpha(numero, 0f, DURACION_NUMERO, Ease.InQuad)
             .OnComplete(() => { if (numero != null) Destroy(numero.gameObject); });
    }

    // Crea (o instancia) un número de daño bajo capaNumeros y lo deja a alfa 1.
    private TextMeshProUGUI CrearNumero()
    {
        TextMeshProUGUI numero;
        if (prefabNumero != null)
        {
            numero = Instantiate(prefabNumero, capaNumeros);
        }
        else
        {
            // Sin prefab: lo construimos por código (usa la fuente TMP por defecto).
            GameObject go = new GameObject("NumeroDano", typeof(RectTransform));
            go.transform.SetParent(capaNumeros, false);
            numero = go.AddComponent<TextMeshProUGUI>();
            numero.alignment = TextAlignmentOptions.Center;
            numero.raycastTarget = false;
            numero.rectTransform.sizeDelta = new Vector2(200f, 60f);
        }

        // Aseguramos alfa visible al nacer (el prefab podría venir semitransparente).
        Color c = numero.color;
        c.a = 1f;
        numero.color = c;
        return numero;
    }

    // Coloca el número sobre el objetivo, con un pequeño offset hacia arriba.
    private void ColocarSobreObjetivo(RectTransform numRect, RectTransform objetivoRect, Vector2 baseObjetivo)
    {
        if (objetivoRect != null)
        {
            // Mismo punto en MUNDO que el objetivo y luego lo subimos un poco.
            numRect.position = objetivoRect.position;
            numRect.anchoredPosition += Vector2.up * OFFSET_NUMERO;
        }
        else
        {
            // Sin rect del objetivo: usamos su anchoredPosition base como aproximación.
            numRect.anchoredPosition = baseObjetivo + Vector2.up * OFFSET_NUMERO;
        }
    }

    // Daño formateado con GameManager.FormatearNumero si existe; si no, formato simple.
    private string FormatearDano(double dano)
    {
        return gameManager != null ? gameManager.FormatearNumero(dano) : dano.ToString("0.##");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // PRUEBA AISLADA: arma dos combatientes de stats FIJOS (sin el Dios real),
    // simula la pelea con una semilla, activa el panel y reproduce la animación.
    // ─────────────────────────────────────────────────────────────────────────
    [ContextMenu("Probar pelea")]
    public void ProbarPelea()
    {
        // Combatientes de ejemplo (valores fijos, independientes del estado real).
        StatsCombate heroe = new StatsCombate(
            ataque: 50, vida: 600, defensa: 15,
            probCritico: 0.25, danoCritico: 0.6, velocidadAtaque: 1.3);
        StatsCombate monstruo = new StatsCombate(
            ataque: 40, vida: 700, defensa: 20,
            probCritico: 0.10, danoCritico: 0.5, velocidadAtaque: 1.0);

        // Simulación determinista (la animación solo LEE este resultado).
        ResultadoCombate resultado = MotorCombate.Simular(heroe, monstruo, semillaPrueba);

        // Activamos el panel de combate (si está asignado) antes de reproducir.
        if (panelCombate != null) panelCombate.SetActive(true);

        Reproducir(resultado);
    }
}
