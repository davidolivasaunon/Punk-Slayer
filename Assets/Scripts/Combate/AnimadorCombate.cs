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
// · OPCIONAL (rig por huesos): si un combatiente tiene Animator asignado, se
//   disparan los triggers Atacar/Recibir/Morir en el momento justo y se desactiva
//   SU deformación procedural (el clip pone la pose; el motor lo sigue moviendo y
//   empujando). Guía de montaje: Docs/Animacion_Personajes_Huesos.md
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

    [Header("Escenario de rigs (mundo→UI)")]
    [Tooltip("Ancla en el MUNDO del lado A (héroe): aquí se instancia el rig de su ficha. " +
             "Su LAYER (RigHeroe) se hereda al rig spawneado.")]
    [SerializeField] private Transform anclaHeroe;
    [Tooltip("Ancla en el MUNDO del lado B (monstruo): aquí se instancia el rig de su ficha. " +
             "Su LAYER (RigCombate) se hereda al rig spawneado.")]
    [SerializeField] private Transform anclaMonstruo;
    [Tooltip("Cámara dedicada del héroe (se le aplica el orthoSize de la ficha).")]
    [SerializeField] private Camera camaraHeroe;
    [Tooltip("Cámara dedicada del monstruo (se le aplica el orthoSize de la ficha).")]
    [SerializeField] private Camera camaraMonstruo;

    // Animators del rig: ya NO se cablean a mano. Los asigna Montar() al instanciar
    // el rig de cada ficha. (Si se llama a Reproducir SIN fichas, quedan como estén.)
    private Animator heroeAnimator;
    private Animator monstruoAnimator;

    // Instancias spawneadas (para destruirlas antes del siguiente combate).
    private GameObject instanciaHeroe;
    private GameObject instanciaMonstruo;
    // Callback de un solo uso al terminar la reproducción actual.
    private System.Action alTerminarReproduccion;

    [Header("Números de daño")]
    [Tooltip("Contenedor (RectTransform) donde aparecen los números de daño.")]
    [SerializeField] private RectTransform capaNumeros;
    [Tooltip("Prefab OPCIONAL del número de daño (TextMeshProUGUI). Si es null, se crea por código.")]
    [SerializeField] private TextMeshProUGUI prefabNumero;

    [Header("Barras de vida")]
    [Tooltip("Si está activo, se dibuja una barra de vida sobre cada combatiente (se " +
             "construyen por código bajo 'capaNumeros'; no hay que montar nada en la escena).")]
    [SerializeField] private bool mostrarBarrasVida = true;
    [Tooltip("Tamaño (px de UI) de la barra de vida: ancho x alto.")]
    [SerializeField] private Vector2 tamanoBarraVida = new Vector2(140f, 16f);
    [Tooltip("Píxeles por ENCIMA del combatiente donde flota su barra (la cabeza queda " +
             "más arriba que el pivote, sube este valor si la barra tapa al personaje).")]
    [SerializeField] private float offsetBarraVidaY = 175f;

    [Header("Prueba aislada")]
    [Tooltip("Panel de combate que se activa al lanzar la pelea de prueba (opcional).")]
    [SerializeField] private GameObject panelCombate;
    [Tooltip("Botón que lanza una pelea de prueba con stats fijos.")]
    [SerializeField] private Button botonProbar;
    [Tooltip("Semilla de la pelea de prueba (mismo valor ⇒ misma pelea).")]
    [SerializeField] private int semillaPrueba = 12345;
    [Tooltip("Ficha del ENEMIGO para la pelea de prueba (el héroe sale del avatar elegido).")]
    [SerializeField] private FichaCombatiente fichaEnemigoPrueba;

    [Header("Prueba · Stats del HÉROE (lado A)")]
    [SerializeField] private double heroeAtaque = 50;
    [SerializeField] private double heroeVida = 600;
    [SerializeField] private double heroeDefensa = 15;
    [SerializeField] private double heroeProbCritico = 0.25; // 0..1
    [SerializeField] private double heroeDanoCritico = 0.6;  // multiplicador (+60%)
    [SerializeField] private double heroeVelocidad = 1.3;    // ataques por segundo

    [Header("Prueba · Stats del MONSTRUO (lado B)")]
    [Tooltip("Para que el HÉROE PIERDA, sube ataque/vida/velocidad del monstruo " +
             "por encima de los del héroe (la semilla sola no cambia el ganador).")]
    [SerializeField] private double monstruoAtaque = 40;
    [SerializeField] private double monstruoVida = 700;
    [SerializeField] private double monstruoDefensa = 20;
    [SerializeField] private double monstruoProbCritico = 0.10; // 0..1
    [SerializeField] private double monstruoDanoCritico = 0.5;  // multiplicador (+50%)
    [SerializeField] private double monstruoVelocidad = 1.0;    // ataques por segundo

    // ═══════════════════════════════════════════════════════════════════════════
    // CONSTANTES DE TIMING / FEEL  (toca aquí para ajustar TODA la animación)
    // ═══════════════════════════════════════════════════════════════════════════

    // ─── Ritmo general ─────────────────────────────────────────────────────────
    private const float RITMO_POR_GOLPE = 0.85f; // pausa fija entre golpe y golpe (subido para que respiren las animaciones 3D de Mixamo, más largas)

    // ─── Triggers del Animator (rig por huesos) ────────────────────────────────
    // DEBEN existir con ESTE nombre exacto en el Animator Controller del personaje.
    private const string TRIGGER_ATACAR  = "Atacar";
    private const string TRIGGER_RECIBIR = "Recibir";
    private const string TRIGGER_MORIR   = "Morir";

    // ─── Embestida del ATACANTE (fases del lunge) ──────────────────────────────
    // ANTICIPACION + EMBESTIDA ≈ 0.18 s de "ida" hasta el impacto.
    private const float DURACION_ANTICIPACION = 0.06f; // se agacha/retrocede antes de saltar
    private const float DURACION_EMBESTIDA    = 0.12f; // salto hacia el objetivo (impacto al final)
    private const float DURACION_HITSTOP      = 0.60f; // aguanta adelante mientras la animacion remata el golpe (cuadra el puño de Mixamo, más lento)
    private const float DURACION_RETROCESO    = 0.18f; // vuelve a su base con asentamiento elástico
    private const float FRACCION_EMBESTIDA    = 0.65f; // % del camino hacia el objetivo (0..1): se acerca sin solaparse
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

    // ─── Barras de vida ────────────────────────────────────────────────────────
    private const float DURACION_BARRA = 0.30f; // tiempo que tarda el relleno en bajar hasta su nuevo valor
    private const float MARGEN_BARRA    = 3f;    // px de marco entre el fondo y el relleno
    private static readonly Color COLOR_BARRA_FONDO    = new Color(0f, 0f, 0f, 0.65f);     // marco oscuro
    private static readonly Color COLOR_BARRA_LLENA    = new Color(0.30f, 0.85f, 0.35f);   // verde a vida alta
    private static readonly Color COLOR_BARRA_VACIA    = new Color(0.90f, 0.22f, 0.22f);   // rojo a vida baja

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

    // ─── Barras de vida (se construyen una vez por código y se reutilizan) ──────
    private RectTransform barraHeroeRect;     // raíz (fondo) de la barra del héroe
    private RectTransform barraMonstruoRect;  // raíz (fondo) de la barra del monstruo
    private Image rellenoBarraHeroe;          // relleno (fillAmount) del héroe
    private Image rellenoBarraMonstruo;       // relleno (fillAmount) del monstruo
    private double vidaMaxHeroe = 1.0;        // base para el % de la barra del héroe (lado A)
    private double vidaMaxMonstruo = 1.0;     // base para el % de la barra del monstruo (lado B)
    private bool barrasActivas;               // true mientras se reproduce un combate
    private Sprite spriteBarra;               // sprite blanco compartido por fondo y relleno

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

    // Las barras de vida "cuelgan" sobre cada combatiente: tras mover los rects en
    // los tweens, reposicionamos las barras para que sigan a su personaje.
    private void LateUpdate()
    {
        if (!barrasActivas) return;
        ColocarBarraSobre(barraHeroeRect, heroeRect);
        ColocarBarraSobre(barraMonstruoRect, monstruoRect);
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

    // Corta la animación en curso y salta DIRECTO al final: invoca el callback de
    // fin y el evento, igual que si hubiera terminado sola. El resultado ya está
    // calculado por el motor, así que saltar no altera nada de la lógica.
    public void Saltar()
    {
        if (rutinaActual == null) return;
        StopCoroutine(rutinaActual);
        rutinaActual = null;
        OcultarBarrasVida();

        System.Action cb = alTerminarReproduccion;
        alTerminarReproduccion = null;
        cb?.Invoke();
        OnReproduccionTerminada?.Invoke();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // API PÚBLICA (Fase 2): monta los avatares de dos FICHAS y reproduce.
    // ladoA = héroe (jugador), ladoB = enemigo (bicho de mazmorra / rival de arena).
    // 'alTerminar' (opcional) se llama al acabar la animación.
    // ─────────────────────────────────────────────────────────────────────────
    public void Reproducir(ResultadoCombate resultado, FichaCombatiente ladoA,
                           FichaCombatiente ladoB, System.Action alTerminar = null)
    {
        Montar(ladoA, ladoB);
        alTerminarReproduccion = alTerminar;
        Reproducir(resultado);
    }

    // Instancia el rig de cada ficha en su ancla, cablea animators y encuadra cámaras.
    // Reutiliza el escenario (cámaras/RawImages/puente) que ya existe en la escena.
    public void Montar(FichaCombatiente ladoA, FichaCombatiente ladoB)
    {
        heroeAnimator   = SpawnearRig(ladoA, anclaHeroe,   camaraHeroe,   ref instanciaHeroe, false);
        monstruoAnimator = SpawnearRig(ladoB, anclaMonstruo, camaraMonstruo, ref instanciaMonstruo, true);
    }

    // Destruye el rig anterior, instancia el de la ficha bajo el ancla (con su
    // encuadre y capa) y devuelve su Animator. Si la ficha no trae prefab, deja el
    // sitio vacío y devuelve null (cae a la deformación procedural sin rig).
    // 'esLadoRival': el lado B (derecha). Las fichas de HÉROE están orientadas para
    // el lado del jugador (miran a cámara); si una se reutiliza como rival (arena),
    // se voltea 180° en Y para que mire al oponente. Las fichas de enemigo (mazmorra)
    // ya traen su propia rotación y no se tocan.
    private Animator SpawnearRig(FichaCombatiente ficha, Transform ancla, Camera camara,
                                 ref GameObject instancia, bool esLadoRival)
    {
        if (instancia != null) Destroy(instancia);
        instancia = null;

        if (ficha == null || ficha.prefabRig == null || ancla == null) return null;

        instancia = Instantiate(ficha.prefabRig, ancla);
        Vector3 pos = ficha.offsetLocal;
        float rotY = ficha.rotacionY;
        if (esLadoRival && ficha.esHeroeJugable)
        {
            rotY += 180f;                       // héroe usado como rival → de cara al oponente
            pos += ficha.offsetExtraComoRival;  // y ajuste fino de su altura/posición en el lado B
        }
        instancia.transform.localPosition = pos;
        instancia.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        // El rig hereda la CAPA del ancla (RigHeroe / RigCombate) para que solo lo
        // vea su cámara dedicada.
        AplicarCapaRecursiva(instancia, ancla.gameObject.layer);

        if (camara != null) camara.orthographicSize = ficha.orthoSize;

        Animator anim = instancia.GetComponentInChildren<Animator>(true);
        if (anim != null) anim.applyRootMotion = false; // nunca derivar la raíz
        return anim;
    }

    private static void AplicarCapaRecursiva(GameObject go, int capa)
    {
        go.layer = capa;
        foreach (Transform hijo in go.transform)
            AplicarCapaRecursiva(hijo.gameObject, capa);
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

        // Números y barras se dibujan POR DELANTE de los personajes: capaNumeros es
        // hermano de heroeRect/monstruoRect en el panel y, por orden de UI, el último
        // hermano queda ENCIMA (sin esto, los rects de los rigs tapaban los números).
        if (capaNumeros != null) capaNumeros.SetAsLastSibling();

        // Barras de vida: arrancan llenas y siguen a cada combatiente desde arriba.
        PrepararBarrasVida(resultado);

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
            Animator atacanteAnim = atacaHeroe ? heroeAnimator : monstruoAnimator;
            Animator objetivoAnim = atacaHeroe ? monstruoAnimator : heroeAnimator;
            bool atacanteTieneRig = atacanteAnim != null;
            bool objetivoTieneRig = objetivoAnim != null;

            // ¿El atacante marca su impacto por animación? (Animation Event "Impacto")
            EventoImpacto eventoAtacante = atacanteAnim != null ? atacanteAnim.GetComponent<EventoImpacto>() : null;
            bool porEvento = eventoAtacante != null;

            DispararTrigger(atacanteAnim, TRIGGER_ATACAR);

            if (porEvento)
            {
                // SINCRONIZADO a la animación: se lanza al rival y SE QUEDA; el
                // impacto se resuelve cuando el clip alcanza su frame de contacto.
                eventoAtacante.Rearmar();
                EmbestirIda(atacanteRect, baseAtacante, objetivoRect, baseRotAtacante);
                yield return EsperarImpacto(eventoAtacante);
            }
            else
            {
                // Timing FIJO (personajes 2D / deformación procedural sin rig).
                Embestir(atacanteRect, baseAtacante, objetivoRect, baseEscalaAtacante, baseRotAtacante, atacanteTieneRig);
                yield return esperaImpacto;
            }

            // En el impacto: número de daño + barra de vida + reacción/muerte del objetivo.
            if (hayCapa) MostrarNumeroDano(objetivoRect, baseObjetivo, evento);
            // El objetivo es el lado contrario al que ataca: si pega el héroe, baja la del monstruo.
            ActualizarBarraVida(!atacaHeroe, evento.vidaRestanteObjetivo);

            if (evento.muerte)
            {
                DispararTrigger(objetivoAnim, TRIGGER_MORIR);
                // Sin rig: muerte procedural. Con rig la resuelve el clip "Morir".
                if (!objetivoTieneRig)
                    AnimarMuerte(objetivoRect, objetivoImagen, baseAtacante, baseObjetivo, baseEscalaObjetivo);
            }
            else
            {
                DispararTrigger(objetivoAnim, TRIGGER_RECIBIR);
                Destellar(objetivoImagen, colorBaseObjetivo); // no-op si no hay Image
                Reaccionar(objetivoRect, atacanteRect, baseObjetivo, baseEscalaObjetivo, objetivoTieneRig);
            }

            // Tras el impacto, el atacante sincronizado vuelve a su sitio.
            if (porEvento) EmbestirVuelta(atacanteRect, baseAtacante);

            // Ritmo FIJO entre golpes (la vuelta del atacante ocurre en paralelo).
            yield return esperaRitmo;
        }

        rutinaActual = null;
        OcultarBarrasVida();

        // Callback de un solo uso (lo pasó la sobrecarga con fichas), y luego el evento.
        System.Action cb = alTerminarReproduccion;
        alTerminarReproduccion = null;
        cb?.Invoke();
        OnReproduccionTerminada?.Invoke();
    }

    // ─── Embestida del atacante: anticipación → salto → hit-stop → retroceso ───
    // El MOVIMIENTO (posición + hit-stop) siempre se aplica: empuja el rig entero
    // hacia el rival y le da peso. La DEFORMACIÓN procedural (escala/inclinación)
    // solo se añade si NO hay rig; con rig, esa "pose" la pone el clip de ataque.
    private void Embestir(RectTransform rect, Vector2 basePos, RectTransform objetivoRect,
                          Vector3 baseEscala, Quaternion baseRot, bool tieneRig)
    {
        if (rect == null) return; // robustez: sin rect no hay embestida

        // Partimos SIEMPRE desde el estado base (cancela cualquier embestida previa).
        Tween.StopAll(rect);
        rect.anchoredPosition = basePos;
        rect.localScale = baseEscala;
        rect.localRotation = baseRot;

        // Embestida SOLO horizontal hacia el rival. Dirección y distancia se calculan
        // en posición de MUNDO (robusto ante cualquier anclaje/tamaño de la UI); la
        // distancia es una fracción de la separación real, convertida a px de UI.
        float dirX = 1f;
        float recorrido = rect.rect.width * 0.5f; // fallback si no hay objetivo
        if (objetivoRect != null)
        {
            float gapMundo = objetivoRect.position.x - rect.position.x;
            dirX = gapMundo >= 0f ? 1f : -1f;
            RectTransform padre = rect.parent as RectTransform;
            float esc = (padre != null && Mathf.Abs(padre.lossyScale.x) > 0.0001f) ? Mathf.Abs(padre.lossyScale.x) : 1f;
            recorrido = Mathf.Abs(gapMundo / esc) * FRACCION_EMBESTIDA;
        }
        Vector2 anticipaPos = new Vector2(basePos.x - dirX * ANTICIPACION_PX, basePos.y);
        Vector2 destino = new Vector2(basePos.x + dirX * recorrido, basePos.y);

        // Inclinación: el atacante "se lanza" inclinándose hacia el objetivo.
        float leanZ = -LEAN_GRADOS * dirX;
        Quaternion rotLean = baseRot * Quaternion.Euler(0f, 0f, leanZ);

        // Anticipación: se agacha y retrocede un pelín.
        Sequence seq = Sequence.Create()
            .Chain(Tween.UIAnchoredPosition(rect, anticipaPos, DURACION_ANTICIPACION, Ease.OutQuad));
        if (!tieneRig)
            seq = seq.Group(Tween.Scale(rect, Escalar(baseEscala, ESCALA_ANTICIPA), DURACION_ANTICIPACION, Ease.OutQuad));

        // Embestida: salto hacia el objetivo, estirándose e inclinándose.
        seq = seq.Chain(Tween.UIAnchoredPosition(rect, destino, DURACION_EMBESTIDA, Ease.OutQuad));
        if (!tieneRig)
        {
            seq = seq.Group(Tween.Scale(rect, Escalar(baseEscala, ESCALA_EMBESTIDA), DURACION_EMBESTIDA, Ease.OutQuad));
            seq = seq.Group(Tween.LocalRotation(rect, rotLean, DURACION_EMBESTIDA, Ease.OutQuad));
        }

        // Hit-stop (congela el contacto) y retroceso elástico a la base.
        seq = seq.ChainDelay(DURACION_HITSTOP)
                 .Chain(Tween.UIAnchoredPosition(rect, basePos, DURACION_RETROCESO, Ease.OutBack));
        if (!tieneRig)
        {
            seq = seq.Group(Tween.Scale(rect, baseEscala, DURACION_RETROCESO, Ease.OutQuad));
            seq = seq.Group(Tween.LocalRotation(rect, baseRot, DURACION_RETROCESO, Ease.OutQuad));
        }
    }

    // ─── Embestida SINCRONIZADA por Animation Event ────────────────────────────
    // EmbestirIda: va hacia el rival y SE QUEDA ahí (sin hit-stop fijo ni vuelta).
    // El impacto y la vuelta los decide el evento "Impacto" del clip de ataque, así
    // que el atacante permanece pegado al rival hasta que el puño/garra conecta.
    private void EmbestirIda(RectTransform rect, Vector2 basePos, RectTransform objetivoRect, Quaternion baseRot)
    {
        if (rect == null) return;
        Tween.StopAll(rect);
        rect.anchoredPosition = basePos;
        rect.localRotation = baseRot;

        // Dirección + distancia horizontales (igual que Embestir, en mundo).
        float dirX = 1f;
        float recorrido = rect.rect.width * 0.5f;
        if (objetivoRect != null)
        {
            float gapMundo = objetivoRect.position.x - rect.position.x;
            dirX = gapMundo >= 0f ? 1f : -1f;
            RectTransform padre = rect.parent as RectTransform;
            float esc = (padre != null && Mathf.Abs(padre.lossyScale.x) > 0.0001f) ? Mathf.Abs(padre.lossyScale.x) : 1f;
            recorrido = Mathf.Abs(gapMundo / esc) * FRACCION_EMBESTIDA;
        }
        Vector2 anticipaPos = new Vector2(basePos.x - dirX * ANTICIPACION_PX, basePos.y);
        Vector2 destino     = new Vector2(basePos.x + dirX * recorrido, basePos.y);

        Sequence.Create()
            .Chain(Tween.UIAnchoredPosition(rect, anticipaPos, DURACION_ANTICIPACION, Ease.OutQuad))
            .Chain(Tween.UIAnchoredPosition(rect, destino, DURACION_EMBESTIDA, Ease.OutQuad));
    }

    // Vuelta elástica a la base (tras el impacto).
    private void EmbestirVuelta(RectTransform rect, Vector2 basePos)
    {
        if (rect == null) return;
        Tween.StopAll(rect);
        Tween.UIAnchoredPosition(rect, basePos, DURACION_RETROCESO, Ease.OutBack);
    }

    // Espera al evento "Impacto" del atacante. Tope de seguridad por si un clip de
    // ataque todavía no lleva el evento marcado (así la corrutina nunca se cuelga).
    private IEnumerator EsperarImpacto(EventoImpacto ev)
    {
        const float TOPE_SEGURIDAD = 1.2f;
        float t = 0f;
        while (!ev.Disparado && t < TOPE_SEGURIDAD)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }

    // ─── Reacción del objetivo: knockback + aplastado, y vuelta elástica ───────
    // El knockback (posición) siempre se aplica; el aplastado (escala) solo si no
    // hay rig (con rig, la pose de "recibir" la pone el clip).
    private void Reaccionar(RectTransform rect, RectTransform atacanteRect, Vector2 basePos,
                            Vector3 baseEscala, bool tieneRig)
    {
        if (rect == null) return; // robustez

        // Partimos de un estado conocido (el objetivo está quieto en su base).
        Tween.StopAll(rect);
        rect.anchoredPosition = basePos;
        rect.localScale = baseEscala;

        // Knockback SOLO horizontal, alejándose del atacante. Dirección por posición
        // de MUNDO (robusto ante anclajes/tamaños).
        float dirX = 1f;
        if (atacanteRect != null)
            dirX = (rect.position.x - atacanteRect.position.x) >= 0f ? 1f : -1f;
        Vector2 recoilPos = new Vector2(basePos.x + dirX * RETROCESO_PX, basePos.y);

        Sequence seq = Sequence.Create()
            .Chain(Tween.UIAnchoredPosition(rect, recoilPos, DURACION_RECOIL_IDA, Ease.OutQuad));
        if (!tieneRig)
            seq = seq.Group(Tween.Scale(rect, Escalar(baseEscala, ESCALA_SQUASH), DURACION_RECOIL_IDA, Ease.OutQuad));

        seq = seq.Chain(Tween.UIAnchoredPosition(rect, basePos, DURACION_RECOIL_VUELTA, Ease.OutBack));
        if (!tieneRig)
            seq = seq.Group(Tween.Scale(rect, baseEscala, DURACION_RECOIL_VUELTA, Ease.OutQuad));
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

    // ─────────────────────────────────────────────────────────────────────────
    // BARRAS DE VIDA  (una sobre el héroe, otra sobre el monstruo)
    // · Se construyen UNA vez por código bajo capaNumeros y se reutilizan entre
    //   peleas (no hay que montar nada en la escena: vale con capaNumeros).
    // · Arrancan llenas; en cada impacto el relleno del objetivo baja a su % real
    //   (vidaRestante/vidaMax) con un tween, y el color va de verde a rojo.
    // · LateUpdate las mantiene flotando sobre su combatiente.
    // ─────────────────────────────────────────────────────────────────────────
    private void PrepararBarrasVida(ResultadoCombate resultado)
    {
        // Respeta el flag y la dependencia de capaNumeros (igual que los números).
        if (!mostrarBarrasVida || capaNumeros == null)
        {
            OcultarBarrasVida();
            return;
        }

        // Vida máxima de cada lado (A = héroe, B = monstruo). Sin /0 (mín. 1).
        vidaMaxHeroe    = resultado.vidaMaxA > 0.0 ? resultado.vidaMaxA : 1.0;
        vidaMaxMonstruo = resultado.vidaMaxB > 0.0 ? resultado.vidaMaxB : 1.0;

        // Construcción perezosa: solo la primera vez.
        if (rellenoBarraHeroe == null)
            ConstruirBarraVida("BarraVidaHeroe", out barraHeroeRect, out rellenoBarraHeroe);
        if (rellenoBarraMonstruo == null)
            ConstruirBarraVida("BarraVidaMonstruo", out barraMonstruoRect, out rellenoBarraMonstruo);

        // Arrancan llenas (cancelando cualquier tween de la pelea anterior).
        ResetearBarra(rellenoBarraHeroe);
        ResetearBarra(rellenoBarraMonstruo);

        // Solo mostramos la barra de un lado si tenemos su rect (su personaje).
        if (barraHeroeRect != null) barraHeroeRect.gameObject.SetActive(heroeRect != null);
        if (barraMonstruoRect != null) barraMonstruoRect.gameObject.SetActive(monstruoRect != null);

        barrasActivas = true;
        // Colocación inicial inmediata (antes del primer LateUpdate).
        ColocarBarraSobre(barraHeroeRect, heroeRect);
        ColocarBarraSobre(barraMonstruoRect, monstruoRect);
    }

    // Baja la barra del objetivo golpeado a su vida real, con tween y tinte verde→rojo.
    private void ActualizarBarraVida(bool objetivoEsHeroe, double vidaRestante)
    {
        if (!barrasActivas) return;
        Image relleno = objetivoEsHeroe ? rellenoBarraHeroe : rellenoBarraMonstruo;
        double vidaMax = objetivoEsHeroe ? vidaMaxHeroe : vidaMaxMonstruo;
        if (relleno == null || vidaMax <= 0.0) return;

        float destino = Mathf.Clamp01((float)(vidaRestante / vidaMax));
        Tween.StopAll(relleno);
        Tween.Custom(relleno, relleno.fillAmount, destino, DURACION_BARRA, (img, v) =>
        {
            if (img == null) return;
            img.fillAmount = v;
            img.color = Color.Lerp(COLOR_BARRA_VACIA, COLOR_BARRA_LLENA, v);
        }, Ease.OutQuad);
    }

    private void OcultarBarrasVida()
    {
        barrasActivas = false;
        if (barraHeroeRect != null) barraHeroeRect.gameObject.SetActive(false);
        if (barraMonstruoRect != null) barraMonstruoRect.gameObject.SetActive(false);
    }

    // Deja un relleno lleno (100%, verde) y sin tweens pendientes.
    private void ResetearBarra(Image relleno)
    {
        if (relleno == null) return;
        Tween.StopAll(relleno);
        relleno.fillAmount = 1f;
        relleno.color = COLOR_BARRA_LLENA;
    }

    // Mantiene la barra flotando sobre su combatiente (misma X/Y en mundo + offset).
    private void ColocarBarraSobre(RectTransform barra, RectTransform combatiente)
    {
        if (barra == null || combatiente == null || !barra.gameObject.activeSelf) return;
        barra.position = combatiente.position;
        barra.anchoredPosition += Vector2.up * offsetBarraVidaY;
    }

    // Construye una barra (fondo oscuro + relleno tipo Filled) bajo capaNumeros.
    private void ConstruirBarraVida(string nombre, out RectTransform raiz, out Image relleno)
    {
        // Fondo / marco.
        GameObject goFondo = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        raiz = goFondo.GetComponent<RectTransform>();
        raiz.SetParent(capaNumeros, false);
        raiz.sizeDelta = tamanoBarraVida;
        Image fondo = goFondo.GetComponent<Image>();
        fondo.sprite = SpriteBarra();
        fondo.type = Image.Type.Simple; // color plano (el sprite 1x1 hace de marco oscuro)
        fondo.color = COLOR_BARRA_FONDO;
        fondo.raycastTarget = false;

        // Relleno (hijo que estira a todo el fondo menos un pequeño marco).
        GameObject goRelleno = new GameObject("Relleno", typeof(RectTransform), typeof(Image));
        RectTransform rtRelleno = goRelleno.GetComponent<RectTransform>();
        rtRelleno.SetParent(raiz, false);
        rtRelleno.anchorMin = Vector2.zero;
        rtRelleno.anchorMax = Vector2.one;
        rtRelleno.offsetMin = new Vector2(MARGEN_BARRA, MARGEN_BARRA);
        rtRelleno.offsetMax = new Vector2(-MARGEN_BARRA, -MARGEN_BARRA);
        relleno = goRelleno.GetComponent<Image>();
        relleno.sprite = SpriteBarra();
        relleno.type = Image.Type.Filled;
        relleno.fillMethod = Image.FillMethod.Horizontal;
        relleno.fillOrigin = (int)Image.OriginHorizontal.Left;
        relleno.fillAmount = 1f;
        relleno.color = COLOR_BARRA_LLENA;
        relleno.raycastTarget = false;
    }

    // Sprite blanco 1x1 compartido por todas las barras (el Image tipo Filled necesita
    // un sprite para rellenarse). Se crea una sola vez.
    private Sprite SpriteBarra()
    {
        if (spriteBarra == null)
        {
            Texture2D tex = Texture2D.whiteTexture;
            spriteBarra = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height),
                                        new Vector2(0.5f, 0.5f));
        }
        return spriteBarra;
    }

    // Aplica un multiplicador (x,y) a la escala base conservando su componente Z.
    private static Vector3 Escalar(Vector3 baseEscala, Vector2 mult)
    {
        return new Vector3(baseEscala.x * mult.x, baseEscala.y * mult.y, baseEscala.z);
    }

    // Dispara un trigger del Animator si existe y está activo (rig por huesos).
    private static void DispararTrigger(Animator anim, string trigger)
    {
        if (anim != null && anim.isActiveAndEnabled) anim.SetTrigger(trigger);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // PRUEBA AISLADA: arma dos combatientes de stats FIJOS (sin el Dios real),
    // simula la pelea con una semilla, activa el panel y reproduce la animación.
    // ─────────────────────────────────────────────────────────────────────────
    [ContextMenu("Probar pelea")]
    public void ProbarPelea()
    {
        // Combatientes de ejemplo (stats editables en el inspector, sin depender
        // del estado real). Cambia los del monstruo para que el héroe pierda.
        StatsCombate heroe = new StatsCombate(
            heroeAtaque, heroeVida, heroeDefensa,
            heroeProbCritico, heroeDanoCritico, heroeVelocidad);
        StatsCombate monstruo = new StatsCombate(
            monstruoAtaque, monstruoVida, monstruoDefensa,
            monstruoProbCritico, monstruoDanoCritico, monstruoVelocidad);

        // Simulación determinista (la animación solo LEE este resultado).
        ResultadoCombate resultado = MotorCombate.Simular(heroe, monstruo, semillaPrueba);

        // Eco en consola del desenlace (útil para la prueba).
        string ganador = resultado.ganador == LadoCombate.A ? "HÉROE (A)"
                       : resultado.ganador == LadoCombate.B ? "MONSTRUO (B)"
                       : "EMPATE";
        Debug.Log($"[AnimadorCombate] Prueba → ganador: {ganador} · {resultado.eventos.Count} golpes · semilla {semillaPrueba}");

        // Activamos el panel de combate (si está asignado) antes de reproducir.
        if (panelCombate != null) panelCombate.SetActive(true);

        // Lado A = avatar elegido por el jugador; lado B = ficha de enemigo de prueba.
        FichaCombatiente fichaHeroe = PerfilJugador.Instance != null ? PerfilJugador.Instance.Avatar : null;
        if (fichaHeroe != null && fichaEnemigoPrueba != null)
        {
            Reproducir(resultado, fichaHeroe, fichaEnemigoPrueba);
        }
        else
        {
            Debug.LogWarning("[AnimadorCombate] Prueba sin fichas (avatar/enemigo). " +
                "Asigna 'Ficha Enemigo Prueba' y ten un PerfilJugador con avatar. " +
                "Reproduzco con los rigs que haya en escena.");
            Reproducir(resultado);
        }
    }
}
