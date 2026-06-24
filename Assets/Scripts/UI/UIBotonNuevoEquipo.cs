using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// BOTÓN/BADGE DE "BOTÍN NUEVO"
// Se enciende cuando hay drops sin ver y muestra el nº pendiente. Al pulsarlo
// abre la bandeja de equipamiento nuevo.
//
// MONTAJE: pon este componente en un GameObject que esté SIEMPRE ACTIVO (p. ej.
// un contenedor o el propio Canvas), y arrastra a "objetoVisible" el botón que
// quieres mostrar/ocultar. Así el script sigue escuchando aunque el botón se oculte.
// ─────────────────────────────────────────────────────────────────────────────
public class UIBotonNuevoEquipo : MonoBehaviour
{
    [Header("Qué se muestra/oculta")]
    [SerializeField] private GameObject objetoVisible; // el botón en sí (hijo). Si null, se usa este GameObject.

    [Header("Contador (opcional)")]
    [SerializeField] private GameObject badgeContador;
    [SerializeField] private TextMeshProUGUI textoContador;

    [Header("Refs")]
    [SerializeField] private UIBandejaNuevoEquipo bandeja;

    private bool suscrito = false;

    private void OnEnable()
    {
        IntentarSuscribir();
        Refrescar();
    }

    private void OnDisable()
    {
        if (suscrito && GestorEquipoDios.Instance != null)
            GestorEquipoDios.Instance.OnDropsNuevosCambiado -= Refrescar;
        suscrito = false;
    }

    // Si el gestor aún no existía en OnEnable (orden de arranque), seguimos
    // intentándolo cada frame hasta engancharnos. Barato y a prueba de fallos.
    private void Update()
    {
        if (!suscrito) IntentarSuscribir();
    }

    private void IntentarSuscribir()
    {
        if (suscrito || GestorEquipoDios.Instance == null) return;

        GestorEquipoDios.Instance.OnDropsNuevosCambiado -= Refrescar; // evita duplicados
        GestorEquipoDios.Instance.OnDropsNuevosCambiado += Refrescar;
        suscrito = true;
        Refrescar();
    }

    // Botón OnClick → abre la bandeja.
    public void Abrir()
    {
        if (bandeja != null) bandeja.Abrir();
    }

    // ── DIAGNÓSTICO ──────────────────────────────────────────────────────────
    // Clic derecho en el componente (en Play) → simula un drop nuevo.
    // Si el badge aparece con esto, el problema está en tu flujo de drops
    // (probablemente el botón debug no llama a NotificarDrop) y NO en este botón.
    [ContextMenu("TEST - Simular drop nuevo")]
    private void TestSimularDropNuevo()
    {
        if (GestorEquipoDios.Instance == null)
        {
            Debug.LogWarning("[BotonNuevo] No hay GestorEquipoDios.Instance en la escena.");
            return;
        }

        ItemEquipo item = GeneradorEquipo.GenerarItem(SlotEquipo.Arma, TierEquipo.Tier3, 100);
        GestorEquipoDios.Instance.AnadirAlInventario(item);
        GestorEquipoDios.Instance.NotificarDrop(item);
        Debug.Log($"[BotonNuevo] TEST drop. NumDropsNuevos = {GestorEquipoDios.Instance.NumDropsNuevos}, suscrito = {suscrito}");
    }

    private void Refrescar()
    {
        GestorEquipoDios g = GestorEquipoDios.Instance;
        int n = g != null ? g.NumDropsNuevos : 0;
        bool hay = n > 0;

        GameObject diana = objetoVisible != null ? objetoVisible : gameObject;
        if (diana != gameObject) diana.SetActive(hay); // nunca nos desactivamos a nosotros mismos

        if (badgeContador != null) badgeContador.SetActive(hay);
        if (textoContador != null) textoContador.text = n > 99 ? "99+" : n.ToString();
    }
}