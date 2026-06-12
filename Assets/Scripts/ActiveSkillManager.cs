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

    [Header("Marca de Recompensa")]
    [SerializeField] private float marcaDuracion = 30f;
    [SerializeField] private float marcaCooldown = 240f;
    [SerializeField] private double marcaMultiplicadorOroNormal = 10.0;
    [SerializeField] private double marcaMultiplicadorOroBoss = 25.0;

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

        lluviaCooldownFinalUtcTicks = DateTime.UtcNow.AddSeconds(lluviaCooldown * gameManager.ObtenerFactorCooldownHabilidad(TipoHabilidadActiva.LluviaDeGolpes)).Ticks;

        RefrescarUI();

        gameManager.GuardarPartida();

        Debug.Log($"Lluvia de Golpes usada. Daño: {gameManager.FormatearNumero(dañoTotal)}");
    }

    private void UsarGolpeCriticoGarantizado()
    {
        if (!PuedeUsarHabilidad(TipoHabilidadActiva.GolpeCriticoGarantizado))
        {
            RefrescarUI();
            return;
        }

        DateTime ahora = DateTime.UtcNow;

        golpeCriticoEfectoFinalUtcTicks = ahora.AddSeconds(golpeCriticoDuracion).Ticks;
        golpeCriticoCooldownFinalUtcTicks = ahora.AddSeconds(golpeCriticoCooldown * gameManager.ObtenerFactorCooldownHabilidad(TipoHabilidadActiva.GolpeCriticoGarantizado)).Ticks;

        RefrescarUI();

        gameManager.GuardarPartida();

        Debug.Log("Golpe Crítico Garantizado activado.");
    }

    public bool DebeForzarCriticoClick()
    {
        return ObtenerEfectoRestante(TipoHabilidadActiva.GolpeCriticoGarantizado) > 0f;
    }
    private void UsarHackeoDeSistemas()
    {
        if (!PuedeUsarHabilidad(TipoHabilidadActiva.HackeoDeSistemas))
        {
            RefrescarUI();
            return;
        }

        DateTime ahora = DateTime.UtcNow;

        hackeoEfectoFinalUtcTicks = ahora.AddSeconds(hackeoDuracion).Ticks;
        hackeoCooldownFinalUtcTicks = ahora.AddSeconds(hackeoCooldown * gameManager.ObtenerFactorCooldownHabilidad(TipoHabilidadActiva.HackeoDeSistemas)).Ticks;

        RefrescarUI();

        gameManager.GuardarPartida();

        Debug.Log("Hackeo de Sistemas activado.");
    }
    public double ObtenerMultiplicadorDañoRecibidoEnemigo()
    {
        if (ObtenerEfectoRestante(TipoHabilidadActiva.HackeoDeSistemas) > 0f)
            return hackeoMultiplicadorDañoRecibido;

        return 1.0;
    }

    private void UsarMarcaDeRecompensa()
    {
        if (!PuedeUsarHabilidad(TipoHabilidadActiva.MarcaDeRecompensa))
        {
            RefrescarUI();
            return;
        }

        DateTime ahora = DateTime.UtcNow;

        marcaEfectoFinalUtcTicks = ahora.AddSeconds(marcaDuracion).Ticks;
        marcaCooldownFinalUtcTicks = ahora.AddSeconds(marcaCooldown * gameManager.ObtenerFactorCooldownHabilidad(TipoHabilidadActiva.MarcaDeRecompensa)).Ticks;

        RefrescarUI();

        gameManager.GuardarPartida();

        Debug.Log("Marca de Recompensa activada.");
    }

    public double ObtenerMultiplicadorOroPorMuerte(bool esBoss)
    {
        if (ObtenerEfectoRestante(TipoHabilidadActiva.MarcaDeRecompensa) <= 0f)
            return 1.0;

        return esBoss ? marcaMultiplicadorOroBoss : marcaMultiplicadorOroNormal;
    }

    private void UsarSobrecargaHeroica()
    {
        if (!PuedeUsarHabilidad(TipoHabilidadActiva.SobrecargaHeroica))
        {
            RefrescarUI();
            return;
        }

        DateTime ahora = DateTime.UtcNow;

        sobrecargaEfectoFinalUtcTicks = ahora.AddSeconds(sobrecargaDuracion).Ticks;
        sobrecargaCooldownFinalUtcTicks = ahora.AddSeconds(sobrecargaCooldown * gameManager.ObtenerFactorCooldownHabilidad(TipoHabilidadActiva.SobrecargaHeroica)).Ticks;
        sobrecargaCargasActuales = 0;

        RefrescarUI();

        gameManager.GuardarPartida();

        Debug.Log("Sobrecarga Heroica activada.");
    }

    public void RegistrarClickParaSobrecarga()
    {
        if (ObtenerEfectoRestante(TipoHabilidadActiva.SobrecargaHeroica) <= 0f)
            return;

        if (sobrecargaCargasActuales >= sobrecargaCargasMaximas)
            return;

        sobrecargaCargasActuales++;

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

        int cargasSeguras = Mathf.Clamp(sobrecargaCargasActuales, 0, sobrecargaCargasMaximas);

        return 1.0 + (cargasSeguras * sobrecargaBonusPorClick);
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
                return $"Inflige daño instantáneo equivalente a {lluviaSegundosDps:0} segundos de tu DPS total.";

            case TipoHabilidadActiva.GolpeCriticoGarantizado:
                return $"Durante {golpeCriticoDuracion:0} segundos, todos tus clicks son críticos.";

            case TipoHabilidadActiva.HackeoDeSistemas:
                return $"+{(hackeoMultiplicadorDañoRecibido - 1.0) * 100:0}% daño recibido durante {hackeoDuracion:0}s.";

            case TipoHabilidadActiva.MarcaDeRecompensa:
                return $"Durante {marcaDuracion:0}s, enemigos x{marcaMultiplicadorOroNormal:0} oro y bosses x{marcaMultiplicadorOroBoss:0}.";

            case TipoHabilidadActiva.SobrecargaHeroica:
                return $"Durante {sobrecargaDuracion:0}s, cada click aumenta el DPS un {(sobrecargaBonusPorClick * 100):0}% hasta +{(sobrecargaCargasMaximas * sobrecargaBonusPorClick * 100):0}%.";
            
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
                    return $"Activo: {FormatearTiempo(efectoRestante)}";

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
                    double bonusActual = sobrecargaCargasActuales * sobrecargaBonusPorClick * 100.0;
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
                    return $"ACTIVA {FormatearTiempo(efectoRestante)}";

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
                    return $"{sobrecargaCargasActuales}/{sobrecargaCargasMaximas} · {FormatearTiempo(efectoRestante)}";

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

    public float ObtenerEfectoTotal(TipoHabilidadActiva tipo)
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