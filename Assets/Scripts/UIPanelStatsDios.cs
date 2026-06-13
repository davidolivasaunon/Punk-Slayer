using UnityEngine;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// PANEL DE STATS DEL HÉROE-DIOS
// Muestra LOS DOS loadouts a la vez (Pisos/PVE y Dios/PVP), y para cada uno
// AMBAS familias de stats (bonus globales + stats de combate), porque el jugador
// puede montar builds intermedias y necesita comparar de un vistazo.
// El botón Cerrar se cablea en el inspector a Cerrar(). Ya no hay pestañas.
// ─────────────────────────────────────────────────────────────────────────────
public class UIPanelStatsDios : MonoBehaviour
{
    [Header("Bloque PISOS (PVE)")]
    [SerializeField] private TextMeshProUGUI textoStatsPisos;

    [Header("Bloque DIOS (PVP)")]
    [SerializeField] private TextMeshProUGUI textoStatsDios;

    private void OnEnable()
    {
        if (GestorEquipoDios.Instance != null)
            GestorEquipoDios.Instance.OnEquipoCambiado += Refrescar;

        Refrescar();
    }

    private void OnDisable()
    {
        if (GestorEquipoDios.Instance != null)
            GestorEquipoDios.Instance.OnEquipoCambiado -= Refrescar;
    }

    public void Abrir()
    {
        gameObject.SetActive(true);
        Refrescar();
    }

    // Compatibilidad con el botón/llamada antigua (el parámetro ya no se usa:
    // ahora se ven los dos loadouts a la vez).
    public void Abrir(TipoLoadout loadout)
    {
        Abrir();
    }

    public void Cerrar()
    {
        gameObject.SetActive(false);
    }

    private void Refrescar()
    {
        GestorEquipoDios g = GestorEquipoDios.Instance;
        if (g == null) return;

        if (textoStatsPisos != null)
            textoStatsPisos.text = BloqueLoadout(g, TipoLoadout.Pisos, "PISOS (PVE)");

        if (textoStatsDios != null)
            textoStatsDios.text = BloqueLoadout(g, TipoLoadout.Dios, "DIOS (PVP)");
    }

    // Para cada loadout: sus bonus globales Y sus stats de combate.
    private static string BloqueLoadout(GestorEquipoDios g, TipoLoadout loadout, string titulo)
    {
        return $"<b>{titulo}</b>\n" +
               "<b>Bonus globales</b>\n" +
               EquipoTextos.ResumenGlobales(g, loadout) + "\n\n" +
               "<b>Combate</b>\n" +
               EquipoTextos.ResumenCombate(g, loadout);
    }
}