using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// UI DEL EQUIPO DEL HÉROE-DIOS — rejilla de 9 slots (un solo loadout).
// Pinta los slots, abre el popup de inventario por slot y el panel de stats,
// y muestra el poder del equipo. Inventario temporal + botón debug opcionales.
// ─────────────────────────────────────────────────────────────────────────────
public class UIEquipoDios : MonoBehaviour
{
    [Header("Slots (los 9 widgets de la rejilla)")]
    [SerializeField] private UISlotEquipo[] slots;

    [Header("Textos")]
    [SerializeField] private TextMeshProUGUI textoPoder; // número de poder del equipo

    [Header("Inventario temporal (opcional, para testear)")]
    [SerializeField] private Transform contenedorInventario;
    [SerializeField] private GameObject prefabFila;

    [Header("Refs")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private UIPopupInventarioSlot popupInventario;
    [SerializeField] private UIPanelStatsDios panelStats;

    [Header("Debug")]
    [SerializeField] private int pisoDebug = 100;

    private bool slotsInicializados;

    private void OnEnable()
    {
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

        var vistas = new HashSet<PosicionEquipo>();
        foreach (UISlotEquipo slot in slots)
        {
            if (slot == null) continue;

            if (!vistas.Add(slot.posicion))
                Debug.LogWarning($"[Equipo] Posición duplicada en la rejilla: {slot.posicion} (GO '{slot.gameObject.name}').", slot);

            UISlotEquipo s = slot;
            s.Inicializar(() => SlotPulsado(s.posicion));
        }
        slotsInicializados = true;
    }

    // ─── Botones ─────────────────────────────────────────────────────────────
    public void AbrirStats()
    {
        if (panelStats != null) panelStats.Abrir();
    }

    private void SlotPulsado(PosicionEquipo pos)
    {
        if (GestorEquipoDios.Instance == null) return;

        if (popupInventario != null)
            popupInventario.Abrir(EquipoUtils.SlotDePosicion(pos), pos);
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
        GestorEquipoDios.Instance.NotificarDrop(item);

        if (gameManager != null) gameManager.GuardarPartida();
    }

    // ─── Pintado ─────────────────────────────────────────────────────────────
    private void Refrescar()
    {
        if (GestorEquipoDios.Instance == null) return;

        if (slots != null)
        {
            foreach (UISlotEquipo slot in slots)
            {
                if (slot == null) continue;
                slot.Pintar(GestorEquipoDios.Instance.ObtenerEquipado(slot.posicion));
            }
        }

        if (contenedorInventario != null && prefabFila != null)
        {
            LimpiarHijos(contenedorInventario);
            foreach (ItemEquipo item in GestorEquipoDios.Instance.inventario)
            {
                UIItemEquipoFila fila = Instantiate(prefabFila, contenedorInventario).GetComponent<UIItemEquipoFila>();
                ItemEquipo itemCap = item;
                fila.Configurar(EquipoTextos.Describir(item), () =>
                {
                    GestorEquipoDios.Instance.Equipar(itemCap);
                    if (gameManager != null) gameManager.GuardarPartida();
                });
            }
        }

        if (textoPoder != null)
            textoPoder.text = $"Poder: {GestorEquipoDios.Instance.CalcularPoderEquipo()}";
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

    // Ficha multilínea para el panel de stats de un item (tier+slot, stat base, bonus y poder).
    public static string DescribirDetallado(ItemEquipo item)
    {
        if (item == null) return "<color=#777777>Selecciona una pieza</color>";

        string cab = $"<color={ColorTier(item.tier)}><b>{EtiquetaTier(item.tier)} · {item.slot}</b></color>  <size=80%>(piso {item.nivelItem})</size>";
        string baseTxt = $"\n{EtiquetaStat(item.statBaseTipo)}: <b>{Valor(item.statBaseValor, EsPorcentaje(item.statBaseTipo))}</b>";

        string bonusTxt = "";
        if (item.bonus != null && item.bonus.Count > 0)
        {
            foreach (BonusEquipo b in item.bonus)
                bonusTxt += $"\n+{Valor(b.valor, EsPorcentaje(b.tipo))} {EtiquetaBonus(b.tipo)}";
        }

        string poderTxt = $"\n<size=85%>Poder: <b>{EquipoPoder.PoderItem(item)}</b></size>";

        return cab + baseTxt + bonusTxt + poderTxt;
    }

    // Resumen breve para mostrar dentro de un slot (tier + stat base).
    public static string ResumenCorto(ItemEquipo item)
    {
        if (item == null) return "vacío";

        string tier = $"<color={ColorTier(item.tier)}>{EtiquetaTier(item.tier)}</color>";
        string baseTxt = $"{EtiquetaStat(item.statBaseTipo)} {Valor(item.statBaseValor, EsPorcentaje(item.statBaseTipo))}";
        return $"{tier}\n{baseTxt}";
    }

    public static string ResumenGlobales(GestorEquipoDios g)
    {
        if (g == null) return "";
        return $"Esquirlas  +{Pct(g.ObtenerBonusGlobal(TipoBonusEquipo.GlobalEsquirlas))}";
    }

    public static string ResumenCombate(GestorEquipoDios g)
    {
        if (g == null) return "";
        return
            $"Ataque  {Num(g.ObtenerAtaque())}\n" +
            $"Vida  {Num(g.ObtenerVida())}\n" +
            $"Defensa  {Num(g.ObtenerDefensa())}\n" +
            $"Prob. crítico  {Pct(g.ObtenerProbCritico())}\n" +
            $"Daño crítico  +{Pct(g.ObtenerDanoCritico())}\n" +
            $"Vel. ataque  +{Pct(g.ObtenerVelocidadAtaque())}";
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
    public static string EtiquetaTier(TierEquipo t)
    {
        switch (t)
        {
            case TierEquipo.Tier1: return "Residual";
            case TierEquipo.Tier2: return "Civil";
            case TierEquipo.Tier3: return "Aleación";
            case TierEquipo.Tier4: return "Sintonizado";
            case TierEquipo.Tier5: return "Táctico";
            case TierEquipo.Tier6: return "Militar";
            case TierEquipo.Tier7: return "Prototipo";
            case TierEquipo.Tier8: return "Ejecutivo";
            case TierEquipo.Tier9: return "Glitch";
            case TierEquipo.Tier10: return "Singularidad";
            default: return t.ToString();
        }
    }

    private static string ColorTier(TierEquipo t)
    {
        switch (t)
        {
            case TierEquipo.Tier1: return "#9CA3AF";   // gris
            case TierEquipo.Tier2: return "#F1F5F9";   // blanco
            case TierEquipo.Tier3: return "#34D399";   // verde esmeralda
            case TierEquipo.Tier4: return "#22D3EE";   // cian
            case TierEquipo.Tier5: return "#2563EB";   // azul cobalto
            case TierEquipo.Tier6: return "#EC4899";   // magenta
            case TierEquipo.Tier7: return "#F97316";   // naranja
            case TierEquipo.Tier8: return "#FBBF24";   // oro
            case TierEquipo.Tier9: return "#EF4444";   // rojo
            case TierEquipo.Tier10: return "#39FF14";  // verde matrix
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

    public static string EtiquetaBonus(TipoBonusEquipo t)
    {
        switch (t)
        {
            case TipoBonusEquipo.GlobalEsquirlas: return "Esquirlas";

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

    public static bool EsPorcentaje(TipoBonusEquipo t)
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

    // Formatea un valor de bonus según su tipo (% o número plano). Público para la UI.
    public static string FormatearValorBonus(TipoBonusEquipo t, double v)
    {
        return Valor(v, EsPorcentaje(t));
    }
}