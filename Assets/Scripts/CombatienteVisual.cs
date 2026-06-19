using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// COMBATIENTE VISUAL  (un luchador en pantalla: Dios o enemigo)
// · Reproduce las acciones del combate (Atacar / Golpe / Morir) que le ordena el
//   ReproductorCombate. NO calcula nada: solo "actúa".
// · Pensado para ANIMATOR (frames): cada acción dispara un trigger del Animator.
//   Además incluye EFECTOS POR CÓDIGO (embestida/temblor/destello/desvanecer) que
//   funcionan aunque todavía no tengas los clips, para ver movimiento desde ya.
//   Cuando tengas tus frames, puedes apagar los efectos por código si quieres.
// · Maneja su propia barra de vida y sus números de daño (con pool para no
//   instanciar por golpe).
// Todo en UI: el personaje es una Image; el Animator anima esa Image (o un hijo).
// ─────────────────────────────────────────────────────────────────────────────
public class CombatienteVisual : MonoBehaviour
{
    [Header("Visual del personaje")]
    [SerializeField] private RectTransform cuerpo;   // lo que se mueve (raíz del personaje)
    [SerializeField] private Image imagen;           // para el destello al recibir
    [SerializeField] private Animator animator;      // OPCIONAL: tus frames

    [Header("Barra de vida")]
    [SerializeField] private Slider barraVida;       // opción A
    [SerializeField] private Image rellenoVida;      // opción B (Image tipo Filled)
    [SerializeField] private TextMeshProUGUI textoVida; // opcional "1.2K / 3.4K"

    [Header("Números de daño")]
    [SerializeField] private TextoFlotante prefabNumeroDano; // reusa el texto flotante
    [SerializeField] private RectTransform anclaNumeros;     // dónde nacen (sobre el personaje)

    [Header("Animator: nombres de los triggers (deben coincidir con tu controller)")]
    [SerializeField] private string triggerAtacar = "Atacar";
    [SerializeField] private string triggerGolpe = "Golpe";
    [SerializeField] private string triggerMorir = "Morir";

    [Header("Efectos por código (relleno hasta tener frames)")]
    [SerializeField] private bool efectosPorCodigo = true;
    [SerializeField] private float distanciaEmbestida = 60f; // px hacia el rival
    [SerializeField] private float duracionEmbestida = 0.18f;
    [SerializeField] private float duracionTemblor = 0.2f;
    [SerializeField] private float duracionDestello = 0.18f;
    [SerializeField] private float duracionDesvanecer = 0.4f;
    [SerializeField] private Color colorDestello = new Color(1f, 0.45f, 0.45f, 1f);

    private double vidaMax = 1;
    private Vector2 posicionBase;
    private Color colorBase = Color.white;
    private int direccion = 1; // +1 ataca hacia la derecha, -1 hacia la izquierda
    private bool baseGuardada = false;

    private Coroutine corrutinaMov;   // embestida / temblor / desvanecer
    private Coroutine corrutinaVida;  // lerp de la barra
    private GameManager gameManager;

    private readonly List<TextoFlotante> poolNumeros = new List<TextoFlotante>();
    private const int MAX_NUMEROS = 12;

    // Llamar una vez al preparar la pantalla. direccionAtaque: +1 mira a la derecha.
    public void Configurar(int direccionAtaque)
    {
        direccion = direccionAtaque >= 0 ? 1 : -1;
        GuardarBaseSiHaceFalta();
    }

    private void GuardarBaseSiHaceFalta()
    {
        if (baseGuardada) return;
        if (cuerpo != null) posicionBase = cuerpo.anchoredPosition;
        if (imagen != null) colorBase = imagen.color;
        baseGuardada = true;
    }

    // Reinicia el luchador para una nueva pelea.
    public void Preparar(double vidaMaxima)
    {
        GuardarBaseSiHaceFalta();
        vidaMax = System.Math.Max(1.0, vidaMaxima);

        if (corrutinaMov != null) { StopCoroutine(corrutinaMov); corrutinaMov = null; }
        if (cuerpo != null) cuerpo.anchoredPosition = posicionBase;
        if (imagen != null) imagen.color = colorBase;

        EstablecerVidaInstantanea(vidaMax);
    }

    // ─── Acciones que ordena el ReproductorCombate ───────────────────────────
    public void Atacar()
    {
        DispararTrigger(triggerAtacar);
        if (efectosPorCodigo) corrutinaMov = ReiniciarCorrutina(corrutinaMov, Embestida());
    }

    public void RecibirGolpe(double vidaRestante, double dano, bool critico)
    {
        DispararTrigger(triggerGolpe);
        if (efectosPorCodigo) corrutinaMov = ReiniciarCorrutina(corrutinaMov, TemblorYDestello());
        EstablecerVida(vidaRestante);
        MostrarNumeroDano(dano, critico);
    }

    public void Morir()
    {
        DispararTrigger(triggerMorir);
        EstablecerVida(0);
        if (efectosPorCodigo) corrutinaMov = ReiniciarCorrutina(corrutinaMov, Desvanecer());
    }

    private void DispararTrigger(string trigger)
    {
        if (animator != null && !string.IsNullOrEmpty(trigger) && animator.runtimeAnimatorController != null)
            animator.SetTrigger(trigger);
    }

    // ─── Barra de vida ───────────────────────────────────────────────────────
    private void EstablecerVidaInstantanea(double vida)
    {
        float ratio = (float)System.Math.Clamp(vida / vidaMax, 0.0, 1.0);
        if (barraVida != null) barraVida.value = ratio;
        if (rellenoVida != null) rellenoVida.fillAmount = ratio;
        ActualizarTextoVida(vida);
    }

    private void EstablecerVida(double vida)
    {
        corrutinaVida = ReiniciarCorrutina(corrutinaVida, LerpVida(vida));
    }

    private IEnumerator LerpVida(double vidaObjetivo)
    {
        float inicio = barraVida != null ? barraVida.value
                     : (rellenoVida != null ? rellenoVida.fillAmount : 1f);
        float fin = (float)System.Math.Clamp(vidaObjetivo / vidaMax, 0.0, 1.0);
        float t = 0f;
        const float dur = 0.25f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float v = Mathf.Lerp(inicio, fin, t / dur);
            if (barraVida != null) barraVida.value = v;
            if (rellenoVida != null) rellenoVida.fillAmount = v;
            yield return null;
        }
        if (barraVida != null) barraVida.value = fin;
        if (rellenoVida != null) rellenoVida.fillAmount = fin;
        ActualizarTextoVida(vidaObjetivo);
        corrutinaVida = null;
    }

    private void ActualizarTextoVida(double vida)
    {
        if (textoVida == null) return;
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        string actual = gameManager != null ? gameManager.FormatearNumero(vida) : vida.ToString("0");
        string maxStr = gameManager != null ? gameManager.FormatearNumero(vidaMax) : vidaMax.ToString("0");
        textoVida.text = $"{actual} / {maxStr}";
    }

    // ─── Número de daño (pool) ───────────────────────────────────────────────
    private void MostrarNumeroDano(double dano, bool critico)
    {
        if (prefabNumeroDano == null) return;
        RectTransform padre = anclaNumeros != null ? anclaNumeros : cuerpo;
        if (padre == null) return;

        TextoFlotante t = ObtenerNumeroLibre(padre);
        if (t == null) return;

        t.transform.localScale = Vector3.one;
        ((RectTransform)t.transform).anchoredPosition = new Vector2(Random.Range(-30f, 30f), Random.Range(-10f, 20f));
        if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);

        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        string txt = "-" + (gameManager != null ? gameManager.FormatearNumero(dano) : dano.ToString("0"));
        Color color = critico ? Color.yellow : new Color(1f, 0.55f, 0.2f);
        t.Inicializar(txt, color);
    }

    private TextoFlotante ObtenerNumeroLibre(RectTransform padre)
    {
        for (int i = 0; i < poolNumeros.Count; i++)
            if (poolNumeros[i] != null && !poolNumeros[i].gameObject.activeSelf)
                return poolNumeros[i];

        if (poolNumeros.Count < MAX_NUMEROS)
        {
            TextoFlotante nuevo = Instantiate(prefabNumeroDano, padre);
            poolNumeros.Add(nuevo);
            return nuevo;
        }
        return poolNumeros.Count > 0 ? poolNumeros[0] : null;
    }

    // ─── Efectos por código (coroutines) ─────────────────────────────────────
    private IEnumerator Embestida()
    {
        if (cuerpo == null) yield break;
        Vector2 destino = posicionBase + new Vector2(direccion * distanciaEmbestida, 0f);
        yield return MoverEntre(posicionBase, destino, duracionEmbestida * 0.5f);
        yield return MoverEntre(destino, posicionBase, duracionEmbestida * 0.5f);
        cuerpo.anchoredPosition = posicionBase;
        corrutinaMov = null;
    }

    private IEnumerator TemblorYDestello()
    {
        if (imagen != null) imagen.color = colorDestello;
        float t = 0f;
        while (t < duracionTemblor)
        {
            t += Time.deltaTime;
            if (cuerpo != null)
                cuerpo.anchoredPosition = posicionBase + new Vector2(Random.Range(-6f, 6f), Random.Range(-6f, 6f));
            if (imagen != null && t > duracionDestello)
                imagen.color = Color.Lerp(colorDestello, colorBase, (t - duracionDestello) / Mathf.Max(0.01f, duracionTemblor - duracionDestello));
            yield return null;
        }
        if (cuerpo != null) cuerpo.anchoredPosition = posicionBase;
        if (imagen != null) imagen.color = colorBase;
        corrutinaMov = null;
    }

    private IEnumerator Desvanecer()
    {
        if (imagen == null) { corrutinaMov = null; yield break; }
        Color c = imagen.color;
        float t = 0f;
        while (t < duracionDesvanecer)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(1f, 0f, t / duracionDesvanecer);
            imagen.color = c;
            yield return null;
        }
        corrutinaMov = null;
    }

    private IEnumerator MoverEntre(Vector2 a, Vector2 b, float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            cuerpo.anchoredPosition = Vector2.Lerp(a, b, t / Mathf.Max(0.01f, dur));
            yield return null;
        }
    }

    private Coroutine ReiniciarCorrutina(Coroutine actual, IEnumerator rutina)
    {
        if (actual != null) StopCoroutine(actual);
        return StartCoroutine(rutina);
    }
}
