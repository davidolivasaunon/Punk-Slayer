using System;
using System.Collections.Generic;
using UnityEngine;

public class ActiveSkillManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameManager gameManager;

    [Header("UI")]
    [SerializeField] private List<UIHabilidadActiva> botonesHabilidades = new List<UIHabilidadActiva>();

    [Header("Debug")]
    [SerializeField] private bool desbloquearTodasParaProbar = false;

    [Header("Lluvia de Golpes")]
    [SerializeField] private float lluviaSegundosDps = 30f;
    [SerializeField] private float lluviaCooldown = 300f;

    private long lluviaCooldownFinalUtcTicks = 0;
    private float temporizadorRefrescoUI = 0f;

    private void Reset()
    {
        gameManager = FindAnyObjectByType<GameManager>();
    }

    private void Awake()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();

        ConfigurarBotones();
    }

    private void Start()
    {
        RefrescarUI();
    }

    private void Update()
    {
        LimpiarCooldownsTerminados();

        temporizadorRefrescoUI += Time.deltaTime;

        if (temporizadorRefrescoUI >= 0.25f)
        {
            temporizadorRefrescoUI = 0f;
            RefrescarUI();
        }
    }

    private void ConfigurarBotones()
    {
        for (int i = 0; i < botonesHabilidades.Count; i++)
        {
            if (botonesHabilidades[i] != null)
                botonesHabilidades[i].Configurar(this);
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

        lluviaCooldownFinalUtcTicks = DateTime.UtcNow.AddSeconds(lluviaCooldown).Ticks;

        RefrescarUI();

        gameManager.GuardarPartida();

        Debug.Log($"Lluvia de Golpes usada. Daño: {gameManager.FormatearNumero(dañoTotal)}");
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

            default:
                return false;
        }
    }

    public bool EstaEnCooldown(TipoHabilidadActiva tipo)
    {
        return ObtenerCooldownRestante(tipo) > 0f;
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

            default:
                return "Próximamente.";
        }
    }

    public string ObtenerEstado(TipoHabilidadActiva tipo)
    {
        if (gameManager == null)
            return "Falta GameManager";

        if (!EstaDesbloqueada(tipo))
            return "Bloqueada";

        switch (tipo)
        {
            case TipoHabilidadActiva.LluviaDeGolpes:
                float cooldownRestante = ObtenerCooldownRestante(tipo);

                if (cooldownRestante > 0f)
                    return $"Recarga: {FormatearTiempo(cooldownRestante)}";

                if (gameManager.ObtenerDpsAutomaticoTotalActual() <= 0)
                    return "Necesitas DPS pasivo";

                return "Lista";

            default:
                return "Próximamente";
        }
    }

    public string ObtenerTextoBoton(TipoHabilidadActiva tipo)
    {
        if (!EstaDesbloqueada(tipo))
            return "BLOQ.";

        if (PuedeUsarHabilidad(tipo))
            return "USAR";

        switch (tipo)
        {
            case TipoHabilidadActiva.LluviaDeGolpes:
                float cooldownRestante = ObtenerCooldownRestante(tipo);

                if (cooldownRestante > 0f)
                    return FormatearTiempo(cooldownRestante);

                if (gameManager == null)
                    return "--";

                if (gameManager.ObtenerDpsAutomaticoTotalActual() <= 0)
                    return "SIN DPS";

                return "NO LISTA";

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
            }
        }

        LimpiarCooldownsTerminados();
        RefrescarUI();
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
            cooldownFinalUtcTicks = lluviaCooldownFinalUtcTicks
        });
    }

    private float ObtenerCooldownRestante(TipoHabilidadActiva tipo)
    {
        long cooldownFinalTicks = 0;

        switch (tipo)
        {
            case TipoHabilidadActiva.LluviaDeGolpes:
                cooldownFinalTicks = lluviaCooldownFinalUtcTicks;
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

    private void LimpiarCooldownsTerminados()
    {
        if (lluviaCooldownFinalUtcTicks > 0 &&
            ObtenerCooldownRestante(TipoHabilidadActiva.LluviaDeGolpes) <= 0f)
        {
            lluviaCooldownFinalUtcTicks = 0;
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