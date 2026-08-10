using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// POPUP DE FORJA  (reroll de los substats de una pieza con chatarra)
// · Título, imagen de la pieza, y una ranura por substat (UIFilaForja) con su
//   valor, su rango de roll y un botón para bloquearlo.
// · Coste = ControladorReroll.Costo(nº bloqueados). Forjar re-rola los substats
//   NO bloqueados. La lógica vive en ControladorReroll/RerollEquipo; aquí solo
//   se pinta y se cablea. Asigna las referencias [SerializeField] en el inspector.
// ─────────────────────────────────────────────────────────────────────────────
public class UIForja : MonoBehaviour
{
    [Header("Cabecera")]
    [SerializeField] private TextMeshProUGUI textoTitulo;   // "Forja"
    [SerializeField] private Image iconoEquipo;
    [SerializeField] private Image marcoEquipo;             // opcional: color de rareza

    [Header("Ranuras (substats)")]
    [SerializeField] private Transform contenedorRanuras;   // padre de las filas
    [SerializeField] private UIFilaForja prefabFilaForja;

    [Header("Acciones")]
    [SerializeField] private TextMeshProUGUI textoCoste;    // "Coste: 100 <icono chatarra>"
    [SerializeField] private TextMeshProUGUI textoChatarra; // "1.2K <icono chatarra>"
    [SerializeField] private Button botonForjar;
    [SerializeField] private Button botonCerrar;

    private ItemEquipo item;
    private GameManager gameManager;
    private readonly List<bool> bloqueos = new List<bool>();
    private readonly List<UIFilaForja> filas = new List<UIFilaForja>();

    private void Awake()
    {
        if (botonForjar != null) botonForjar.onClick.AddListener(Forjar);
        if (botonCerrar != null) botonCerrar.onClick.AddListener(Cerrar);
    }

    // La abre el inventario con la pieza seleccionada.
    public void Abrir(ItemEquipo pieza)
    {
        item = pieza;

        // Estado de bloqueos: uno por substat, todos desbloqueados al abrir.
        bloqueos.Clear();
        int n = (item != null && item.bonus != null) ? item.bonus.Count : 0;
        for (int i = 0; i < n; i++) bloqueos.Add(false);

        gameObject.SetActive(true);
        if (textoTitulo != null) textoTitulo.text = "Forja";
        Refrescar();
    }

    public void Cerrar()
    {
        gameObject.SetActive(false);
    }

    private void AlternarBloqueo(int indice)
    {
        if (indice < 0 || indice >= bloqueos.Count) return;
        bloqueos[indice] = !bloqueos[indice];
        Refrescar();
    }

    private void Forjar()
    {
        if (item == null || ControladorReroll.Instance == null) return;
        if (ControladorReroll.Instance.Rolear(item, bloqueos))
            Refrescar(); // los substats no bloqueados han cambiado
    }

    private void Refrescar()
    {
        if (item == null) return;

        // Imagen + marco de la pieza.
        if (iconoEquipo != null)
        {
            Sprite sp = CatalogoArteEquipo.Instance != null
                ? CatalogoArteEquipo.Instance.Obtener(item.slot, item.tier, item.idArte)
                : null;
            iconoEquipo.sprite = sp;
            iconoEquipo.enabled = sp != null;
            iconoEquipo.color = Color.white;
        }
        if (marcoEquipo != null) marcoEquipo.color = EquipoTextos.ColorDeTier(item.tier);

        // Una ranura por substat (con su valor y su rango de roll).
        int n = item.bonus != null ? item.bonus.Count : 0;
        for (int i = 0; i < n; i++)
        {
            BonusEquipo b = item.bonus[i];
            (double min, double max) rango = GeneradorEquipo.RangoEfectivoBonus(b.tipo, item.tier, item.nivelItem);

            UIFilaForja fila = ObtenerFila(i);
            if (fila == null) continue;

            int idx = i; // captura para el callback
            fila.Configurar(b.tipo, b.valor, rango.min, rango.max, bloqueos[i], () => AlternarBloqueo(idx));
        }
        // Oculta filas sobrantes (no debería cambiar el nº, pero por seguridad).
        for (int i = n; i < filas.Count; i++)
            if (filas[i] != null) filas[i].gameObject.SetActive(false);

        // Coste y disponibilidad del botón Forjar.
        int bloqueados = ContarBloqueados();
        if (textoCoste != null)
        {
            long coste = ControladorReroll.Instance != null
                ? ControladorReroll.Instance.Costo(bloqueados)
                : RerollEquipo.Costo(bloqueados);
            textoCoste.text = $"Coste: {coste} {IconosMoneda.Chatarra}";
        }

        if (botonForjar != null)
            botonForjar.interactable = ControladorReroll.Instance != null
                                       && ControladorReroll.Instance.PuedeRolear(item, bloqueos);

        // Chatarra disponible (se actualiza tras cada forja).
        if (textoChatarra != null)
        {
            if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
            if (gameManager != null)
                textoChatarra.text = gameManager.FormatearNumero(gameManager.ObtenerChatarra()) + " " + IconosMoneda.Chatarra;
        }
    }

    private int ContarBloqueados()
    {
        int n = 0;
        for (int i = 0; i < bloqueos.Count; i++) if (bloqueos[i]) n++;
        return n;
    }

    private UIFilaForja ObtenerFila(int idx)
    {
        if (prefabFilaForja == null || contenedorRanuras == null) return null;

        if (idx < filas.Count)
        {
            filas[idx].gameObject.SetActive(true);
            return filas[idx];
        }

        UIFilaForja nueva = Instantiate(prefabFilaForja, contenedorRanuras);
        nueva.gameObject.SetActive(true);
        filas.Add(nueva);
        return nueva;
    }
}
