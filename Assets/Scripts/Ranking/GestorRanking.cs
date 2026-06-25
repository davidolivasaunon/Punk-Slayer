using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Leaderboards;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// GESTOR DE RANKINGS (UGS Leaderboards)
// Soporta varios leaderboards: poder de equipo y piso máximo. Se cuelga de la
// inicialización de UGS que ya hace GestorNube (EstaListo / IdJugador), no
// reinicializa nada. El nick del jugador se fija con el Player Name de UGS y se
// lee de cada entrada para mostrar el nombre en la tabla.
//
// IMPORTANTE: crea los dos leaderboards en el dashboard de Unity y pon aquí sus
// IDs exactos (en el inspector).
// ─────────────────────────────────────────────────────────────────────────────
public class GestorRanking : MonoBehaviour
{
    public static GestorRanking Instance { get; private set; }

    [Header("IDs de leaderboard (créalos en el dashboard de Unity)")]
    [SerializeField] private string leaderboardPoderId = "poder_equipo";
    [SerializeField] private string leaderboardPisoId = "piso_maximo";

    [Header("Subida periódica (red de seguridad)")]
    [SerializeField] private bool subidaPeriodica = true;
    [SerializeField] private float intervaloSubida = 600f; // 10 min

    private float tiempoDesdeUltimaSubida = 0f;
    private GameManager gameManager;
    private bool subidaInicialHecha = false;

    public string LeaderboardPoderId => leaderboardPoderId;
    public string LeaderboardPisoId => leaderboardPisoId;

    // Último motivo de fallo al fijar el nick (para mostrarlo en la UI).
    public string UltimoErrorNick { get; private set; } = "";

    // Nombre actual del jugador en UGS (sin el sufijo #1234).
    public string MiNombreActual()
    {
        try { return LimpiarNombre(Unity.Services.Authentication.AuthenticationService.Instance.PlayerName); }
        catch { return ""; }
    }

    // Una fila lista para pintar en la UI.
    public struct EntradaRanking
    {
        public int puesto;     // 1-based
        public string nombre;
        public double score;
        public bool esYo;
        public string avatarId; // id del avatar elegido por ese jugador (de la metadata)
    }

    // Metadata que adjuntamos a cada score en el leaderboard (hoy solo el avatar).
    [Serializable]
    private class MetadatosRanking { public string avatar; }

    private bool Listo => GestorNube.Instancia != null && GestorNube.Instancia.EstaListo;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void Inicializar(GameManager gm)
    {
        gameManager = gm;
    }

    private void Update()
    {
        if (!Listo) return;

        // Primera subida en cuanto UGS está listo.
        if (!subidaInicialHecha)
        {
            subidaInicialHecha = true;
            _ = SubirTodo();
        }

        if (!subidaPeriodica) return;

        tiempoDesdeUltimaSubida += Time.deltaTime;
        if (tiempoDesdeUltimaSubida >= intervaloSubida)
        {
            tiempoDesdeUltimaSubida = 0f;
            _ = SubirTodo();
        }
    }

    // ─── Nick (Player Name de UGS) ───────────────────────────────────────────
    public async Task<bool> EstablecerNick(string nick)
    {
        UltimoErrorNick = "";

        if (string.IsNullOrWhiteSpace(nick))
        {
            UltimoErrorNick = "Escribe un nick.";
            return false;
        }

        if (!Listo)
        {
            UltimoErrorNick = "Sin conexión a los servidores todavía.";
            return false;
        }

        string limpio = nick.Trim();
        // UGS exige 1-50 caracteres, letras/números (sin espacios). Avisamos pronto.
        if (limpio.Length < 3 || limpio.Length > 20)
        {
            UltimoErrorNick = "El nick debe tener entre 3 y 20 caracteres.";
            return false;
        }

        try
        {
            await AuthenticationService.Instance.UpdatePlayerNameAsync(limpio);
            await SubirTodo(); // intenta refrescar la entrada (solo cambia si mejora el score)
            return true;
        }
        catch (Exception e)
        {
            UltimoErrorNick = "Nick no válido (usa solo letras y números).";
            Debug.LogWarning("[Ranking] No se pudo fijar el nick: " + e.Message);
            return false;
        }
    }

    // ─── Subir scores ────────────────────────────────────────────────────────
    // Adjuntamos el avatar elegido como metadata para poder mostrarlo en la tabla.
    private AddPlayerScoreOptions OpcionesConAvatar()
    {
        string avatar = PerfilJugador.Instance != null ? PerfilJugador.Instance.AvatarId : "";
        return new AddPlayerScoreOptions { Metadata = new MetadatosRanking { avatar = avatar } };
    }

    public async Task SubirPoder(long poder)
    {
        if (!Listo || string.IsNullOrEmpty(leaderboardPoderId)) return;
        try { await LeaderboardsService.Instance.AddPlayerScoreAsync(leaderboardPoderId, poder, OpcionesConAvatar()); }
        catch (Exception e) { Debug.LogWarning("[Ranking] Error subiendo poder: " + e.Message); }
    }

    public async Task SubirPiso(int piso)
    {
        if (!Listo || string.IsNullOrEmpty(leaderboardPisoId)) return;
        try { await LeaderboardsService.Instance.AddPlayerScoreAsync(leaderboardPisoId, piso, OpcionesConAvatar()); }
        catch (Exception e) { Debug.LogWarning("[Ranking] Error subiendo piso: " + e.Message); }
    }

    // Extrae el id del avatar de la metadata JSON de una entrada (vacío si no hay).
    private static string LeerAvatar(string metadata)
    {
        if (string.IsNullOrEmpty(metadata)) return "";
        try { return JsonUtility.FromJson<MetadatosRanking>(metadata)?.avatar ?? ""; }
        catch { return ""; }
    }

    public async Task SubirTodo()
    {
        if (gameManager == null || !Listo) return;
        await SubirPoder(gameManager.ObtenerPoderEquipoRanking());
        await SubirPiso(gameManager.ObtenerPisoMaximoRanking());
    }

    // ─── Leer rankings ────────────────────────────────────────────────────────
    public async Task<List<EntradaRanking>> ObtenerTop(string leaderboardId, int cantidad = 20)
    {
        var lista = new List<EntradaRanking>();
        if (!Listo || string.IsNullOrEmpty(leaderboardId)) return lista;

        string miId = GestorNube.Instancia.IdJugador;

        try
        {
            var page = await LeaderboardsService.Instance.GetScoresAsync(
                leaderboardId, new GetScoresOptions { Offset = 0, Limit = cantidad, IncludeMetadata = true });

            foreach (var e in page.Results)
            {
                lista.Add(new EntradaRanking
                {
                    puesto = e.Rank + 1,                 // UGS devuelve rango 0-based
                    nombre = LimpiarNombre(e.PlayerName),
                    score = e.Score,
                    esYo = e.PlayerId == miId,
                    avatarId = LeerAvatar(e.Metadata)
                });
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Ranking] Error leyendo ranking: " + ex.Message);
        }

        return lista;
    }

    // Tu propia entrada (puede ser null si aún no has puntuado).
    public async Task<EntradaRanking?> ObtenerMiPuesto(string leaderboardId)
    {
        if (!Listo || string.IsNullOrEmpty(leaderboardId)) return null;

        try
        {
            var e = await LeaderboardsService.Instance.GetPlayerScoreAsync(
                leaderboardId, new GetPlayerScoreOptions { IncludeMetadata = true });
            return new EntradaRanking
            {
                puesto = e.Rank + 1,
                nombre = LimpiarNombre(e.PlayerName),
                score = e.Score,
                esYo = true,
                avatarId = LeerAvatar(e.Metadata)
            };
        }
        catch (Exception ex)
        {
            Debug.Log("[Ranking] Sin puesto todavía en " + leaderboardId + ": " + ex.Message);
            return null;
        }
    }

    // UGS añade un sufijo "#1234" al Player Name; lo quitamos para mostrar.
    private static string LimpiarNombre(string n)
    {
        if (string.IsNullOrEmpty(n)) return "Anónimo";
        int i = n.IndexOf('#');
        return i > 0 ? n.Substring(0, i) : n;
    }
}