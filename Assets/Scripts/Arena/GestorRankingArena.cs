using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Leaderboards;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// GESTOR DEL RANKING DE ARENA (UGS Leaderboards)
// · Leaderboard separado para la puntuación ELO de arena. Cada entrada lleva como
//   METADATA el ArenaSnapshot del jugador (stats del dios) para poder pelear
//   contra él de forma asíncrona.
// · Se apoya en la conexión UGS que ya gestiona GestorNube (igual que GestorRanking).
//
// IMPORTANTE (dashboard de UGS):
//   · Crea un leaderboard nuevo y pon su id aquí (inspector).
//   · Configúralo en modo "Keep Latest" (NO "Keep Best"): el rating ELO puede
//     BAJAR al perder, así que la última puntuación debe sobrescribir.
//
// NOTA sobre la API de UGS: los nombres de opciones (IncludeMetadata, RangeLimit,
// Metadata) pueden variar según la versión del SDK; si tu versión difiere, este
// es el único archivo a ajustar. Todo va envuelto en try/catch y degrada con
// gracia (listas vacías / null) sin romper el juego.
// ─────────────────────────────────────────────────────────────────────────────
public class GestorRankingArena : MonoBehaviour
{
    public static GestorRankingArena Instance { get; private set; }

    [Header("ID de leaderboard de arena (créalo en el dashboard, modo Keep Latest)")]
    [SerializeField] private string leaderboardArenaId = "arena_elo";

    public string LeaderboardArenaId => leaderboardArenaId;

    // Una entrada de arena lista para usar (rival o yo).
    public struct EntradaArena
    {
        public int puesto;          // 1-based
        public string nombre;
        public double rating;       // puntuación ELO (score del leaderboard)
        public bool esYo;
        public string playerId;
        public ArenaSnapshot snapshot; // stats del rival (puede ser null si no hay metadata)
    }

    private bool Listo => GestorNube.Instancia != null && GestorNube.Instancia.EstaListo
                          && !string.IsNullOrEmpty(leaderboardArenaId);

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // ─── Subir / refrescar mi entrada (rating + snapshot del equipo) ─────────
    public async Task SubirEntrada(double rating, ArenaSnapshot snap)
    {
        if (!Listo) return;
        try
        {
            var opciones = new AddPlayerScoreOptions { Metadata = snap };
            await LeaderboardsService.Instance.AddPlayerScoreAsync(leaderboardArenaId, rating, opciones);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Arena] Error subiendo entrada: " + e.Message);
        }
    }

    // ─── Mi entrada actual (rank + rating + snapshot). Null si aún no existo ──
    public async Task<EntradaArena?> ObtenerMiEntrada()
    {
        if (!Listo) return null;
        try
        {
            var e = await LeaderboardsService.Instance.GetPlayerScoreAsync(
                leaderboardArenaId, new GetPlayerScoreOptions { IncludeMetadata = true });

            return new EntradaArena
            {
                puesto = e.Rank + 1,
                nombre = LimpiarNombre(e.PlayerName),
                rating = e.Score,
                esYo = true,
                playerId = e.PlayerId,
                snapshot = ArenaSnapshot.FromJson(e.Metadata)
            };
        }
        catch (Exception ex)
        {
            Debug.Log("[Arena] Sin entrada todavía: " + ex.Message);
            return null;
        }
    }

    // ─── Rivales alrededor de mí (rangoLimite arriba + yo + rangoLimite abajo) ─
    public async Task<List<EntradaArena>> ObtenerVecinos(int rangoLimite)
    {
        var lista = new List<EntradaArena>();
        if (!Listo) return lista;

        string miId = GestorNube.Instancia.IdJugador;
        try
        {
            var page = await LeaderboardsService.Instance.GetPlayerRangeAsync(
                leaderboardArenaId, new GetPlayerRangeOptions { RangeLimit = rangoLimite, IncludeMetadata = true });

            foreach (var e in page.Results)
            {
                lista.Add(new EntradaArena
                {
                    puesto = e.Rank + 1,
                    nombre = LimpiarNombre(e.PlayerName),
                    rating = e.Score,
                    esYo = e.PlayerId == miId,
                    playerId = e.PlayerId,
                    snapshot = ArenaSnapshot.FromJson(e.Metadata)
                });
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Arena] Error leyendo vecinos: " + ex.Message);
        }
        return lista;
    }

    // ─── Top del ranking de arena (para la pestaña de ranking) ───────────────
    public async Task<List<EntradaArena>> ObtenerTop(int cantidad = 20)
    {
        var lista = new List<EntradaArena>();
        if (!Listo) return lista;

        string miId = GestorNube.Instancia.IdJugador;
        try
        {
            var page = await LeaderboardsService.Instance.GetScoresAsync(
                leaderboardArenaId, new GetScoresOptions { Offset = 0, Limit = cantidad, IncludeMetadata = true });

            foreach (var e in page.Results)
            {
                lista.Add(new EntradaArena
                {
                    puesto = e.Rank + 1,
                    nombre = LimpiarNombre(e.PlayerName),
                    rating = e.Score,
                    esYo = e.PlayerId == miId,
                    playerId = e.PlayerId,
                    snapshot = ArenaSnapshot.FromJson(e.Metadata)
                });
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Arena] Error leyendo top: " + ex.Message);
        }
        return lista;
    }

    // UGS añade un sufijo "#1234" al Player Name; lo quitamos para mostrar.
    private static string LimpiarNombre(string n)
    {
        if (string.IsNullOrEmpty(n)) return "Anónimo";
        int i = n.IndexOf('#');
        return i > 0 ? n.Substring(0, i) : n;
    }
}
