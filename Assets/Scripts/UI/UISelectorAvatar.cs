using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// SELECTOR DE AVATAR  (popup)
// · Se abre al tocar la imagen del jugador en Opciones. Lista los héroes jugables
//   del catálogo (hoy solo Javilin) y, al elegir uno, lo fija en PerfilJugador.
// · Se PUEBLA SOLO desde el catálogo: añadir un personaje nuevo (ficha con
//   esHeroeJugable) lo hace aparecer aquí sin tocar nada.
// · Abrir = activar el GameObject; Cerrar = desactivarlo (como el resto de popups).
//
// Montaje en escena: un panel con un 'contenedor' (con Layout Group) donde se
// instancian los botones, un 'prefabBoton' (con UIBotonAvatar) y un botón cerrar.
// ─────────────────────────────────────────────────────────────────────────────
public class UISelectorAvatar : MonoBehaviour
{
    [Tooltip("Contenedor (con Grid/Vertical Layout Group) donde se instancian los botones.")]
    [SerializeField] private Transform contenedor;
    [Tooltip("Prefab del botón de avatar (con el componente UIBotonAvatar).")]
    [SerializeField] private UIBotonAvatar prefabBoton;
    [SerializeField] private Button botonCerrar;

    private bool _cableado;

    private void Awake() => Cablear();

    private void Cablear()
    {
        if (_cableado) return;
        _cableado = true;
        if (botonCerrar != null) botonCerrar.onClick.AddListener(Cerrar);
    }

    private void OnEnable()
    {
        Cablear();
        Poblar();
    }

    public void Abrir() { gameObject.SetActive(true); }
    public void Cerrar() { gameObject.SetActive(false); }

    private void Poblar()
    {
        if (contenedor == null || prefabBoton == null) return;
        if (PerfilJugador.Instance == null || PerfilJugador.Instance.Catalogo == null)
        {
            Debug.LogWarning("[UISelectorAvatar] Falta PerfilJugador o su catálogo; no se puede poblar.");
            return;
        }

        // Limpia los botones anteriores.
        for (int i = contenedor.childCount - 1; i >= 0; i--)
            Destroy(contenedor.GetChild(i).gameObject);

        string actual = PerfilJugador.Instance.AvatarId;
        var heroes = PerfilJugador.Instance.Catalogo.HeroesJugables();
        for (int i = 0; i < heroes.Count; i++)
        {
            UIBotonAvatar item = Instantiate(prefabBoton, contenedor);
            item.Configurar(heroes[i], heroes[i].id == actual, Elegir);
        }
    }

    private void Elegir(string id)
    {
        if (PerfilJugador.Instance != null) PerfilJugador.Instance.SeleccionarAvatar(id);
        Cerrar();
    }
}
