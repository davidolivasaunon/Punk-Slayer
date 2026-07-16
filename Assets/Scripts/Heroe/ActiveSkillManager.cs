using System;
using System.Collections.Generic;
using UnityEngine;

public class ActiveSkillManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private UIPopupPurgaSagrada popupPurgaSagrada;

    [Header("UI")]
    [SerializeField] private List<UIHabilidadActiva> botonesHabilidades = new List<UIHabilidadActiva>();

    [Header("UI - Generación por prefab")]
    [SerializeField] private UIHabilidadActiva prefabTarjetaHabilidad;
    [SerializeField] private Transform contenedorHabilidades;   // será ContentHabilidades
    [SerializeField] private List<TipoHabilidadActiva> habilidadesAMostrar = new List<TipoHabilidadActiva>
    {
        TipoHabilidadActiva.LluviaDeGolpes,
        TipoHabilidadActiva.GolpeCriticoGarantizado,
        TipoHabilidadActiva.HackeoDeSistemas,
        TipoHabilidadActiva.MarcaDeRecompensa,
        TipoHabilidadActiva.SobrecargaHeroica,
        TipoHabilidadActiva.PurgaSagrada,
    };

    [Header("Iconos de habilidades")]
    [SerializeField] private Sprite iconoLluviaDeGolpes;
    [SerializeField] private Sprite iconoGolpeCritico;
    [SerializeField] private Sprite iconoHackeo;
    [SerializeField] private Sprite iconoMarcaRecompensa;
    [SerializeField] private Sprite iconoSobrecarga;
    [SerializeField] private Sprite iconoPurgaSagrada;
    
    
    [Header("Debug")]
    [SerializeField] private bool desbloquearTodasParaProbar = false;

    [Header("Lluvia de Golpes")]
    [SerializeField] private float lluviaSegundosDps = 30f;
    [SerializeField] private float lluviaCooldown = 300f;

    [Header("Golpe Crítico Garantizado")]
    [SerializeField] private float golpeCriticoDuracion = 30f;
    [SerializeField] private float golpeCriticoCooldown = 240f;

    [Header("Hackeo de Sistemas")]
    [SerializeField] private float hackeoDuracion = 30f;
    [SerializeField] private float hackeoCooldown = 360f;
    [SerializeField] private double hackeoMultiplicadorDañoRecibido = 1.5;
    [Tooltip("Cascada de Fallos: clics apilados durante el Hackeo para llegar al tope de vulnerabilidad.")]
    [SerializeField] private int hackeoClicksParaTope = 1000;

    [Header("Marca de Recompensa")]
    [SerializeField] private float marcaDuracion = 30f;
    [SerializeField] private float marcaCooldown = 240f;
    [SerializeField] private double marcaMultiplicadorOroNormal = 10.0;
    [SerializeField] private double marcaMultiplicadorOroBoss = 25.0;
    [Tooltip("Oro Crítico: probabilidad (0..1) de botín crítico por muerte durante la Marca. El multiplicador lo pone la Investigación.")]
    [SerializeField] private double marcaProbBotinCritico = 0.10;
    [Tooltip("Objetivo de Valor: multiplicador de oro de un enemigo 'de oro' al morir.")]
    [SerializeField] private double marcaFactorEnemigoOro = 50.0;

    [Header("Sobrecarga Heroica")]
    [SerializeField] private float sobrecargaDuracion = 30f;
    [SerializeField] private float sobrecargaCooldown = 360f;
    [SerializeField] private int sobrecargaCargasMaximas = 100;
    [SerializeField] private double sobrecargaBonusPorClick = 0.01;

    private long lluviaCooldownFinalUtcTicks = 0;

    private long golpeCriticoCooldownFinalUtcTicks = 0;
    private long golpeCriticoEfectoFinalUtcTicks = 0;

    private long hackeoCooldownFinalUtcTicks = 0;
    private long hackeoEfectoFinalUtcTicks = 0;
    private int hackeoStacksActuales = 0;   // clics apilados de vulnerabilidad (Cascada de Fallos)

    private long marcaCooldownFinalUtcTicks = 0;
    private long marcaEfectoFinalUtcTicks = 0;

    private long sobrecargaCooldownFinalUtcTicks = 0;
    private long sobrecargaEfectoFinalUtcTicks = 0;
    private int sobrecargaCargasActuales = 0;

    private float temporizadorRefrescoUI = 0f;

    private void Reset()
    {
        gameManager = FindAnyObjectByType<GameManager>();
        popupPurgaSagrada = FindAnyObjectByType<UIPopupPurgaSagrada>();
    }

    private void Awake()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();

        if (popupPurgaSagrada == null)
            popupPurgaSagrada = FindAnyObjectByType<UIPopupPurgaSagrada>();

        ConfigurarBotones();
    }

    private void Start()
    {
        RefrescarUI();
    }

    private void Update()
    {
        LimpiarTiemposTerminados();

        temporizadorRefrescoUI += Time.deltaTime;

        if (temporizadorRefrescoUI >= 0.25f)
        {
            temporizadorRefrescoUI = 0f;
            RefrescarUI();
        }
    }

    private void ConfigurarBotones()
    {
        // Modo nuevo: generar las tarjetas desde un único prefab.
        if (prefabTarjetaHabilidad != null && contenedorHabilidades != null)
        {
            ConstruirTarjetasDesdePrefab();
            return;
        }

        // Modo antiguo: tarjetas colocadas a mano (respaldo).
        for (int i = 0; i < botonesHabilidades.Count; i++)
        {
            if (botonesHabilidades[i] != null)
                botonesHabilidades[i].Configurar(this);
        }
    }

    private void ConstruirTarjetasDesdePrefab()
    {
        botonesHabilidades.Clear();

        if (habilidadesAMostrar == null)
            return;

        for (int i = 0; i < habilidadesAMostrar.Count; i++)
        {
            UIHabilidadActiva tarjeta = Instantiate(prefabTarjetaHabilidad, contenedorHabilidades);
            tarjeta.name = $"Tarjeta_{habilidadesAMostrar[i]}";
            tarjeta.tipoHabilidad = habilidadesAMostrar[i];
            tarjeta.Configurar(this);

            botonesHabilidades.Add(tarjeta);
        }
    }

    public void UsarHabilidad(TipoHabilidadActiva tipo)
    {
        if (!EstaDesbloqueada(tipo))
        {
            RefrescarUI();
            return;
        }

        switch (tipo)
        {
            case TipoHabilidadActiva.LluviaDeGolpes:
                UsarLluviaDeGolpes();
                break;

            case TipoHabilidadActiva.GolpeCriticoGarantizado:
                UsarGolpeCriticoGarantizado();
                break;

            case TipoHabilidadActiva.HackeoDeSistemas:
                UsarHackeoDeSistemas();
                break;
            
            case TipoHabilidadActiva.MarcaDeRecompensa:
                UsarMarcaDeRecompensa();
                break;
            
            case TipoHabilidadActiva.SobrecargaHeroica:
                UsarSobrecargaHeroica();
                break;
            case TipoHabilidadActiva.PurgaSagrada:
                UsarPurgaSagrada();
                break;
        }
    }

    private void UsarLluviaDeGolpes()
    {
        if (!PuedeUsarHabilidad(TipoHabilidadActiva.LluviaDeGolpes))
        {
            RefrescarUI();
            return;
        }

        double dpsTotal = gameManager.ObtenerDpsAutomaticoTotalActual();
        double dañoTotal = dpsTotal * lluviaSegundosDps;

        gameManager.InfligirDañoDesdeHabilidad(dañoTotal, true);

        // Descarga Real: además del estallido de DPS, lanza N golpes de clic reales (batcheados).
        int golpesReales = ObtenerGolpesRealesLluvia();
        if (golpesReales > 0)
            gameManager.LanzarGolpesDeClicReales(golpesReales);

        lluviaCooldownFinalUtcTicks = DateTime.UtcNow.AddSeconds(lluviaCooldown * gameManager.ObtenerFactorCooldownHabilidad(TipoHabilidadActiva.LluviaDeGolpes)).Ticks;

        RefrescarUI();

        gameManager.GuardarPartida();

        Debug.Log($"Lluvia de Golpes usada. Daño: {gameManager.FormatearNumero(dañoTotal)} + {golpesReales} golpes reales.");
    }

    // Descarga Real: nº de golpes de clic reales que lanza la Lluvia (aditivo, gate 5 + mejoras).
    public int ObtenerGolpesRealesLluvia()
    {
        if (GestorInvestigacion.Instance == null) return 0;
        double n = GestorInvestigacion.Instance.ObtenerReduccion(
            TipoEfectoInvestigacion.LluviaGolpesReales, TipoHabilidadActiva.LluviaDeGolpes, filtrarHabilidad: true);
        return Mathf.Max(0, Mathf.RoundToInt((float)n));
    }

    private void UsarGolpeCriticoGarantizado()
    {
        if (!PuedeUsarHabilidad(TipoHabilidadActiva.GolpeCriticoGarantizado))
        {
            RefrescarUI();
            return;
        }

        DateTime ahora = DateTime.UtcNow;

        golpeCriticoEfectoFinalUtcTicks = ahora.AddSeconds(ObtenerEfectoTotal(TipoHabilidadActiva.GolpeCriticoGarantizado)).Ticks;
        golpeCriticoCooldownFinalUtcTicks = ahora.AddSeconds(golpeCriticoCooldown * gameManager.ObtenerFactorCooldownHabilidad(TipoHabilidadActiva.GolpeCriticoGarantizado)).Ticks;

        RefrescarUI();

        gameManager.GuardarPartida();

        Debug.Log("Golpe Crítico Garantizado activado.");
    }

    public bool DebeForzarCriticoClick()
    {
        return ObtenerEfectoRestante(TipoHabilidadActiva.GolpeCriticoGarantizado) > 0f;
    }

    // Golpe Crítico – Filo Amplificado: +daño crítico (aditivo al multiplicador) mientras el
    // efecto está activo. El llamante solo lo aplica en la rama de crítico forzado.
    public double ObtenerBonusDanoCriticoGolpeCritico()
    {
        if (GestorInvestigacion.Instance == null) return 0.0;
        return GestorInvestigacion.Instance.ObtenerReduccion(
            TipoEfectoInvestigacion.DanoCriticoDuranteEfecto, TipoHabilidadActiva.GolpeCriticoGarantizado, filtrarHabilidad: true);
    }

    // Golpe Crítico – Doble Filo: probabilidad (0..1) de que un crítico vuelva a critear una
    // vez más durante el efecto. Sin encadenar (un único re-crit por clic).
    public double ObtenerProbReCriticoGolpeCritico()
    {
        if (GestorInvestigacion.Instance == null) return 0.0;
        return GestorInvestigacion.Instance.ObtenerReduccion(
            TipoEfectoInvestigacion.ReCriticoDuranteEfecto, TipoHabilidadActiva.GolpeCriticoGarantizado, filtrarHabilidad: true);
    }

    private void UsarHackeoDeSistemas()
    {
        if (!PuedeUsarHabilidad(TipoHabilidadActiva.HackeoDeSistemas))
        {
            RefrescarUI();
            return;
        }

        DateTime ahora = DateTime.UtcNow;

        hackeoEfectoFinalUtcTicks = ahora.AddSeconds(ObtenerEfectoTotal(TipoHabilidadActiva.HackeoDeSistemas)).Ticks;
        hackeoCooldownFinalUtcTicks = ahora.AddSeconds(hackeoCooldown * gameManager.ObtenerFactorCooldownHabilidad(TipoHabilidadActiva.HackeoDeSistemas)).Ticks;
        hackeoStacksActuales = 0;

        RefrescarUI();

        gameManager.GuardarPartida();

        Debug.Log("Hackeo de Sistemas activado.");
    }
    // Multiplicador de daño del Hackeo YA mejorado por Investigación (Exploit Profundo,
    // aditivo per-habilidad: cada nodo completo dobla el bonus → 1.5, 2, 3, 5…). Es el
    // valor "potencial" que enseña la tarjeta; el efecto real solo se aplica activo.
    public double ObtenerMultiplicadorDanoHackeo()
    {
        double bonusInvestigacion = 0.0;
        if (GestorInvestigacion.Instance != null)
            bonusInvestigacion = GestorInvestigacion.Instance.ObtenerReduccion(
                TipoEfectoInvestigacion.BonusDanoRecibidoHackeo, TipoHabilidadActiva.HackeoDeSistemas, filtrarHabilidad: true);

        return hackeoMultiplicadorDañoRecibido + bonusInvestigacion;
    }

    public double ObtenerMultiplicadorDañoRecibidoEnemigo()
    {
        if (ObtenerEfectoRestante(TipoHabilidadActiva.HackeoDeSistemas) > 0f)
        {
            double m = ObtenerMultiplicadorDanoHackeo();
            // Cascada de Fallos: la vulnerabilidad multiplica el AUMENTO del Hackeo (M−1),
            // subiendo con los clics apilados hasta V_max.
            return 1.0 + ObtenerFactorVulnerabilidadHackeo() * (m - 1.0);
        }

        return 1.0;
    }

    // Factor de vulnerabilidad del Hackeo (Cascada de Fallos): rampa lineal de 1 → V_max
    // según los clics apilados. V_max = 2^(niveles de Cascada) → gate ×2, luego ×4, ×8…
    // Niveles de Cascada de Fallos invertidos (0 = mecánica no desbloqueada).
    private double ObtenerNivelesCascada()
    {
        if (GestorInvestigacion.Instance == null) return 0.0;
        return GestorInvestigacion.Instance.ObtenerReduccion(
            TipoEfectoInvestigacion.VulnerabilidadApilable, TipoHabilidadActiva.HackeoDeSistemas, filtrarHabilidad: true);
    }

    // ¿Está desbloqueada la Cascada de Fallos (mecánica de stacks del Hackeo)?
    public bool CascadaDesbloqueada() => ObtenerNivelesCascada() > 0.0;

    // Tope de vulnerabilidad V_max: cuánto multiplica el aumento del Hackeo a full stacks.
    public double ObtenerTopeVulnerabilidadHackeo()
    {
        double niveles = ObtenerNivelesCascada();
        return niveles <= 0.0 ? 1.0 : System.Math.Pow(2.0, niveles);
    }

    public double ObtenerFactorVulnerabilidadHackeo()
    {
        double vMax = ObtenerTopeVulnerabilidadHackeo();
        if (vMax <= 1.0) return 1.0;

        int tope = Mathf.Max(1, hackeoClicksParaTope);
        float t = Mathf.Clamp01(hackeoStacksActuales / (float)tope);
        return 1.0 + (vMax - 1.0) * t;
    }

    private void UsarMarcaDeRecompensa()
    {
        if (!PuedeUsarHabilidad(TipoHabilidadActiva.MarcaDeRecompensa))
        {
            RefrescarUI();
            return;
        }

        DateTime ahora = DateTime.UtcNow;

        marcaEfectoFinalUtcTicks = ahora.AddSeconds(ObtenerEfectoTotal(TipoHabilidadActiva.MarcaDeRecompensa)).Ticks;
        marcaCooldownFinalUtcTicks = ahora.AddSeconds(marcaCooldown * gameManager.ObtenerFactorCooldownHabilidad(TipoHabilidadActiva.MarcaDeRecompensa)).Ticks;

        RefrescarUI();

        gameManager.GuardarPartida();

        Debug.Log("Marca de Recompensa activada.");
    }

    // Multiplicador de oro de la Marca YA mejorado por Investigación (Botín Ampliado,
    // multiplicativo: cada nodo completo ×2). Es el valor "potencial" de la tarjeta; el
    // efecto real solo se aplica mientras la Marca está activa.
    public double ObtenerMultiplicadorOroMarca(bool esBoss)
    {
        double baseMarca = esBoss ? marcaMultiplicadorOroBoss : marcaMultiplicadorOroNormal;

        double factor = 1.0;
        if (GestorInvestigacion.Instance != null)
            factor = GestorInvestigacion.Instance.ObtenerFactor(TipoEfectoInvestigacion.MultiplicadorOroMarca);

        return baseMarca * factor;
    }

    public double ObtenerMultiplicadorOroPorMuerte(bool esBoss)
    {
        if (ObtenerEfectoRestante(TipoHabilidadActiva.MarcaDeRecompensa) <= 0f)
            return 1.0;

        return ObtenerMultiplicadorOroMarca(esBoss);
    }

    // Oro Crítico: multiplicador de oro si una muerte durante la Marca saca botín crítico.
    // El FACTOR sube con la Investigación (gate ×10, cada nodo lo dobla); la probabilidad es
    // fija (marcaProbBotinCritico). Devuelve 1.0 si no procede o no acierta.
    // Factor de oro del botín crítico (×10 gate, dobla por nodo). 1.0 = no desbloqueado.
    public double ObtenerFactorBotinCriticoMarca()
    {
        if (GestorInvestigacion.Instance == null) return 1.0;
        return GestorInvestigacion.Instance.ObtenerFactor(TipoEfectoInvestigacion.OroCriticoMarca);
    }

    // Probabilidad de botín crítico (0 si no está desbloqueado el Oro Crítico).
    public double ObtenerProbBotinCriticoMarca()
    {
        return ObtenerFactorBotinCriticoMarca() > 1.0 ? marcaProbBotinCritico : 0.0;
    }

    public double IntentarBotinCriticoMarca()
    {
        if (ObtenerEfectoRestante(TipoHabilidadActiva.MarcaDeRecompensa) <= 0f)
            return 1.0;

        double factor = ObtenerFactorBotinCriticoMarca();
        if (factor <= 1.0) return 1.0;   // sin gate = no desbloqueado

        if (UnityEngine.Random.value < marcaProbBotinCritico)
            return factor;

        return 1.0;
    }

    // Probabilidad de que un enemigo sea "de oro" durante la Marca (0 si no desbloqueado).
    public double ObtenerProbEnemigoOro()
    {
        if (GestorInvestigacion.Instance == null) return 0.0;
        return GestorInvestigacion.Instance.ObtenerReduccion(
            TipoEfectoInvestigacion.EnemigoOroEspecial, TipoHabilidadActiva.MarcaDeRecompensa, filtrarHabilidad: true);
    }

    // Objetivo de Valor: ¿el próximo enemigo (durante la Marca) es "de oro"? Prob = Investigación.
    public bool IntentarGenerarEnemigoOro()
    {
        if (ObtenerEfectoRestante(TipoHabilidadActiva.MarcaDeRecompensa) <= 0f)
            return false;

        double prob = ObtenerProbEnemigoOro();
        return prob > 0.0 && UnityEngine.Random.value < prob;
    }

    // Objetivo de Valor: multiplicador de oro de un enemigo "de oro" al morir.
    public double ObtenerFactorEnemigoOro()
    {
        return marcaFactorEnemigoOro;
    }

    private void UsarSobrecargaHeroica()
    {
        if (!PuedeUsarHabilidad(TipoHabilidadActiva.SobrecargaHeroica))
        {
            RefrescarUI();
            return;
        }

        DateTime ahora = DateTime.UtcNow;

        sobrecargaEfectoFinalUtcTicks = ahora.AddSeconds(ObtenerEfectoTotal(TipoHabilidadActiva.SobrecargaHeroica)).Ticks;
        sobrecargaCooldownFinalUtcTicks = ahora.AddSeconds(sobrecargaCooldown * gameManager.ObtenerFactorCooldownHabilidad(TipoHabilidadActiva.SobrecargaHeroica)).Ticks;
        sobrecargaCargasActuales = ObtenerCargasInicialesSobrecarga();

        RefrescarUI();

        gameManager.GuardarPartida();

        Debug.Log("Sobrecarga Heroica activada.");
    }

    // Cargas con las que ARRANCA la Sobrecarga (Arranque en Caliente, aditivo per-habilidad).
    // 0 si no se ha investigado; se acota al tope de cargas efectivo.
    public int ObtenerCargasInicialesSobrecarga()
    {
        double inicial = 0.0;
        if (GestorInvestigacion.Instance != null)
            inicial = GestorInvestigacion.Instance.ObtenerReduccion(
                TipoEfectoInvestigacion.CargasInicialesSobrecarga, TipoHabilidadActiva.SobrecargaHeroica, filtrarHabilidad: true);

        return Mathf.Clamp(Mathf.RoundToInt((float)inicial), 0, ObtenerCargasMaximasSobrecarga());
    }

    public void RegistrarClickParaSobrecarga()
    {
        if (ObtenerEfectoRestante(TipoHabilidadActiva.SobrecargaHeroica) <= 0f)
            return;

        if (sobrecargaCargasActuales >= ObtenerCargasMaximasSobrecarga())
            return;

        sobrecargaCargasActuales++;

        RefrescarUI();
    }

    // Cascada de Fallos: cada clic durante el Hackeo apila una "carga" de vulnerabilidad,
    // hasta hackeoClicksParaTope. Refresca la UI para ver el contador subir (como Sobrecarga).
    public void RegistrarGolpeParaHackeo()
    {
        if (ObtenerEfectoRestante(TipoHabilidadActiva.HackeoDeSistemas) <= 0f)
            return;

        if (hackeoStacksActuales >= hackeoClicksParaTope)
            return;

        hackeoStacksActuales++;

        RefrescarUI();
    }

    // Versiones BATCHEADAS para la Descarga Real de la Lluvia: apilan N clics de golpe
    // (con tope) en vez de llamar N veces al registrador de un clic.
    public void RegistrarClicksParaSobrecarga(int cantidad)
    {
        if (cantidad <= 0)
            return;

        if (ObtenerEfectoRestante(TipoHabilidadActiva.SobrecargaHeroica) <= 0f)
            return;

        int max = ObtenerCargasMaximasSobrecarga();
        if (sobrecargaCargasActuales >= max)
            return;

        sobrecargaCargasActuales = Mathf.Min(max, sobrecargaCargasActuales + cantidad);
        RefrescarUI();
    }

    public void RegistrarGolpesParaHackeo(int cantidad)
    {
        if (cantidad <= 0)
            return;

        if (ObtenerEfectoRestante(TipoHabilidadActiva.HackeoDeSistemas) <= 0f)
            return;

        if (hackeoStacksActuales >= hackeoClicksParaTope)
            return;

        hackeoStacksActuales = Mathf.Min(hackeoClicksParaTope, hackeoStacksActuales + cantidad);

        RefrescarUI();
    }

    private void UsarPurgaSagrada()
    {
        if (!EstaDesbloqueada(TipoHabilidadActiva.PurgaSagrada))
        {
            RefrescarUI();
            return;
        }

        if (popupPurgaSagrada == null)
            popupPurgaSagrada = FindAnyObjectByType<UIPopupPurgaSagrada>();

        if (popupPurgaSagrada != null)
        {
            popupPurgaSagrada.Abrir();
        }
        else
        {
            Debug.LogWarning("No se encontró UIPopupPurgaSagrada. No se puede abrir el popup de Purga.");
        }

        RefrescarUI();
    }

    public double ObtenerMultiplicadorDpsTemporal()
    {
        if (ObtenerEfectoRestante(TipoHabilidadActiva.SobrecargaHeroica) <= 0f)
            return 1.0;

        int cargasSeguras = Mathf.Clamp(sobrecargaCargasActuales, 0, ObtenerCargasMaximasSobrecarga());

        return 1.0 + (cargasSeguras * ObtenerBonusPorClickSobrecarga());
    }

    // Tope de cargas EFECTIVO = base + niveles del árbol de Investigación (Cargas de
    // Núcleos, aditivo per-habilidad). Cada nodo completo dobla el tope (100→200→400…).
    public int ObtenerCargasMaximasSobrecarga()
    {
        double extra = 0.0;
        if (GestorInvestigacion.Instance != null)
            extra = GestorInvestigacion.Instance.ObtenerReduccion(
                TipoEfectoInvestigacion.CargasMaxSobrecarga, TipoHabilidadActiva.SobrecargaHeroica, filtrarHabilidad: true);

        return sobrecargaCargasMaximas + Mathf.Max(0, Mathf.RoundToInt((float)extra));
    }

    // DPS por carga EFECTIVO = base + niveles del árbol (Cada Golpe Cuenta, aditivo
    // per-habilidad). Cada nodo completo dobla el %/carga (1%→2%→4%…).
    public double ObtenerBonusPorClickSobrecarga()
    {
        double extra = 0.0;
        if (GestorInvestigacion.Instance != null)
            extra = GestorInvestigacion.Instance.ObtenerReduccion(
                TipoEfectoInvestigacion.BonusClickSobrecarga, TipoHabilidadActiva.SobrecargaHeroica, filtrarHabilidad: true);

        return sobrecargaBonusPorClick + Math.Max(0.0, extra);
    }

    public bool EstaDesbloqueada(TipoHabilidadActiva tipo)
    {
        if (desbloquearTodasParaProbar)
            return true;

        if (gameManager == null)
            return false;

        return gameManager.HabilidadActivaDesbloqueada(tipo);
    }

    public bool PuedeUsarHabilidad(TipoHabilidadActiva tipo)
    {
        if (gameManager == null)
            return false;

        if (!EstaDesbloqueada(tipo))
            return false;

        if (!gameManager.HayEnemigoVivo())
            return false;

        switch (tipo)
        {
            case TipoHabilidadActiva.LluviaDeGolpes:
                return !EstaEnCooldown(tipo) &&
                       gameManager.ObtenerDpsAutomaticoTotalActual() > 0;

            case TipoHabilidadActiva.GolpeCriticoGarantizado:
                return !EstaEnCooldown(tipo) &&
                       !EstaEfectoActivo(tipo);

            case TipoHabilidadActiva.HackeoDeSistemas:
                return !EstaEnCooldown(tipo) &&
                    !EstaEfectoActivo(tipo);

            case TipoHabilidadActiva.MarcaDeRecompensa:
                return !EstaEnCooldown(tipo) &&
                    !EstaEfectoActivo(tipo);

            case TipoHabilidadActiva.SobrecargaHeroica:
                return !EstaEnCooldown(tipo) &&
                    !EstaEfectoActivo(tipo) &&
                    gameManager.ObtenerDpsAutomaticoTotalBase() > 0;

            case TipoHabilidadActiva.PurgaSagrada:
                return true;

            default:
                return false;
        }
    }

    public bool EstaEnCooldown(TipoHabilidadActiva tipo)
    {
        return ObtenerCooldownRestante(tipo) > 0f;
    }

    public bool EstaEfectoActivo(TipoHabilidadActiva tipo)
    {
        return ObtenerEfectoRestante(tipo) > 0f;
    }

    // true si la recompensa "habilidad aleatoria" tiene alguna candidata desbloqueada
    // (no Purga). Consulta SIN efectos: sirve para prever su fallback a Oro (icono).
    public bool HayHabilidadGratisCandidata()
    {
        for (int i = 0; i < habilidadesAMostrar.Count; i++)
        {
            TipoHabilidadActiva tipo = habilidadesAMostrar[i];
            if (tipo == TipoHabilidadActiva.PurgaSagrada) continue;
            if (EstaDesbloqueada(tipo)) return true;
        }
        return false;
    }

    // Recompensa "activar habilidad aleatoria" (popup fugaz de atención): elige una
    // habilidad DESBLOQUEADA (excluye la Purga Sagrada, que es de prestigio) y la
    // lanza GRATIS: ignora el cooldown que tuviera y NO deja el suyo al terminar
    // (#54: no la activó el jugador, así que no paga enfriamiento — vuelve a estar
    // lista en cuanto acaba el efecto). Prueba varias por si alguna no es usable
    // ahora mismo (sin enemigo vivo, efecto ya activo, etc.). Devuelve el nombre de
    // la habilidad activada, o null si no pudo activar ninguna (el que llama hace
    // fallback a otra recompensa).
    public string ActivarHabilidadAleatoriaGratis()
    {
        List<TipoHabilidadActiva> candidatas = new List<TipoHabilidadActiva>();
        for (int i = 0; i < habilidadesAMostrar.Count; i++)
        {
            TipoHabilidadActiva tipo = habilidadesAMostrar[i];
            if (tipo == TipoHabilidadActiva.PurgaSagrada) continue;
            if (EstaDesbloqueada(tipo)) candidatas.Add(tipo);
        }
        if (candidatas.Count == 0) return null;

        // Barajado Fisher-Yates para no favorecer siempre la misma.
        for (int i = candidatas.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            TipoHabilidadActiva tmp = candidatas[i];
            candidatas[i] = candidatas[j];
            candidatas[j] = tmp;
        }

        for (int i = 0; i < candidatas.Count; i++)
        {
            TipoHabilidadActiva tipo = candidatas[i];
            ForzarCooldownListo(tipo);
            if (PuedeUsarHabilidad(tipo))
            {
                UsarHabilidad(tipo);
                // Usar…() acaba de poner el cooldown completo: se limpia para que
                // la activación regalada no lo cobre. Mientras el efecto dura, el
                // re-uso sigue bloqueado por EstaEfectoActivo; el guardado que
                // persiste este estado lo hace el popup justo después de otorgar.
                ForzarCooldownListo(tipo);
                RefrescarUI();
                return ObtenerNombre(tipo);
            }
        }
        return null;
    }

    // Pone el cooldown de la habilidad "listo" (fin en el pasado) para una activación gratis.
    private void ForzarCooldownListo(TipoHabilidadActiva tipo)
    {
        switch (tipo)
        {
            case TipoHabilidadActiva.LluviaDeGolpes: lluviaCooldownFinalUtcTicks = 0; break;
            case TipoHabilidadActiva.GolpeCriticoGarantizado: golpeCriticoCooldownFinalUtcTicks = 0; break;
            case TipoHabilidadActiva.HackeoDeSistemas: hackeoCooldownFinalUtcTicks = 0; break;
            case TipoHabilidadActiva.MarcaDeRecompensa: marcaCooldownFinalUtcTicks = 0; break;
            case TipoHabilidadActiva.SobrecargaHeroica: sobrecargaCooldownFinalUtcTicks = 0; break;
        }
    }

    public string ObtenerNombre(TipoHabilidadActiva tipo)
    {
        switch (tipo)
        {
            case TipoHabilidadActiva.LluviaDeGolpes:
                return "Lluvia de Golpes";

            case TipoHabilidadActiva.GolpeCriticoGarantizado:
                return "Golpe Crítico Garantizado";

            case TipoHabilidadActiva.HackeoDeSistemas:
                return "Hackeo de Sistemas";

            case TipoHabilidadActiva.MarcaDeRecompensa:
                return "Marca de Recompensa";

            case TipoHabilidadActiva.SobrecargaHeroica:
                return "Sobrecarga Heroica";

            case TipoHabilidadActiva.PurgaSagrada:
                return "Purga Sagrada";

            default:
                return "Habilidad";
        }
    }

    public string ObtenerDescripcion(TipoHabilidadActiva tipo)
    {
        switch (tipo)
        {
            case TipoHabilidadActiva.LluviaDeGolpes:
            {
                string desc = $"Inflige daño instantáneo equivalente a {lluviaSegundosDps:0} segundos de tu DPS total.";
                int golpes = ObtenerGolpesRealesLluvia();
                if (golpes > 0)
                    desc += $" Además lanza {golpes} golpes de clic reales.";
                return desc;
            }

            case TipoHabilidadActiva.GolpeCriticoGarantizado:
            {
                string desc = "Todos tus clicks son críticos mientras dura.";
                double bonusCrit = ObtenerBonusDanoCriticoGolpeCritico();
                if (bonusCrit > 0)
                    desc += $" Daño crítico +{bonusCrit * 100:0}%.";
                double probRe = ObtenerProbReCriticoGolpeCritico();
                if (probRe > 0)
                    desc += $" {probRe * 100:0}% de re-crítico.";
                return desc;
            }

            case TipoHabilidadActiva.HackeoDeSistemas:
            {
                string desc = $"El enemigo recibe +{(ObtenerMultiplicadorDanoHackeo() - 1.0) * 100:0}% del daño que le infliges.";
                if (CascadaDesbloqueada())
                    desc += $" Sube al clicar hasta ×{ObtenerTopeVulnerabilidadHackeo():0.##} ese aumento ({hackeoClicksParaTope} clics).";
                return desc;
            }

            case TipoHabilidadActiva.MarcaDeRecompensa:
            {
                string desc = $"Enemigos x{ObtenerMultiplicadorOroMarca(false):0} oro y bosses x{ObtenerMultiplicadorOroMarca(true):0}.";
                double factorBotin = ObtenerFactorBotinCriticoMarca();
                if (factorBotin > 1.0)
                    desc += $" {marcaProbBotinCritico * 100:0}% de botín crítico (×{factorBotin:0}).";
                double probOro = ObtenerProbEnemigoOro();
                if (probOro > 0)
                    desc += $" {probOro * 100:0}% de enemigo de oro (×{marcaFactorEnemigoOro:0}).";
                return desc;
            }

            case TipoHabilidadActiva.SobrecargaHeroica:
            {
                string desc = $"Cada click aumenta el DPS un {(ObtenerBonusPorClickSobrecarga() * 100):0}% hasta +{(ObtenerCargasMaximasSobrecarga() * ObtenerBonusPorClickSobrecarga() * 100):0}%.";
                int inicial = ObtenerCargasInicialesSobrecarga();
                if (inicial > 0)
                    desc += $" Empiezas con {inicial} cargas.";
                return desc;
            }
            
            case TipoHabilidadActiva.PurgaSagrada:
                return "Eva abre el velo y limpia el mundo corrupto. Reinicia la run para obtener Esquirlas Sagradas permanentes.";

            default:
                return "Próximamente.";
        }
    }

    public string ObtenerEstado(TipoHabilidadActiva tipo)
    {
        if (gameManager == null)
            return "";

        if (!EstaDesbloqueada(tipo))
            return "";

        switch (tipo)
        {
            case TipoHabilidadActiva.LluviaDeGolpes:
                // Es daño instantáneo, no tiene duración activa.
                // El cooldown ya aparece en el botón.
                return "";

            case TipoHabilidadActiva.GolpeCriticoGarantizado:
            {
                float efectoRestante = ObtenerEfectoRestante(tipo);

                if (efectoRestante > 0f)
                    return $"Activo: {FormatearTiempo(efectoRestante)}";

                return "";
            }

            case TipoHabilidadActiva.HackeoDeSistemas:
            {
                float efectoRestante = ObtenerEfectoRestante(tipo);

                if (efectoRestante > 0f)
                {
                    double bonusDano = (ObtenerMultiplicadorDañoRecibidoEnemigo() - 1.0) * 100.0;
                    return $"Activo: {FormatearTiempo(efectoRestante)} | +{bonusDano:0}% daño";
                }

                return "";
            }

            case TipoHabilidadActiva.MarcaDeRecompensa:
            {
                float efectoRestante = ObtenerEfectoRestante(tipo);

                if (efectoRestante > 0f)
                    return $"Activo: {FormatearTiempo(efectoRestante)}";

                return "";
            }

            case TipoHabilidadActiva.SobrecargaHeroica:
            {
                float efectoRestante = ObtenerEfectoRestante(tipo);

                if (efectoRestante > 0f)
                {
                    double bonusActual = sobrecargaCargasActuales * ObtenerBonusPorClickSobrecarga() * 100.0;
                    return $"Activo: {FormatearTiempo(efectoRestante)} | +{bonusActual:0}% DPS";
                }

                return "";
            }

            case TipoHabilidadActiva.PurgaSagrada:
            {
                long esquirlas = gameManager.CalcularEsquirlasGanadasPorPurga();

                if (esquirlas <= 0)
                    return $"Piso {gameManager.ObtenerPisoMinimoEsquirlasSagradas()} requerido";

                return $"+{esquirlas} Esquirlas";
            }

            default:
                return "";
        }
    }

    public string ObtenerTextoBoton(TipoHabilidadActiva tipo)
    {
        if (!EstaDesbloqueada(tipo))
            return "BLOQ.";

        if (tipo == TipoHabilidadActiva.PurgaSagrada && PuedeUsarHabilidad(tipo))
            return "PURGAR";

        if (PuedeUsarHabilidad(tipo))
            return "USAR";

        switch (tipo)
        {
            case TipoHabilidadActiva.LluviaDeGolpes:
            {
                float cooldownRestante = ObtenerCooldownRestante(tipo);

                if (cooldownRestante > 0f)
                    return FormatearTiempo(cooldownRestante);

                if (gameManager == null)
                    return "--";

                if (gameManager.ObtenerDpsAutomaticoTotalActual() <= 0)
                    return "SIN DPS";

                return "NO LISTA";
            }

            case TipoHabilidadActiva.GolpeCriticoGarantizado:
            {
                float efectoRestante = ObtenerEfectoRestante(tipo);

                if (efectoRestante > 0f)
                    return $"ACTIVA {FormatearTiempo(efectoRestante)}";

                float cooldownRestante = ObtenerCooldownRestante(tipo);

                if (cooldownRestante > 0f)
                    return FormatearTiempo(cooldownRestante);

                return "NO LISTA";
            }

            case TipoHabilidadActiva.HackeoDeSistemas:
            {
                float efectoRestante = ObtenerEfectoRestante(tipo);

                if (efectoRestante > 0f)
                {
                    // Con Cascada desbloqueada muestra los stacks (como la Sobrecarga sus cargas).
                    if (CascadaDesbloqueada())
                        return $"{hackeoStacksActuales}/{hackeoClicksParaTope} · {FormatearTiempo(efectoRestante)}";

                    return $"ACTIVA {FormatearTiempo(efectoRestante)}";
                }

                float cooldownRestante = ObtenerCooldownRestante(tipo);

                if (cooldownRestante > 0f)
                    return FormatearTiempo(cooldownRestante);

                return "NO LISTA";
            }

            case TipoHabilidadActiva.MarcaDeRecompensa:
            {
                float efectoRestante = ObtenerEfectoRestante(tipo);

                if (efectoRestante > 0f)
                    return $"ACTIVA {FormatearTiempo(efectoRestante)}";

                float cooldownRestante = ObtenerCooldownRestante(tipo);

                if (cooldownRestante > 0f)
                    return FormatearTiempo(cooldownRestante);

                return "NO LISTA";
            }

            case TipoHabilidadActiva.SobrecargaHeroica:
            {
                float efectoRestante = ObtenerEfectoRestante(tipo);

                if (efectoRestante > 0f)
                    return $"{sobrecargaCargasActuales}/{ObtenerCargasMaximasSobrecarga()} · {FormatearTiempo(efectoRestante)}";

                float cooldownRestante = ObtenerCooldownRestante(tipo);

                if (cooldownRestante > 0f)
                    return FormatearTiempo(cooldownRestante);

                return "NO LISTA";
            }

            default:
                return "--";
        }
    }

    public void RefrescarUI()
    {
        for (int i = 0; i < botonesHabilidades.Count; i++)
        {
            if (botonesHabilidades[i] != null)
                botonesHabilidades[i].Actualizar();
        }
    }

    public void CargarDesdeSaveData(SaveData data)
    {
        if (data == null || data.habilidadesActivas == null)
            return;

        lluviaCooldownFinalUtcTicks = 0;

        golpeCriticoCooldownFinalUtcTicks = 0;
        golpeCriticoEfectoFinalUtcTicks = 0;

        hackeoCooldownFinalUtcTicks = 0;
        hackeoEfectoFinalUtcTicks = 0;
        hackeoStacksActuales = 0;

        marcaCooldownFinalUtcTicks = 0;
        marcaEfectoFinalUtcTicks = 0;

        sobrecargaCooldownFinalUtcTicks = 0;
        sobrecargaEfectoFinalUtcTicks = 0;
        sobrecargaCargasActuales = 0;

        for (int i = 0; i < data.habilidadesActivas.Count; i++)
        {
            ActiveSkillCooldownSaveData habilidadGuardada = data.habilidadesActivas[i];

            if (habilidadGuardada == null)
                continue;

            switch (habilidadGuardada.tipoHabilidad)
            {
                case TipoHabilidadActiva.LluviaDeGolpes:
                    lluviaCooldownFinalUtcTicks = habilidadGuardada.cooldownFinalUtcTicks;
                    break;

                case TipoHabilidadActiva.GolpeCriticoGarantizado:
                    golpeCriticoCooldownFinalUtcTicks = habilidadGuardada.cooldownFinalUtcTicks;
                    golpeCriticoEfectoFinalUtcTicks = habilidadGuardada.efectoFinalUtcTicks;
                    break;

                case TipoHabilidadActiva.HackeoDeSistemas:
                    hackeoCooldownFinalUtcTicks = habilidadGuardada.cooldownFinalUtcTicks;
                    hackeoEfectoFinalUtcTicks = habilidadGuardada.efectoFinalUtcTicks;
                    break;

                case TipoHabilidadActiva.MarcaDeRecompensa:
                    marcaCooldownFinalUtcTicks = habilidadGuardada.cooldownFinalUtcTicks;
                    marcaEfectoFinalUtcTicks = habilidadGuardada.efectoFinalUtcTicks;
                    break;

                case TipoHabilidadActiva.SobrecargaHeroica:
                    sobrecargaCooldownFinalUtcTicks = habilidadGuardada.cooldownFinalUtcTicks;
                    sobrecargaEfectoFinalUtcTicks = habilidadGuardada.efectoFinalUtcTicks;
                    sobrecargaCargasActuales = habilidadGuardada.cargas;
                    break;
            }
        }

        LimpiarTiemposTerminados();
        RefrescarUI();
    }

    public void ResetearEstadoPorPurga()
    {
        lluviaCooldownFinalUtcTicks = 0;

        golpeCriticoCooldownFinalUtcTicks = 0;
        golpeCriticoEfectoFinalUtcTicks = 0;

        hackeoCooldownFinalUtcTicks = 0;
        hackeoEfectoFinalUtcTicks = 0;
        hackeoStacksActuales = 0;

        marcaCooldownFinalUtcTicks = 0;
        marcaEfectoFinalUtcTicks = 0;

        sobrecargaCooldownFinalUtcTicks = 0;
        sobrecargaEfectoFinalUtcTicks = 0;
        sobrecargaCargasActuales = 0;

        RefrescarUI();

        Debug.Log("Habilidades activas reseteadas por Purga Sagrada.");
    }

    public void EscribirEnSaveData(SaveData data)
    {
        if (data == null)
            return;

        if (data.habilidadesActivas == null)
            data.habilidadesActivas = new List<ActiveSkillCooldownSaveData>();

        data.habilidadesActivas.Clear();

        data.habilidadesActivas.Add(new ActiveSkillCooldownSaveData
        {
            tipoHabilidad = TipoHabilidadActiva.LluviaDeGolpes,
            cooldownFinalUtcTicks = lluviaCooldownFinalUtcTicks,
            efectoFinalUtcTicks = 0
        });

        data.habilidadesActivas.Add(new ActiveSkillCooldownSaveData
        {
            tipoHabilidad = TipoHabilidadActiva.GolpeCriticoGarantizado,
            cooldownFinalUtcTicks = golpeCriticoCooldownFinalUtcTicks,
            efectoFinalUtcTicks = golpeCriticoEfectoFinalUtcTicks
        });

        data.habilidadesActivas.Add(new ActiveSkillCooldownSaveData
        {
            tipoHabilidad = TipoHabilidadActiva.HackeoDeSistemas,
            cooldownFinalUtcTicks = hackeoCooldownFinalUtcTicks,
            efectoFinalUtcTicks = hackeoEfectoFinalUtcTicks
        });

        data.habilidadesActivas.Add(new ActiveSkillCooldownSaveData
        {
            tipoHabilidad = TipoHabilidadActiva.MarcaDeRecompensa,
            cooldownFinalUtcTicks = marcaCooldownFinalUtcTicks,
            efectoFinalUtcTicks = marcaEfectoFinalUtcTicks
        });

        data.habilidadesActivas.Add(new ActiveSkillCooldownSaveData
        {
            tipoHabilidad = TipoHabilidadActiva.SobrecargaHeroica,
            cooldownFinalUtcTicks = sobrecargaCooldownFinalUtcTicks,
            efectoFinalUtcTicks = sobrecargaEfectoFinalUtcTicks,
            cargas = sobrecargaCargasActuales
        });
    }

    public float ObtenerCooldownRestante(TipoHabilidadActiva tipo)
    {
        long cooldownFinalTicks = 0;

        switch (tipo)
        {
            case TipoHabilidadActiva.LluviaDeGolpes:
                cooldownFinalTicks = lluviaCooldownFinalUtcTicks;
                break;

            case TipoHabilidadActiva.GolpeCriticoGarantizado:
                cooldownFinalTicks = golpeCriticoCooldownFinalUtcTicks;
                break;

            case TipoHabilidadActiva.HackeoDeSistemas:
                cooldownFinalTicks = hackeoCooldownFinalUtcTicks;
                break;
            
            case TipoHabilidadActiva.MarcaDeRecompensa:
                cooldownFinalTicks = marcaCooldownFinalUtcTicks;
                break;

            case TipoHabilidadActiva.SobrecargaHeroica:
                cooldownFinalTicks = sobrecargaCooldownFinalUtcTicks;
                break;
        }

        if (cooldownFinalTicks <= 0)
            return 0f;

        DateTime fechaFinalCooldown = new DateTime(cooldownFinalTicks, DateTimeKind.Utc);
        TimeSpan restante = fechaFinalCooldown - DateTime.UtcNow;

        if (restante.TotalSeconds <= 0)
            return 0f;

        return (float)restante.TotalSeconds;
    }

    public float ObtenerEfectoRestante(TipoHabilidadActiva tipo)
    {
        long efectoFinalTicks = 0;

        switch (tipo)
        {
            case TipoHabilidadActiva.GolpeCriticoGarantizado:
                efectoFinalTicks = golpeCriticoEfectoFinalUtcTicks;
                break;

            case TipoHabilidadActiva.HackeoDeSistemas:
                efectoFinalTicks = hackeoEfectoFinalUtcTicks;
                break;

            case TipoHabilidadActiva.MarcaDeRecompensa:
                efectoFinalTicks = marcaEfectoFinalUtcTicks;
                break;

            case TipoHabilidadActiva.SobrecargaHeroica:
                efectoFinalTicks = sobrecargaEfectoFinalUtcTicks;
                break;
        }

        if (efectoFinalTicks <= 0)
            return 0f;

        DateTime fechaFinalEfecto = new DateTime(efectoFinalTicks, DateTimeKind.Utc);
        TimeSpan restante = fechaFinalEfecto - DateTime.UtcNow;

        if (restante.TotalSeconds <= 0)
            return 0f;

        return (float)restante.TotalSeconds;
    }

    public float ObtenerCooldownTotal(TipoHabilidadActiva tipo)
    {
        float baseCd;
        switch (tipo)
        {
            case TipoHabilidadActiva.LluviaDeGolpes: baseCd = lluviaCooldown; break;
            case TipoHabilidadActiva.GolpeCriticoGarantizado: baseCd = golpeCriticoCooldown; break;
            case TipoHabilidadActiva.HackeoDeSistemas: baseCd = hackeoCooldown; break;
            case TipoHabilidadActiva.MarcaDeRecompensa: baseCd = marcaCooldown; break;
            case TipoHabilidadActiva.SobrecargaHeroica: baseCd = sobrecargaCooldown; break;
            default: return 0f;
        }

        // Aplicamos la reduccion de los amuletos de CD para que la barra de la UI cuadre.
        if (gameManager != null && tipo != TipoHabilidadActiva.PurgaSagrada)
            baseCd *= gameManager.ObtenerFactorCooldownHabilidad(tipo);

        return baseCd;
    }

    // Duración BASE del efecto (valor serializado en el Inspector, sin Investigación).
    private float ObtenerDuracionBase(TipoHabilidadActiva tipo)
    {
        switch (tipo)
        {
            case TipoHabilidadActiva.GolpeCriticoGarantizado: return golpeCriticoDuracion;
            case TipoHabilidadActiva.HackeoDeSistemas: return hackeoDuracion;
            case TipoHabilidadActiva.MarcaDeRecompensa: return marcaDuracion;
            case TipoHabilidadActiva.SobrecargaHeroica: return sobrecargaDuracion;
            default: return 0f;
        }
    }

    // Duración EFECTIVA = base + segundos aditivos del árbol de Investigación
    // (nodos MasDuracionHabilidad filtrados por 'habilidadObjetivo'). Es la que usan
    // tanto la activación de la habilidad como la barra de progreso de la UI.
    public float ObtenerEfectoTotal(TipoHabilidadActiva tipo)
    {
        float duracion = ObtenerDuracionBase(tipo);

        if (duracion <= 0f)
            return 0f;

        if (GestorInvestigacion.Instance != null)
        {
            double extra = GestorInvestigacion.Instance.ObtenerReduccion(
                TipoEfectoInvestigacion.MasDuracionHabilidad, tipo, filtrarHabilidad: true);

            duracion += (float)extra;
        }

        return duracion;
    }
    public Sprite ObtenerIcono(TipoHabilidadActiva tipo)
    {
        switch (tipo)
        {
            case TipoHabilidadActiva.LluviaDeGolpes: return iconoLluviaDeGolpes;
            case TipoHabilidadActiva.GolpeCriticoGarantizado: return iconoGolpeCritico;
            case TipoHabilidadActiva.HackeoDeSistemas: return iconoHackeo;
            case TipoHabilidadActiva.MarcaDeRecompensa: return iconoMarcaRecompensa;
            case TipoHabilidadActiva.SobrecargaHeroica: return iconoSobrecarga;
            case TipoHabilidadActiva.PurgaSagrada: return iconoPurgaSagrada;
            default: return null;
        }
    }

    private void LimpiarTiemposTerminados()
    {
        if (lluviaCooldownFinalUtcTicks > 0 &&
            ObtenerCooldownRestante(TipoHabilidadActiva.LluviaDeGolpes) <= 0f)
        {
            lluviaCooldownFinalUtcTicks = 0;
        }

        if (golpeCriticoCooldownFinalUtcTicks > 0 &&
            ObtenerCooldownRestante(TipoHabilidadActiva.GolpeCriticoGarantizado) <= 0f)
        {
            golpeCriticoCooldownFinalUtcTicks = 0;
        }

        if (golpeCriticoEfectoFinalUtcTicks > 0 &&
            ObtenerEfectoRestante(TipoHabilidadActiva.GolpeCriticoGarantizado) <= 0f)
        {
            golpeCriticoEfectoFinalUtcTicks = 0;
        }

        if (hackeoCooldownFinalUtcTicks > 0 &&
    ObtenerCooldownRestante(TipoHabilidadActiva.HackeoDeSistemas) <= 0f)
        {
            hackeoCooldownFinalUtcTicks = 0;
        }

        if (hackeoEfectoFinalUtcTicks > 0 &&
            ObtenerEfectoRestante(TipoHabilidadActiva.HackeoDeSistemas) <= 0f)
        {
            hackeoEfectoFinalUtcTicks = 0;
            hackeoStacksActuales = 0;
        }

        if (marcaCooldownFinalUtcTicks > 0 &&
            ObtenerCooldownRestante(TipoHabilidadActiva.MarcaDeRecompensa) <= 0f)
        {
            marcaCooldownFinalUtcTicks = 0;
        }

        if (marcaEfectoFinalUtcTicks > 0 &&
            ObtenerEfectoRestante(TipoHabilidadActiva.MarcaDeRecompensa) <= 0f)
        {
            marcaEfectoFinalUtcTicks = 0;
        }

        if (sobrecargaCooldownFinalUtcTicks > 0 &&
            ObtenerCooldownRestante(TipoHabilidadActiva.SobrecargaHeroica) <= 0f)
        {
            sobrecargaCooldownFinalUtcTicks = 0;
        }

        if (sobrecargaEfectoFinalUtcTicks > 0 &&
            ObtenerEfectoRestante(TipoHabilidadActiva.SobrecargaHeroica) <= 0f)
        {
            sobrecargaEfectoFinalUtcTicks = 0;
            sobrecargaCargasActuales = 0;
        }
    }

    private string FormatearTiempo(float segundos)
    {
        int segundosEnteros = Mathf.CeilToInt(segundos);

        int minutos = segundosEnteros / 60;
        int segundosRestantes = segundosEnteros % 60;

        if (minutos > 0)
            return $"{minutos}:{segundosRestantes:00}";

        return $"{segundosRestantes}s";
    }
}