using UnityEngine;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// PANEL DE STATS DEL HÉROE-DIOS (un solo loadout)
// Muestra el poder, los stats de combate (para la arena futura) y el bonus global.
// El botón Cerrar se cablea en el inspector a Cerrar().
// ─────────────────────────────────────────────────────────────────────────────
public class UIPanelStatsDios : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textoStats;
    [SerializeField] private TextMeshProUGUI textoPoder; // opcional: número de poder destacado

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

        long poder = g.CalcularPoderEquipo();

        if (textoPoder != null)
            textoPoder.text = $"Poder: {poder}";

        // Si no hay TMP dedicado para el poder, lo ponemos como cabecera del texto.
        string cab = textoPoder == null ? $"<b>Poder: {poder}</b>\n\n" : "";

        textoStats.text =
            cab +
            "<b>Combate (Dios)</b>\n" + EquipoTextos.ResumenCombate(g) +
            "\n\n<b>Bonus globales</b>\n" + EquipoTextos.ResumenGlobales(g);
    }
}