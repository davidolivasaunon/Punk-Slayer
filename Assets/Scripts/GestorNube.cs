using System;
using System.Threading.Tasks;
using Unity.Services.Core;
using Unity.Services.Authentication;
using UnityEngine;

/// <summary>
/// Gestiona la conexión con Unity Gaming Services (UGS):
/// inicializa los servicios y hace login anónimo del jugador.
/// El guardado en la nube (Cloud Save) se añadirá aquí mismo más adelante.
/// </summary>
public class GestorNube : MonoBehaviour
{
    // Acceso global al gestor desde cualquier script.
    public static GestorNube Instancia { get; private set; }

    // True cuando UGS está inicializado y el jugador tiene sesión iniciada.
    public bool EstaListo { get; private set; }

    // ID único del jugador que asigna Unity. Lo usaremos para el guardado en la nube.
    public string IdJugador { get; private set; }

    // Se dispara cuando la conexión queda lista, por si la UI quiere reaccionar.
    public event Action AlConectar;

    private void Awake()
    {
        // Singleton: solo debe existir uno y sobrevive entre escenas.
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;
        DontDestroyOnLoad(gameObject);
    }

    private async void Start()
    {
        await Conectar();
    }

    /// <summary>
    /// Inicializa UGS y hace login anónimo. Es seguro llamarla varias veces.
    /// </summary>
    public async Task Conectar()
    {
        try
        {
            // 1. Inicializar los servicios de Unity (solo una vez).
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                await UnityServices.InitializeAsync();
            }

            // 2. Login anónimo: si ya hay sesión iniciada, no volvemos a entrar.
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            IdJugador = AuthenticationService.Instance.PlayerId;
            EstaListo = true;

            Debug.Log($"[GestorNube] Conectado correctamente. ID del jugador: {IdJugador}");
            AlConectar?.Invoke();
        }
        catch (Exception e)
        {
            EstaListo = false;
            Debug.LogError($"[GestorNube] Error al conectar con UGS: {e.Message}");
        }
    }
}
