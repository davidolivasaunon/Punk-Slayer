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

    // True si la ÚLTIMA descarga falló por error/conexión (no por estar vacía).
    // Permite distinguir "la cuenta no tiene partida" de "no pude leer la nube".
    public bool UltimaDescargaFallo { get; private set; }

    public bool TieneCuentaVinculada => AuthenticationService.Instance.IsSignedIn
        && !string.IsNullOrEmpty(PlayerAccountService.Instance.AccessToken);

    public event Action AlConectar;
    public event Action AlVincularCuenta;
    public event Action<string> AlOcurrirError;

    private const string CLAVE_GUARDADO = "savegame";

    // Mientras es true, se BLOQUEAN las subidas a la nube (cambio de cuenta en curso).
    private bool _cambiandoCuenta = false;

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

    public async Task IniciarVinculacionCuenta()
    {
        if (!EstaListo)
        {
            AlOcurrirError?.Invoke("Sin conexión a los servicios.");
            return;
        }

        // Bloqueamos subidas durante TODO el flujo de cambio de cuenta.
        _cambiandoCuenta = true;

        try
        {
            if (PlayerAccountService.Instance.IsSignedIn)
            {
                await VincularConUnityAuth();
                return;
            }

            await PlayerAccountService.Instance.StartSignInAsync();
            // Continúa en AlFirmarConUnityAccounts (evento SignedIn).
        }
        catch (PlayerAccountsException e)
        {
            _cambiandoCuenta = false;
            Debug.LogError($"[GestorNube] Error Unity Player Accounts: {e.Message}");
            AlOcurrirError?.Invoke("Error al abrir el navegador de login.");
        }
        catch (Exception e)
        {
            _cambiandoCuenta = false;
            Debug.LogError($"[GestorNube] Error inesperado: {e.Message}");
            AlOcurrirError?.Invoke("Error inesperado al vincular cuenta.");
        }
    }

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
                await AuthenticationService.Instance.SignInWithUnityAsync(accessToken);
                Debug.Log("[GestorNube] Login con cuenta de Unity correcto.");
            }
            else
            {
                try
                {
                    await AuthenticationService.Instance.LinkWithUnityAsync(accessToken);
                    Debug.Log("[GestorNube] Cuenta vinculada correctamente.");
                }
                catch (AuthenticationException ex)
                    when (ex.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked)
                {
                    // La cuenta de Unity ya pertenece a otro Player ID (el original).
                    // Cerramos la sesión anónima actual y entramos con la cuenta real.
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
        finally
        {
            // Reactivamos las subidas. A partir de aquí el guardado lo controla
            // el GameManager con su propio gate (puedeGuardar).
            _cambiandoCuenta = false;
        }
    }

    // ── Cloud Save ──────────────────────────────────────────────────────

    public async Task SubirANube(SaveData data)
    {
        if (!EstaListo) return;

        // No subir mientras se cambia de cuenta: evita escribir el estado
        // de una identidad sobre la otra durante el cambio.
        if (_cambiandoCuenta)
        {
            Debug.Log("[GestorNube] Subida omitida: cambio de cuenta en curso.");
            return;
        }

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

    // Subida SEGURA contra multi-dispositivo. ANTES de escribir, relee la nube:
    //  · Si la nube tiene un guardado MÁS NUEVO de lo que este dispositivo conoce
    //    (ticksConocidos) → NO la pisa: avisa por onConflicto para que el GameManager
    //    adopte ese guardado (no se pierde el progreso del otro dispositivo).
    //  · Si NO se puede verificar la nube (lectura falló) → NO sube (no arriesga).
    //  · Si la nube está vacía o no es más nueva → sube y llama a onSubido(ticks).
    // 'ticksConocidos' arranca en 0: así un dispositivo que aún no ha verificado la
    // nube NUNCA puede pisar un guardado existente.
    public async Task SubirANubeSeguro(SaveData data, long ticksConocidos,
                                       Action<SaveData> onConflicto, Action<long> onSubido)
    {
        if (!EstaListo || _cambiandoCuenta || data == null) return;

        SaveData nubeActual = await DescargarDeNube();

        if (UltimaDescargaFallo)
        {
            Debug.LogWarning("[GestorNube] Subida OMITIDA: no se pudo verificar la nube (no arriesgamos a pisar).");
            return;
        }

        if (nubeActual != null && nubeActual.ultimaFechaGuardadoUtcTicks > ticksConocidos)
        {
            Debug.LogWarning("[GestorNube] Subida ABORTADA: la nube es MÁS NUEVA (otro dispositivo/sesión). " +
                             "Adoptándola, NO se pisa.");
            onConflicto?.Invoke(nubeActual);
            return;
        }

        try
        {
            string json = JsonUtility.ToJson(data);
            var datos = new Dictionary<string, object> { { CLAVE_GUARDADO, json } };
            await CloudSaveService.Instance.Data.Player.SaveAsync(datos);
            Debug.Log("[GestorNube] Partida subida a la nube (verificada).");
            onSubido?.Invoke(data.ultimaFechaGuardadoUtcTicks);
        }
        catch (Exception e)
        {
            Debug.LogError($"[GestorNube] Error al subir (seguro): {e.Message}");
        }
    }

    /// <summary>
    /// Descarga la partida. Devuelve null si no hay nada O si falla.
    /// Usa UltimaDescargaFallo para distinguir ambos casos.
    /// </summary>
    public async Task<SaveData> DescargarDeNube()
    {
        UltimaDescargaFallo = false;

        if (!EstaListo)
        {
            UltimaDescargaFallo = true;
            return null;
        }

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

            // Nube accesible pero sin partida: NO es un fallo.
            Debug.Log("[GestorNube] No hay partida en la nube todavía.");
            return null;
        }
        catch (Exception e)
        {
            UltimaDescargaFallo = true;
            Debug.LogError($"[GestorNube] Error al descargar: {e.Message}");
            return null;
        }
    }

    // ── Utilidades ──────────────────────────────────────────────────────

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