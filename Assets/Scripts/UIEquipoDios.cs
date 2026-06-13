using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// UI DEL EQUIPO DEL HÉROE-DIOS — rejilla de slots.
// Pinta los 9 slots del loadout activo, cambia entre loadouts, y deja listos los
// hooks para el popup de inventario por slot y el panel de stats (pendientes).
// Mantiene un inventario temporal + botón debug para poder testear equipando.
// ─────────────────────────────────────────────────────────────────────────────
public class UIEquipoDios : MonoBehaviour
{
    [Header("Slots (los 9 widgets de la rejilla)")]
    [SerializeField] private UISlotEquipo[] slots;

    [Header("Textos")]
    [SerializeField] private TextMeshProUGUI textoLoadoutActivo;
    [SerializeField] private TextMeshProUGUI textoAgregados;

    [Header("Inventario temporal (opcional, para testear)")]
    [SerializeField] private Transform contenedorInventario;
    [SerializeField] private GameObject prefabFila;

    [Header("Refs")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private UIPopupInventarioSlot popupInventario;
    [SerializeField] private UIPanelStatsDios panelStats;

    [Header("Feedback botones de loadout (opcional)")]
    [SerializeField] private Image imagenBotonPisos;
    [SerializeField] private Image imagenBotonDios;
    [SerializeField] private Color colorLoadoutActivo = new Color(0.78f, 0.59f, 0.24f, 1f);   // dorado
    [SerializeField] private Color colorLoadoutInactivo = new Color(0.25f, 0.25f, 0.25f, 1f); // gris

    [Header("Debug")]
    [SerializeField] private int pisoDebug = 100;

    private TipoLoadout loadoutActivo = TipoLoadout.Pisos;
    private bool slotsInicializados;

    private void OnEnable()
    {
        // Guardarraíl: si hay más de un UIEquipoDios en la escena, los loadouts se
        // pisan entre sí (cada instancia tiene su propio loadoutActivo). Avisamos.
        UIEquipoDios[] instancias = FindObjectsByType<UIEquipoDios>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (instancias.Length > 1)
        {
            Debug.LogWarning($"[Equipo] Hay {instancias.Length} componentes UIEquipoDios en la escena. " +
                             "Debe haber SOLO UNO: elimina los sobrantes o el cambio de loadout fallará.", this);
        }

        if (GestorEquipoDios.Instance != null)
            GestorEquipoDios.Instance.OnEquipoCambiado += Refrescar;

        InicializarSlots();
        Refrescar();
    }

    private void OnDisable()
    {
        if (GestorEquipoDios.Instance != null)
            GestorEquipoDios.Instance.OnEquipoCambiado -= Refrescar;
    }

    private void InicializarSlots()
    {
        if (slotsInicializados || slots == null) return;

        var posicionesVistas = new HashSet<PosicionEquipo>();

        foreach (UISlotEquipo slot in slots)
        {
            if (slot == null) continue;

            if (!posicionesVistas.Add(slot.posicion))
            {
                Debug.LogWarning($"[Equipo] Posición duplicada en la rejilla: {slot.posicion} " +
                                 $"(GameObject '{slot.gameObject.name}'). Revisa el campo 'posicion' de cada UISlotEquipo.", slot);
            }

            UISlotEquipo s = slot;
            s.Inicializar(() => SlotPulsado(s.posicion));
        }
        slotsInicializados = true;
    }

    // ─── Botones ─────────────────────────────────────────────────────────────
    // 0 = Pisos, 1 = Dios (Loadout 1 / Loadout 2).
    public void CambiarLoadout(int tipo)
    {
        loadoutActivo = tipo == 1 ? TipoLoadout.Dios : TipoLoadout.Pisos;
        Refrescar();
    }

    public void AbrirStats()
    {
        if (panelStats != null) panelStats.Abrir(loadoutActivo);
    }

    private void SlotPulsado(PosicionEquipo pos)
    {
        if (GestorEquipoDios.Instance == null) return;

        // Abre el popup de inventario filtrado al tipo de este slot.
        if (popupInventario != null)
            popupInventario.Abrir(EquipoUtils.SlotDePosicion(pos), pos, loadoutActivo);
    }

    // Botón debug: genera un ítem aleatorio y lo mete al inventario.
    public void GenerarItemDebug()
    {
        if (GestorEquipoDios.Instance == null) return;

        int numSlots = System.Enum.GetValues(typeof(SlotEquipo)).Length;
        int numTiers = System.Enum.GetValues(typeof(TierEquipo)).Length;

        SlotEquipo slot = (SlotEquipo)Random.Range(0, numSlots);
        TierEquipo tier = (TierEquipo)Random.Range(0, numTiers);

        ItemEquipo item = GeneradorEquipo.GenerarItem(slot, tier, Mathf.Max(1, pisoDebug));
        GestorEquipoDios.Instance.AnadirAlInventario(item);

        if (gameManager != null) gameManager.GuardarPartida();
    }

    // ─── Pintado ─────────────────────────────────────────────────────────────
    private void Refrescar()
    {
        if (GestorEquipoDios.Instance == null) return;

        if (textoLoadoutActivo != null)
            textoLoadoutActivo.text = loadoutActivo == TipoLoadout.Pisos
                ? "Loadout: PISOS (bonus globales)"
                : "Loadout: DIOS (combate)";

        // Feedback visual de qué loadout está activo (si las imágenes están asignadas).
        bool enPisos = loadoutActivo == TipoLoadout.Pisos;
        if (imagenBotonPisos != null) imagenBotonPisos.color = enPisos ? colorLoadoutActivo : colorLoadoutInactivo;
        if (imagenBotonDios != null) imagenBotonDios.color = enPisos ? colorLoadoutInactivo : colorLoadoutActivo;

        // Slots de la rejilla
        if (slots != null)
        {
            foreach (UISlotEquipo slot in slots)
            {
                if (slot == null) continue;
                ItemEquipo eq = GestorEquipoDios.Instance.ObtenerEquipado(loadoutActivo, slot.posicion);
                slot.Pintar(eq);
            }
        }

        // Inventario temporal (si está asignado)
        if (contenedorInventario != null && prefabFila != null)
        {
            LimpiarHijos(contenedorInventario);
            foreach (ItemEquipo item in GestorEquipoDios.Instance.inventario)
            {
                UIItemEquipoFila fila = Instantiate(prefabFila, contenedorInventario).GetComponent<UIItemEquipoFila>();
                ItemEquipo itemCap = item;
                fila.Configurar(EquipoTextos.Describir(item), () =>
                {
                    GestorEquipoDios.Instance.Equipar(itemCap, loadoutActivo);
                    if (gameManager != null) gameManager.GuardarPartida();
                });
            }
        }

        if (textoAgregados != null)
            textoAgregados.text = EquipoTextos.ResumenAgregados(GestorEquipoDios.Instance, loadoutActivo);
    }

    private void LimpiarHijos(Transform t)
    {
        if (t == null) return;
        for (int i = t.childCount - 1; i >= 0; i--)
            Destroy(t.GetChild(i).gameObject);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Helper de textos: descripción de ítems, etiquetas, colores y agregados.
// ─────────────────────────────────────────────────────────────────────────────
public static class EquipoTextos
{
    public static string Describir(ItemEquipo item)
    {
        if (item == null) return "—";

        string tier = $"<color={ColorTier(item.tier)}>{EtiquetaTier(item.tier)}</color>";
        string baseTxt = $"{EtiquetaStat(item.statBaseTipo)} {Valor(item.statBaseValor, EsPorcentaje(item.statBaseTipo))}";

        string bonusTxt = "";
        if (item.bonus != null)
        {
            List<string> partes = new List<string>();
            foreach (BonusEquipo b in item.bonus)
                partes.Add($"+{Valor(b.valor, EsPorcentaje(b.tipo))} {EtiquetaBonus(b.tipo)}");
            if (partes.Count > 0)
                bonusTxt = " · " + string.Join(", ", partes);
        }

        return $"{tier} {item.slot} (p.{item.nivelItem}) · {baseTxt}{bonusTxt}";
    }

    // Resumen breve para mostrar dentro de un slot (tier + stat base).
    public static string ResumenCorto(ItemEquipo item)
    {
        if (item == null) return "vacío";

        string tier = $"<color={ColorTier(item.tier)}>{EtiquetaTier(item.tier)}</color>";
        string baseTxt = $"{EtiquetaStat(item.statBaseTipo)} {Valor(item.statBaseValor, EsPorcentaje(item.statBaseTipo))}";
        return $"{tier}\n{baseTxt}";
    }

    public static string ResumenAgregados(GestorEquipoDios g, TipoLoadout loadout)
    {
        if (g == null) return "";

        if (loadout == TipoLoadout.Pisos)
            return "<b>Bonus globales (Pisos):</b>\n" + ResumenGlobales(g, loadout);

        return "<b>Stats de combate (Dios):</b>\n" + ResumenCombate(g, loadout);
    }

    // Stats que aporta un loadout, según su rol (Pisos→globales, Dios→combate).
    public static string ResumenStatsLoadout(GestorEquipoDios g, TipoLoadout loadout)
    {
        if (g == null) return "";
        return loadout == TipoLoadout.Pisos ? ResumenGlobales(g, loadout) : ResumenCombate(g, loadout);
    }

    public static string ResumenGlobales(GestorEquipoDios g, TipoLoadout loadout)
    {
        if (g == null) return "";
        return
            $"DPS  +{Pct(g.ObtenerBonusGlobalDe(loadout, TipoBonusEquipo.GlobalDPS))}\n" +
            $"DPC  +{Pct(g.ObtenerBonusGlobalDe(loadout, TipoBonusEquipo.GlobalDPC))}\n" +
            $"Oro  +{Pct(g.ObtenerBonusGlobalDe(loadout, TipoBonusEquipo.GlobalOro))}\n" +
            $"Esquirlas  +{Pct(g.ObtenerBonusGlobalDe(loadout, TipoBonusEquipo.GlobalEsquirlas))}\n" +
            $"Daño a jefes  +{Pct(g.ObtenerBonusGlobalDe(loadout, TipoBonusEquipo.GlobalDanoJefes))}\n" +
            $"Prob. crítico  +{Pct(g.ObtenerBonusGlobalDe(loadout, TipoBonusEquipo.GlobalProbCritico))}\n" +
            $"Daño crítico  +{Pct(g.ObtenerBonusGlobalDe(loadout, TipoBonusEquipo.GlobalDanoCritico))}";
    }

    public static string ResumenCombate(GestorEquipoDios g, TipoLoadout loadout)
    {
        if (g == null) return "";
        return
            $"Ataque  {Num(g.ObtenerAtaqueDe(loadout))}\n" +
            $"Vida  {Num(g.ObtenerVidaDe(loadout))}\n" +
            $"Defensa  {Num(g.ObtenerDefensaDe(loadout))}\n" +
            $"Prob. crítico  {Pct(g.ObtenerProbCriticoDe(loadout))}\n" +
            $"Daño crítico  +{Pct(g.ObtenerDanoCriticoDe(loadout))}\n" +
            $"Vel. ataque  +{Pct(g.ObtenerVelocidadAtaqueDe(loadout))}";
    }

    public static Color ColorDeTier(TierEquipo t)
    {
        Color c;
        ColorUtility.TryParseHtmlString(ColorTier(t), out c);
        return c;
    }

    // ─── Formato ─────────────────────────────────────────────────────────────
    private static string Valor(double v, bool porcentaje)
    {
        return porcentaje ? Pct(v) : Num(v);
    }

    private static string Pct(double frac)
    {
        return (frac * 100.0).ToString("0.#") + "%";
    }

    private static string Num(double v)
    {
        double a = System.Math.Abs(v);
        if (a >= 1_000_000_000) return (v / 1_000_000_000).ToString("0.##") + "B";
        if (a >= 1_000_000) return (v / 1_000_000).ToString("0.##") + "M";
        if (a >= 1_000) return (v / 1_000).ToString("0.##") + "K";
        if (a >= 10) return v.ToString("0");
        return v.ToString("0.#");
    }

    // ─── Etiquetas ───────────────────────────────────────────────────────────
    private static string EtiquetaTier(TierEquipo t)
    {
        switch (t)
        {
            case TierEquipo.Comun: return "Común";
            case TierEquipo.Raro: return "Raro";
            case TierEquipo.Epico: return "Épico";
            case TierEquipo.Legendario: return "Legendario";
            case TierEquipo.Mitico: return "Mítico";
            default: return t.ToString();
        }
    }

    private static string ColorTier(TierEquipo t)
    {
        switch (t)
        {
            case TierEquipo.Comun: return "#9D9D9D";
            case TierEquipo.Raro: return "#4AA3FF";
            case TierEquipo.Epico: return "#A335EE";
            case TierEquipo.Legendario: return "#FF8000";
            case TierEquipo.Mitico: return "#E6CC66";
            default: return "#FFFFFF";
        }
    }

    private static string EtiquetaStat(StatCombate s)
    {
        switch (s)
        {
            case StatCombate.Dano: return "Daño";
            case StatCombate.Vida: return "Vida";
            case StatCombate.Defensa: return "Defensa";
            case StatCombate.DanoCritico: return "Daño crít.";
            case StatCombate.ProbCritico: return "Prob. crít.";
            default: return s.ToString();
        }
    }

    private static bool EsPorcentaje(StatCombate s)
    {
        return s == StatCombate.DanoCritico || s == StatCombate.ProbCritico;
    }

    private static string EtiquetaBonus(TipoBonusEquipo t)
    {
        switch (t)
        {
            case TipoBonusEquipo.GlobalDPS: return "DPS";
            case TipoBonusEquipo.GlobalDPC: return "DPC";
            case TipoBonusEquipo.GlobalOro: return "Oro";
            case TipoBonusEquipo.GlobalEsquirlas: return "Esquirlas";
            case TipoBonusEquipo.GlobalDanoJefes: return "Daño jefes";
            case TipoBonusEquipo.GlobalProbCritico: return "Prob. crít.";
            case TipoBonusEquipo.GlobalDanoCritico: return "Daño crít.";

            case TipoBonusEquipo.CombateAtaque: return "Ataque";
            case TipoBonusEquipo.CombateVida: return "Vida";
            case TipoBonusEquipo.CombateDefensa: return "Defensa";
            case TipoBonusEquipo.CombateAtaquePct: return "Ataque";
            case TipoBonusEquipo.CombateVidaPct: return "Vida";
            case TipoBonusEquipo.CombateDefensaPct: return "Defensa";
            case TipoBonusEquipo.CombateProbCritico: return "Prob. crít.";
            case TipoBonusEquipo.CombateVelocidadAtaque: return "Vel. ataque";
            case TipoBonusEquipo.CombateDanoCritico: return "Daño crít.";

            default: return t.ToString();
        }
    }

    private static bool EsPorcentaje(TipoBonusEquipo t)
    {
        switch (t)
        {
            case TipoBonusEquipo.CombateAtaque:
            case TipoBonusEquipo.CombateVida:
            case TipoBonusEquipo.CombateDefensa:
                return false;
            default:
                return true;
        }
    }
}