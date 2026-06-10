using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.Authentication.PlayerAccounts;
using UnityEngine;

/// <summary>
/// Gestiona la conexión con Unity Gaming Services (UGS):
/// login anónimo, Unity Player Accounts, y guardado/carga en la nube.
/// </summary>
public class GestorNube : MonoBehaviour
{
    public static GestorNube Instancia { get; private set; }

    public bool EstaListo { get; private set; }
    public string IdJugador { get; private set; }

    // True si el jugador ha vinculado una cuenta de Unity Player Accounts.
    public bool TieneCuentaVinculada => AuthenticationService.Instance.IsSignedIn
        && !string.IsNullOrEmpty(PlayerAccountService.Instance.AccessToken);

    public event Action AlConectar;
    public event Action AlVincularCuenta;
    public event Action<string> AlOcurrirError;

    private const string CLAVE_GUARDADO = "savegame";

    private void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
        Instancia = this;
        DontDestroyOnLoad(gameObject);
    }

    private async void Start()
    {
        await Conectar();
    }

    // ── Inicialización y login anónimo ──────────────────────────────────

    public async Task Conectar()
    {
        try
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
                await UnityServices.InitializeAsync();

            // Suscribirse al evento de Unity Player Accounts ANTES de intentar login.
            PlayerAccountService.Instance.SignedIn += AlFirmarConUnityAccounts;

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();

            IdJugador = AuthenticationService.Instance.PlayerId;
            EstaListo = true;

            Debug.Log($"[GestorNube] Conectado. ID: {IdJugador}");
            AlConectar?.Invoke();
        }
        catch (Exception e)
        {
            EstaListo = false;
            Debug.LogError($"[GestorNube] Error al conectar: {e.Message}");
            AlOcurrirError?.Invoke("No se pudo conectar a los servicios en la nube.");
        }
    }

    // ── Unity Player Accounts ───────────────────────────────────────────

    /// <summary>
    /// Abre el navegador para que el jugador se registre o haga login con
    /// Unity Player Accounts. Una vez completado, vincula la cuenta al ID
    /// anónimo existente (no se pierde el progreso).
    /// </summary>
    public async Task IniciarVinculacionCuenta()
    {
        if (!EstaListo)
        {
            AlOcurrirError?.Invoke("Sin conexión a los servicios.");
            return;
        }

        try
        {
            // Si ya está firmado en Unity Player Accounts, vinculamos directamente.
            if (PlayerAccountService.Instance.IsSignedIn)
            {
                await VincularConUnityAuth();
                return;
            }

            // Abre el navegador del sistema (vuelve al juego cuando termine).
            await PlayerAccountService.Instance.StartSignInAsync();
            // El resto lo maneja AlFirmarConUnityAccounts vía el evento SignedIn.
        }
        catch (PlayerAccountsException e)
        {
            Debug.LogError($"[GestorNube] Error Unity Player Accounts: {e.Message}");
            AlOcurrirError?.Invoke("Error al abrir el navegador de login.");
        }
        catch (Exception e)
        {
            Debug.LogError($"[GestorNube] Error inesperado: {e.Message}");
            AlOcurrirError?.Invoke("Error inesperado al vincular cuenta.");
        }
    }

    // Se dispara cuando el jugador termina el flujo en el navegador.
    private async void AlFirmarConUnityAccounts()
    {
        await VincularConUnityAuth();
    }

    private async Task VincularConUnityAuth()
    {
        try
        {
            string accessToken = PlayerAccountService.Instance.AccessToken;

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                // No hay sesión activa: login directo con la cuenta.
                await AuthenticationService.Instance.SignInWithUnityAsync(accessToken);
                Debug.Log("[GestorNube] Login con cuenta de Unity correcto.");
            }
            else
            {
                // Hay sesión activa: intentamos vincular.
                // Si ya estaba vinculada, simplemente lo ignoramos.
                try
                {
                    await AuthenticationService.Instance.LinkWithUnityAsync(accessToken);
                    Debug.Log("[GestorNube] Cuenta vinculada correctamente.");
                }
                catch (AuthenticationException ex)
                    when (ex.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked)
                {
                    // La cuenta de Unity ya pertenece a otro Player ID (el original).
                    // Cerramos la sesión anónima actual y logueamos con la cuenta real.
                    AuthenticationService.Instance.SignOut();
                    await AuthenticationService.Instance.SignInWithUnityAsync(accessToken);
                    Debug.Log("[GestorNube] Sesión restaurada con la cuenta original.");
                }
            }

            IdJugador = AuthenticationService.Instance.PlayerId;
            AlVincularCuenta?.Invoke();
        }
        catch (Exception e)
        {
            Debug.LogError($"[GestorNube] Error vinculando con UGS Auth: {e.Message}");
            AlOcurrirError?.Invoke("No se pudo vincular la cuenta.");
        }
    }

    // ── Cloud Save ──────────────────────────────────────────────────────

    public async Task SubirANube(SaveData data)
    {
        if (!EstaListo) return;

        try
        {
            string json = JsonUtility.ToJson(data);
            var datos = new Dictionary<string, object> { { CLAVE_GUARDADO, json } };
            await CloudSaveService.Instance.Data.Player.SaveAsync(datos);
            Debug.Log("[GestorNube] Partida subida a la nube.");
        }
        catch (Exception e)
        {
            Debug.LogError($"[GestorNube] Error al subir: {e.Message}");
        }
    }

    public async Task<SaveData> DescargarDeNube()
    {
        if (!EstaListo) return null;

        try
        {
            var resultado = await CloudSaveService.Instance.Data.Player.LoadAsync(
                new HashSet<string> { CLAVE_GUARDADO });

            if (resultado.TryGetValue(CLAVE_GUARDADO, out var item))
            {
                string json = item.Value.GetAs<string>();
                Debug.Log("[GestorNube] Partida descargada de la nube.");
                return JsonUtility.FromJson<SaveData>(json);
            }

            Debug.Log("[GestorNube] No hay partida en la nube todavía.");
            return null;
        }
        catch (Exception e)
        {
            Debug.LogError($"[GestorNube] Error al descargar: {e.Message}");
            return null;
        }
    }

    // ── Utilidades ──────────────────────────────────────────────────────

    public async Task<SaveData> IntentarDescargarDeNube()
    {
        float esperado = 0f;
        while (!EstaListo && esperado < 5f)
        {
            await Task.Delay(100);
            esperado += 0.1f;
        }
        return EstaListo ? await DescargarDeNube() : null;
    }

    public void SubirGuardadoANubeFireAndForget(SaveData data)
    {
        if (!EstaListo) return;
        _ = SubirANube(data);
    }

    private void OnDestroy()
    {
        if (PlayerAccountService.Instance != null)
            PlayerAccountService.Instance.SignedIn -= AlFirmarConUnityAccounts;
    }
}