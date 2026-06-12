using UnityEngine;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// PANEL DE STATS DEL HÉROE-DIOS
// Muestra los stats de UN loadout a la vez, con selector para cambiar entre
// Pisos (PVE) y Dios (PVP). Pisos enseña los bonos globales; Dios, los de combate.
// Botones de loadout y Cerrar se cablean en el inspector.
// ─────────────────────────────────────────────────────────────────────────────
public class UIPanelStatsDios : MonoBehaviour
{
    [Header("Textos")]
    [SerializeField] private TextMeshProUGUI textoTitulo;
    [SerializeField] private TextMeshProUGUI textoStats;

    private TipoLoadout loadoutSel = TipoLoadout.Pisos;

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

    // Abre el panel mostrando un loadout concreto (lo llama UIEquipoDios con el activo).
    public void Abrir(TipoLoadout loadout)
    {
        loadoutSel = loadout;
        gameObject.SetActive(true);
        Refrescar();
    }

    public void Cerrar()
    {
        gameObject.SetActive(false);
    }

    // Botones de pestaña dentro del panel: 0 = Pisos (PVE), 1 = Dios (PVP).
    public void CambiarLoadout(int tipo)
    {
        loadoutSel = tipo == 1 ? TipoLoadout.Dios : TipoLoadout.Pisos;
        Refrescar();
    }

    private void Refrescar()
    {
        GestorEquipoDios g = GestorEquipoDios.Instance;
        if (g == null) return;

        if (textoTitulo != null)
            textoTitulo.text = loadoutSel == TipoLoadout.Pisos
                ? "Stats · Pisos (PVE)"
                : "Stats · Dios (PVP)";

        if (textoStats != null)
            textoStats.text = EquipoTextos.ResumenStatsLoadout(g, loadoutSel);
    }
}