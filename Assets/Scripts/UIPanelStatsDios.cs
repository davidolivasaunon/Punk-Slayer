using UnityEngine;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// PANEL DE STATS DEL HÉROE-DIOS (un solo loadout)
// Muestra los stats de combate (para la arena futura) y el bonus global (Esquirlas).
// El botón Cerrar se cablea en el inspector a Cerrar().
// ─────────────────────────────────────────────────────────────────────────────
public class UIPanelStatsDios : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textoStats;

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

    public void Cerrar()
    {
        gameObject.SetActive(false);
    }

    private void Refrescar()
    {
        GestorEquipoDios g = GestorEquipoDios.Instance;
        if (g == null || textoStats == null) return;

        textoStats.text =
            "<b>Combate (Dios)</b>\n" + EquipoTextos.ResumenCombate(g) +
            "\n\n<b>Bonus globales</b>\n" + EquipoTextos.ResumenGlobales(g);
    }
}