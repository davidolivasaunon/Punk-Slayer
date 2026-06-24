using System;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// PERFIL DEL JUGADOR  (gestor, singleton)
// · Punto ÚNICO de "qué avatar lleva el jugador". Resuelve el id guardado contra
//   el catálogo y expone la FichaCombatiente lista para usar (icono en UI, rig en
//   combate…). Si el save no trae avatar o trae uno desconocido, cae al héroe por
//   defecto sin romper nada.
// · La persistencia la posee el GameManager (como el nick): aquí solo se lee/escribe
//   a través de él. Dispara OnAvatarCambiado para que la UI (imagen de Opciones,
//   ranking…) se refresque en un solo sitio.
//
// Uso: PerfilJugador.Instance.Avatar (ficha actual), .SeleccionarAvatar(id).
// ─────────────────────────────────────────────────────────────────────────────
public class PerfilJugador : MonoBehaviour
{
    public static PerfilJugador Instance { get; private set; }

    [Tooltip("Catálogo con todas las fichas de combatiente.")]
    [SerializeField] private CatalogoCombatientes catalogo;

    private GameManager gameManager;

    /// <summary>Se dispara cuando cambia el avatar elegido.</summary>
    public event Action OnAvatarCambiado;

    public CatalogoCombatientes Catalogo => catalogo;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void Start()
    {
        // GameManager no es singleton; lo buscamos una vez (es el dueño del estado).
        gameManager = FindAnyObjectByType<GameManager>();
    }

    private GameManager GM
    {
        get
        {
            if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
            return gameManager;
        }
    }

    /// <summary>Id del avatar elegido, ya saneado contra el catálogo (nunca vacío si hay catálogo).</summary>
    public string AvatarId
    {
        get
        {
            string id = GM != null ? GM.ObtenerAvatarId() : "";
            if (catalogo == null) return id;
            if (string.IsNullOrEmpty(id) || catalogo.Buscar(id) == null)
            {
                FichaCombatiente def = catalogo.HeroePorDefecto();
                id = def != null ? def.id : "";
            }
            return id;
        }
    }

    /// <summary>Ficha del avatar actual (o null si no hay catálogo/fichas).</summary>
    public FichaCombatiente Avatar => catalogo != null ? catalogo.Buscar(AvatarId) : null;

    /// <summary>Cambia el avatar elegido (lo persiste y avisa a la UI). Ignora ids inválidos.</summary>
    public void SeleccionarAvatar(string id)
    {
        if (catalogo == null || catalogo.Buscar(id) == null) return;
        if (GM != null) GM.EstablecerAvatar(id);
        OnAvatarCambiado?.Invoke();
    }
}
