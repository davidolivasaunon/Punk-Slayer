using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PrimeTween;

// ─────────────────────────────────────────────────────────────────────────────
// ANIMADOR DE COMBATE  (capa de PRESENTACIÓN pura)
// · Reproduce VISUALMENTE un ResultadoCombate ya calculado por el MotorCombate:
//   recorre sus eventos en orden y, por cada golpe, anima al atacante y al
//   objetivo y muestra un número de daño flotante.
// · "Game-feel" sobre imagen ÚNICA (sin frames nuevos), todo con PrimeTween:
//     atacante → anticipación + embestida con estiramiento e inclinación +
//                hit-stop (congela el contacto) + retroceso elástico.
//     objetivo → destello + retroceso (knockback) + aplastado (squash); y si el
//                golpe lo mata, desplome con desvanecido.
// · NO toca el motor, ni el estado, ni la lógica de arena/mazmorras. Solo LEE el
//   resultado (clases/struct reales del motor) y lo dibuja.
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
    [Tooltip("Image del héroe (lado A); se usa para el destello y el desvanecido de muerte.")]
    [SerializeField] private Image heroeImagen;
    [Tooltip("RectTransform del monstruo (lado B).")]
    [SerializeField] private RectTransform monstruoRect;
    [Tooltip("Image del monstruo (lado B); se usa para el destello y el desvanecido de muerte.")]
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

    // ═══════════════════════════════════════════════════════════════════════════
    // CONSTANTES DE TIMING / FEEL  (toca aquí para ajustar TODA la animación)
    // ═══════════════════════════════════════════════════════════════════════════

    // ─── Ritmo general ─────────────────────────────────────────────────────────
    private const float RITMO_POR_GOLPE = 0.35f; // pausa fija entre golpe y golpe

    // ─── Embestida del ATACANTE (fases del lunge) ──────────────────────────────
    // ANTICIPACION + EMBESTIDA ≈ 0.18 s de "ida" hasta el impacto.
    private const float DURACION_ANTICIPACION = 0.06f; // se agacha/retrocede antes de saltar
    private const float DURACION_EMBESTIDA    = 0.12f; // salto hacia el objetivo (impacto al final)
    private const float DURACION_HITSTOP      = 0.05f; // congela el contacto un instante (peso)
    private const float DURACION_RETROCESO    = 0.18f; // vuelve a su base con asentamiento elástico
    private const float FRACCION_EMBESTIDA    = 0.45f; // % del camino hacia el objetivo (0..1)
    private const float ANTICIPACION_PX       = 18f;   // px que retrocede en la anticipación
    private const float LEAN_GRADOS           = 8f;    // inclinación (skew) hacia el objetivo
    private static readonly Vector2 ESCALA_ANTICIPA  = new Vector2(0.96f, 1.06f); // agachado previo
    private static readonly Vector2 ESCALA_EMBESTIDA = new Vector2(1.10f, 0.92f); // estirado al embestir

    // ─── Reacción del OBJETIVO golpeado ────────────────────────────────────────
    private const float RETROCESO_PX           = 16f;   // px de knockback al recibir
    private const float DURACION_RECOIL_IDA    = 0.07f; // sale despedido
    private const float DURACION_RECOIL_VUELTA = 0.18f; // vuelve a su sitio
    private static readonly Vector2 ESCALA_SQUASH = new Vector2(1.14f, 0.84f); // aplastado al recibir

    // ─── Muerte del OBJETIVO (último golpe) ────────────────────────────────────
    private const float DURACION_MUERTE = 0.45f; // desplome + desvanecido
    private const float ESCALA_MUERTE   = 0.55f; // se encoge al morir (multiplicador)
    private const float GIRO_MUERTE     = 80f;   // grados que se desploma

    // ─── Destello del objetivo al ser golpeado ─────────────────────────────────
    private const float DURACION_DESTELLO = 0.18f;

    // ─── Número de daño flotante ───────────────────────────────────────────────
    private const float DURACION_NUMERO = 0.60f; // tiempo en pantalla del número
    private const float SUBIDA_NUMERO   = 60f;   // px que asciende al desvanecerse
    private const float OFFSET_NUMERO   = 40f;   // px por encima del objetivo donde nace
    private const float TAMANO_NUMERO_NORMAL  = 36f; // tamaño de fuente normal
    private const float TAMANO_NUMERO_CRITICO = 52f; // tamaño de fuente en crítico (más grande)
    private static readonly Color COLOR_NUMERO_NORMAL  = Color.white;
    private static readonly Color COLOR_NUMERO_CRITICO = new Color(1f, 0.78f, 0.2f); // ámbar
    private static readonly Color COLOR_DESTELLO       = new Color(1f, 0.5f, 0.5f);  // rojizo

    // Se dispara cuando termina de reproducirse la lista COMPLETA de eventos.
    public event System.Action OnReproduccionTerminada;

    // ─── Estado base capturado en Awake (para resetear y para animar) ──────────
    private Vector2 baseHeroe;
    private Vector2 baseMonstruo;
    private Vector3 baseEscalaHeroe = Vector3.one;
    private Vector3 baseEscalaMonstruo = Vector3.one;
    private Quaternion baseRotHeroe = Quaternion.identity;
    private Quaternion baseRotMonstruo = Quaternion.identity;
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
        // Guardamos posición, escala y rotación base de cada combatiente.
        if (heroeRect != null)
        {
            baseHeroe = heroeRect.anchoredPosition;
            baseEscalaHeroe = heroeRect.localScale;
            baseRotHeroe = heroeRect.localRotation;
        }
        if (monstruoRect != null)
        {
            baseMonstruo = monstruoRect.anchoredPosition;
            baseEscalaMonstruo = monstruoRect.localScale;
            baseRotMonstruo = monstruoRect.localRotation;
        }

        // Guardamos el color base de cada Image para restaurarlo tras destello/muerte.
        if (heroeImagen != null) colorBaseHeroe = heroeImagen.color;
        if (monstruoImagen != null) colorBaseMonstruo = monstruoImagen.color;

        // Cableamos el botón de prueba por código (no dependemos del inspector).
        if (botonProbar != null) botonProbar.onClick.AddListener(ProbarPelea);

        // Pre-construimos las esperas a partir de las constantes de timing.
        // El impacto cae al terminar la "ida" (anticipación + embestida).
        esperaImpacto = new WaitForSeconds(DURACION_ANTICIPACION + DURACION_EMBESTIDA);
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

        // Antes de empezar, SIEMPRE volvemos al estado base.
        ResetearEstado();

        rutinaActual = StartCoroutine(RutinaReproducir(resultado));
    }

    // Devuelve a héroe y monstruo a su estado base (pos/escala/rotación/color) y
    // detiene cualquier tween en curso sobre ellos.
    private void ResetearEstado()
    {
        ResetearCombatiente(heroeRect, heroeImagen, baseHeroe, baseEscalaHeroe, baseRotHeroe, colorBaseHeroe);
        ResetearCombatiente(monstruoRect, monstruoImagen, baseMonstruo, baseEscalaMonstruo, baseRotMonstruo, colorBaseMonstruo);
    }

    private void ResetearCombatiente(RectTransform rect, Image img, Vector2 basePos,
                                     Vector3 baseEscala, Quaternion baseRot, Color baseColor)
    {
        if (rect != null)
        {
            Tween.StopAll(rect);
            rect.anchoredPosition = basePos;
            rect.localScale = baseEscala;
            rect.localRotation = baseRot;
        }
        if (img != null)
        {
            Tween.StopAll(img);
            img.color = baseColor; // restaura color y alfa (p. ej. tras una muerte)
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
            Vector3 baseEscalaAtacante = atacaHeroe ? baseEscalaHeroe : baseEscalaMonstruo;
            Vector3 baseEscalaObjetivo = atacaHeroe ? baseEscalaMonstruo : baseEscalaHeroe;
            Quaternion baseRotAtacante = atacaHeroe ? baseRotHeroe : baseRotMonstruo;
            Image objetivoImagen = atacaHeroe ? monstruoImagen : heroeImagen;
            Color colorBaseObjetivo = atacaHeroe ? colorBaseMonstruo : colorBaseHeroe;

            // Embestida del atacante (no bloquea la corrutina).
            Embestir(atacanteRect, baseAtacante, baseObjetivo, baseEscalaAtacante, baseRotAtacante);

            // Esperamos a que la "ida" llegue al objetivo: ese es el IMPACTO.
            yield return esperaImpacto;

            // En el impacto: número de daño + reacción (o muerte) del objetivo.
            if (hayCapa) MostrarNumeroDano(objetivoRect, baseObjetivo, evento);

            if (evento.muerte)
            {
                // El golpe lo mata: desplome con desvanecido (no hay destello/recoil).
                AnimarMuerte(objetivoRect, objetivoImagen, baseAtacante, baseObjetivo, baseEscalaObjetivo);
            }
            else
            {
                Destellar(objetivoImagen, colorBaseObjetivo);
                Reaccionar(objetivoRect, baseAtacante, baseObjetivo, baseEscalaObjetivo);
            }

            // Ritmo FIJO entre golpes (la vuelta del atacante ocurre en paralelo).
            yield return esperaRitmo;
        }

        rutinaActual = null;
        OnReproduccionTerminada?.Invoke();
    }

    // ─── Embestida del atacante: anticipación → salto → hit-stop → retroceso ───
    private void Embestir(RectTransform rect, Vector2 basePos, Vector2 objetivoPos,
                          Vector3 baseEscala, Quaternion baseRot)
    {
        if (rect == null) return; // robustez: sin rect no hay embestida

        // Partimos SIEMPRE desde el estado base (cancela cualquier embestida previa).
        Tween.StopAll(rect);
        rect.anchoredPosition = basePos;
        rect.localScale = baseEscala;
        rect.localRotation = baseRot;

        // Dirección hacia el objetivo (para retroceder en la anticipación y saltar).
        Vector2 dir = objetivoPos - basePos;
        if (dir.sqrMagnitude > 0.0001f) dir.Normalize();
        Vector2 anticipaPos = basePos - dir * ANTICIPACION_PX;
        Vector2 destino = Vector2.LerpUnclamped(basePos, objetivoPos, FRACCION_EMBESTIDA);

        // Inclinación: el atacante "se lanza" inclinándose hacia el objetivo.
        float dx = objetivoPos.x - basePos.x;
        float leanZ = Mathf.Approximately(dx, 0f) ? 0f : -LEAN_GRADOS * Mathf.Sign(dx);
        Quaternion rotLean = baseRot * Quaternion.Euler(0f, 0f, leanZ);

        Sequence.Create()
            // Anticipación: se agacha y retrocede un pelín.
            .Chain(Tween.UIAnchoredPosition(rect, anticipaPos, DURACION_ANTICIPACION, Ease.OutQuad))
            .Group(Tween.Scale(rect, Escalar(baseEscala, ESCALA_ANTICIPA), DURACION_ANTICIPACION, Ease.OutQuad))
            // Embestida: salto hacia el objetivo, estirándose e inclinándose.
            .Chain(Tween.UIAnchoredPosition(rect, destino, DURACION_EMBESTIDA, Ease.OutQuad))
            .Group(Tween.Scale(rect, Escalar(baseEscala, ESCALA_EMBESTIDA), DURACION_EMBESTIDA, Ease.OutQuad))
            .Group(Tween.LocalRotation(rect, rotLean, DURACION_EMBESTIDA, Ease.OutQuad))
            // Hit-stop: congela el contacto un instante para darle peso.
            .ChainDelay(DURACION_HITSTOP)
            // Retroceso: vuelve a su base con un asentamiento elástico.
            .Chain(Tween.UIAnchoredPosition(rect, basePos, DURACION_RETROCESO, Ease.OutBack))
            .Group(Tween.Scale(rect, baseEscala, DURACION_RETROCESO, Ease.OutQuad))
            .Group(Tween.LocalRotation(rect, baseRot, DURACION_RETROCESO, Ease.OutQuad));
    }

    // ─── Reacción del objetivo: knockback + aplastado, y vuelta elástica ───────
    private void Reaccionar(RectTransform rect, Vector2 atacantePos, Vector2 basePos, Vector3 baseEscala)
    {
        if (rect == null) return; // robustez

        // Partimos de un estado conocido (el objetivo está quieto en su base).
        Tween.StopAll(rect);
        rect.anchoredPosition = basePos;
        rect.localScale = baseEscala;

        // Sale despedido en la dirección atacante → objetivo.
        Vector2 dir = basePos - atacantePos;
        if (dir.sqrMagnitude > 0.0001f) dir.Normalize();
        Vector2 recoilPos = basePos + dir * RETROCESO_PX;

        Sequence.Create()
            .Chain(Tween.UIAnchoredPosition(rect, recoilPos, DURACION_RECOIL_IDA, Ease.OutQuad))
            .Group(Tween.Scale(rect, Escalar(baseEscala, ESCALA_SQUASH), DURACION_RECOIL_IDA, Ease.OutQuad))
            .Chain(Tween.UIAnchoredPosition(rect, basePos, DURACION_RECOIL_VUELTA, Ease.OutBack))
            .Group(Tween.Scale(rect, baseEscala, DURACION_RECOIL_VUELTA, Ease.OutQuad));
    }

    // ─── Muerte del objetivo: se encoge, se desploma y se desvanece ────────────
    private void AnimarMuerte(RectTransform rect, Image img, Vector2 atacantePos,
                              Vector2 basePos, Vector3 baseEscala)
    {
        if (rect != null)
        {
            // Partimos de un estado conocido antes del desplome.
            Tween.StopAll(rect);
            rect.anchoredPosition = basePos;
            rect.localScale = baseEscala;

            // Se desploma hacia el lado contrario al atacante.
            float dx = basePos.x - atacantePos.x;
            float giroZ = Mathf.Approximately(dx, 0f) ? GIRO_MUERTE : -GIRO_MUERTE * Mathf.Sign(dx);

            Tween.Scale(rect, baseEscala * ESCALA_MUERTE, DURACION_MUERTE, Ease.InBack);
            Tween.LocalRotation(rect, rect.localRotation * Quaternion.Euler(0f, 0f, giroZ),
                                DURACION_MUERTE, Ease.InQuad);
        }
        // Desvanecido (si hay Image). ResetearEstado restaurará el alfa en la próxima pelea.
        if (img != null)
        {
            Tween.StopAll(img);
            Tween.Alpha(img, 0f, DURACION_MUERTE, Ease.InQuad);
        }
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

    // Aplica un multiplicador (x,y) a la escala base conservando su componente Z.
    private static Vector3 Escalar(Vector3 baseEscala, Vector2 mult)
    {
        return new Vector3(baseEscala.x * mult.x, baseEscala.y * mult.y, baseEscala.z);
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
