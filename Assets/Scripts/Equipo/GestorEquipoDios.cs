using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// GESTOR DEL EQUIPAMIENTO DEL HÉROE-DIOS  (UN SOLO loadout, modelo de referencia)
// · inventario = la colección COMPLETA de items.
// · equipado = referencias a items del inventario (no se sacan al equipar).
// Las piezas dan stats de combate del Dios (arena futura) y, como única global,
// aumento de Esquirlas (solo en accesorios).
// IMPORTANTE: este archivo debe llamarse GestorEquipoDios.cs (igual que la clase).
// ─────────────────────────────────────────────────────────────────────────────
[DisallowMultipleComponent]
public class GestorEquipoDios : MonoBehaviour
{
    public static GestorEquipoDios Instance { get; private set; }

    // ANTI-WIPE: true cuando el estado en memoria del equipo es AUTORITATIVO, es
    // decir, o se cargó de un save (ImportarEstado) o se confirmó "jugador nuevo"
    // (ConfirmarEstadoCargado). Mientras sea false, el estado actual NO refleja el
    // guardado bueno (timing de arranque, singleton aún sin poblar) y NO debe
    // persistirse encima del save: lo machacaría con vacío. Lo consulta
    // GameManager.ConstruirSaveData antes de volcar el equipo.
    public bool EstadoCargado { get; private set; }

    // Estado pendiente de aplicar/confirmar si el singleton todavía no existía
    // cuando el GameManager cargó la partida. Estáticos para sobrevivir al hueco
    // temporal entre AplicarSaveData y el Awake de este gestor.
    private static List<ItemEquipo> _pendienteInventario;
    private static List<ItemEquipo> _pendientePiezas;
    private static List<int> _pendientePosiciones;
    private static bool _hayCargaPendiente;
    private static bool _hayConfirmacionPendiente;

    public event Action OnEquipoCambiado;
    public event Action<ItemEquipo> OnItemDropeado;
    public event Action OnDropsNuevosCambiado; // para el botón/badge de "botín nuevo"

    public List<ItemEquipo> inventario = new List<ItemEquipo>();

    // Items caídos que el jugador aún no ha visto (notificación; no se persiste).
    private readonly List<ItemEquipo> dropsNuevos = new List<ItemEquipo>();
    public IReadOnlyList<ItemEquipo> DropsNuevos => dropsNuevos;
    public int NumDropsNuevos => dropsNuevos.Count;
    public bool HayDropsNuevos => dropsNuevos.Count > 0;

    private ItemEquipo[] equipado;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        equipado = new ItemEquipo[EquipoUtils.NumPosiciones()];

        // Consumimos cualquier carga/confirmación que llegara ANTES de que este
        // singleton existiera (el GameManager cargó la partida con Instance==null).
        if (_hayCargaPendiente)
        {
            ImportarEstado(_pendienteInventario, _pendientePiezas, _pendientePosiciones);
            _pendienteInventario = null; _pendientePiezas = null; _pendientePosiciones = null;
            _hayCargaPendiente = false;
            _hayConfirmacionPendiente = false;
        }
        else if (_hayConfirmacionPendiente)
        {
            EstadoCargado = true;
            _hayConfirmacionPendiente = false;
        }

        if (GameManager.LogEquipo)
            Debug.Log($"[EquipoDebug] GestorEquipoDios.Awake  inventario={inventario.Count}  EstadoCargado={EstadoCargado}");
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        if (GameManager.LogEquipo)
            Debug.Log($"[EquipoDebug] GestorEquipoDios.OnDestroy  inventario={inventario.Count}");
        Instance = null;
    }

    // ─── API estática anti-wipe (no depende de que Instance exista ahora) ─────
    // Aplica un estado de equipo CARGADO de un save. Si el singleton aún no existe
    // (timing de arranque), lo ALMACENA y se aplicará en su Awake, en vez de
    // descartarlo en silencio. Marca el estado como autoritativo (EstadoCargado).
    public static void AplicarEstadoCargado(List<ItemEquipo> inv, List<ItemEquipo> piezas, List<int> posiciones)
    {
        if (Instance != null)
        {
            Instance.ImportarEstado(inv, piezas, posiciones);
        }
        else
        {
            _pendienteInventario = inv;
            _pendientePiezas = piezas;
            _pendientePosiciones = posiciones;
            _hayCargaPendiente = true;
            _hayConfirmacionPendiente = false;
        }
    }

    // Confirma que el estado ACTUAL en memoria es autoritativo (caso "jugador
    // nuevo" o "cuenta sin partida previa": no había nada que cargar y el equipo
    // actual —vacío o no— es el real). No borra nada; solo habilita persistirlo.
    // Si el singleton aún no existe, se confirma en su Awake.
    public static void ConfirmarEstadoCargado()
    {
        if (Instance != null) Instance.EstadoCargado = true;
        else if (!_hayCargaPendiente) _hayConfirmacionPendiente = true;
    }

    // Avisa de un cambio externo en un item (p. ej. un reroll de sus bonus) para
    // que se recalculen stats del Dios y se refresque la UI/ranking.
    public void NotificarCambio()
    {
        OnEquipoCambiado?.Invoke();
    }

    // ─── Inventario ──────────────────────────────────────────────────────────
    public void AnadirAlInventario(ItemEquipo item)
    {
        if (item == null) return;
        inventario.Add(item);
        OnEquipoCambiado?.Invoke();
    }

    public void NotificarDrop(ItemEquipo item)
    {
        if (item == null) return;
        if (!dropsNuevos.Contains(item)) dropsNuevos.Add(item);
        OnItemDropeado?.Invoke(item);
        OnDropsNuevosCambiado?.Invoke();
    }

    // Saca un item de la lista de "nuevos" (al equiparlo o gestionarlo).
    public void QuitarDropNuevo(ItemEquipo item)
    {
        if (item == null) return;
        if (dropsNuevos.Remove(item)) OnDropsNuevosCambiado?.Invoke();
    }

    // Marca todos como vistos (apaga el badge).
    public void LimpiarDropsNuevos()
    {
        if (dropsNuevos.Count == 0) return;
        dropsNuevos.Clear();
        OnDropsNuevosCambiado?.Invoke();
    }

    // Borra un item de la colección y lo desequipa si estaba puesto (vender/fundir).
    public void EliminarDeColeccion(ItemEquipo item)
    {
        if (item == null) return;
        for (int i = 0; i < equipado.Length; i++)
            if (equipado[i] == item) equipado[i] = null;
        inventario.Remove(item);
        if (dropsNuevos.Remove(item)) OnDropsNuevosCambiado?.Invoke();
        OnEquipoCambiado?.Invoke();
    }

    // Borra varias piezas de golpe (venta múltiple). Dispara los eventos UNA sola
    // vez al final para no recalcular el equipo N veces.
    public void EliminarVariasDeColeccion(IEnumerable<ItemEquipo> items)
    {
        if (items == null) return;

        bool nuevosCambiaron = false;
        bool algoBorrado = false;
        foreach (ItemEquipo item in items)
        {
            if (item == null) continue;
            for (int i = 0; i < equipado.Length; i++)
                if (equipado[i] == item) equipado[i] = null;
            if (inventario.Remove(item)) algoBorrado = true;
            if (dropsNuevos.Remove(item)) nuevosCambiaron = true;
        }

        if (nuevosCambiaron) OnDropsNuevosCambiado?.Invoke();
        if (algoBorrado) OnEquipoCambiado?.Invoke();
    }

    // ─── Equipar / desequipar (referencia, NO se mueve del inventario) ───────
    public bool Equipar(ItemEquipo item, PosicionEquipo pos)
    {
        if (item == null) return false;
        if (EquipoUtils.SlotDePosicion(pos) != item.slot) return false;
        if (!inventario.Contains(item)) return false;

        // La misma pieza no puede ocupar dos posiciones: la quitamos de cualquier otra.
        for (int i = 0; i < equipado.Length; i++)
            if (equipado[i] == item) equipado[i] = null;

        equipado[(int)pos] = item;
        OnEquipoCambiado?.Invoke();
        return true;
    }

    // Equipa en el primer hueco válido libre (o el primero si todos llenos).
    public bool Equipar(ItemEquipo item)
    {
        if (item == null) return false;

        PosicionEquipo[] validas = EquipoUtils.PosicionesValidas(item.slot);
        if (validas.Length == 0) return false;

        PosicionEquipo elegida = validas[0];
        foreach (PosicionEquipo p in validas)
            if (equipado[(int)p] == null) { elegida = p; break; }

        return Equipar(item, elegida);
    }

    public void Desequipar(PosicionEquipo pos)
    {
        if (equipado[(int)pos] == null) return;
        equipado[(int)pos] = null;
        OnEquipoCambiado?.Invoke();
    }

    public ItemEquipo ObtenerEquipado(PosicionEquipo pos)
    {
        return equipado[(int)pos];
    }

    public bool EstaEquipadoEn(ItemEquipo item, PosicionEquipo pos)
    {
        return item != null && equipado[(int)pos] == item;
    }

    // True si el item está equipado en cualquier posición.
    public bool EstaEquipado(ItemEquipo item)
    {
        if (item == null) return false;
        for (int i = 0; i < equipado.Length; i++)
            if (equipado[i] == item) return true;
        return false;
    }

    // ─── Sumas ───────────────────────────────────────────────────────────────
    private double SumaBonus(TipoBonusEquipo tipo)
    {
        double total = 0.0;
        for (int i = 0; i < equipado.Length; i++)
        {
            ItemEquipo item = equipado[i];
            if (item == null || item.bonus == null) continue;
            for (int b = 0; b < item.bonus.Count; b++)
                if (item.bonus[b].tipo == tipo) total += item.bonus[b].valor;
        }
        return total;
    }

    private double SumaStatBase(StatCombate stat)
    {
        double total = 0.0;
        for (int i = 0; i < equipado.Length; i++)
        {
            ItemEquipo item = equipado[i];
            if (item != null && item.statBaseTipo == stat) total += item.statBaseValor;
        }
        return total;
    }

    // ─── Global (idle): por ahora solo Esquirlas ─────────────────────────────
    public double ObtenerBonusGlobal(TipoBonusEquipo tipo)
    {
        return SumaBonus(tipo);
    }

    // ─── Combate (Dios): para la arena futura ────────────────────────────────
    public double ObtenerAtaque()
    {
        double plano = SumaStatBase(StatCombate.Dano) + SumaBonus(TipoBonusEquipo.CombateAtaque);
        return plano * (1.0 + SumaBonus(TipoBonusEquipo.CombateAtaquePct));
    }

    public double ObtenerVida()
    {
        double plano = SumaStatBase(StatCombate.Vida) + SumaBonus(TipoBonusEquipo.CombateVida);
        return plano * (1.0 + SumaBonus(TipoBonusEquipo.CombateVidaPct));
    }

    public double ObtenerDefensa()
    {
        double plano = SumaStatBase(StatCombate.Defensa) + SumaBonus(TipoBonusEquipo.CombateDefensa);
        return plano * (1.0 + SumaBonus(TipoBonusEquipo.CombateDefensaPct));
    }

    public double ObtenerProbCritico()
    {
        return SumaStatBase(StatCombate.ProbCritico) + SumaBonus(TipoBonusEquipo.CombateProbCritico);
    }

    public double ObtenerDanoCritico()
    {
        return SumaStatBase(StatCombate.DanoCritico) + SumaBonus(TipoBonusEquipo.CombateDanoCritico);
    }

    public double ObtenerVelocidadAtaque()
    {
        return SumaBonus(TipoBonusEquipo.CombateVelocidadAtaque);
    }

    // ─── Poder de COMBATE del héroe (para el ranking / display) ──────────────
    // Ya NO suma el poder de cada pieza: agrega los stats del héroe (igual que
    // StatsCombate.DesdeDios) y deja que EquipoPoder los combine en un único poder
    // que refleja aguante (vida+defensa) y daño real (con crítico y velocidad).
    public long CalcularPoderEquipo()
    {
        StatsCombate s = new StatsCombate(
            ObtenerAtaque(),
            ObtenerVida(),
            ObtenerDefensa(),
            ObtenerProbCritico(),
            ObtenerDanoCritico(),
            StatsCombate.VELOCIDAD_BASE + ObtenerVelocidadAtaque());
        return EquipoPoder.PoderCombate(s);
    }

    // ─── Persistencia ────────────────────────────────────────────────────────
    public List<ItemEquipo> ExportarEquipado()
    {
        List<ItemEquipo> lista = new List<ItemEquipo>();
        for (int i = 0; i < equipado.Length; i++)
            if (equipado[i] != null) lista.Add(equipado[i]);
        return lista;
    }

    public List<int> ExportarPosiciones()
    {
        List<int> posiciones = new List<int>();
        for (int i = 0; i < equipado.Length; i++)
            if (equipado[i] != null) posiciones.Add(i);
        return posiciones;
    }

    public void ImportarEstado(List<ItemEquipo> inv, List<ItemEquipo> piezas, List<int> posiciones)
    {
        if (GameManager.LogEquipo)
            Debug.Log($"[EquipoDebug] ImportarEstado  inv={(inv?.Count ?? 0)}  piezas={(piezas?.Count ?? 0)}");

        equipado = new ItemEquipo[EquipoUtils.NumPosiciones()];
        inventario = inv != null ? new List<ItemEquipo>(inv) : new List<ItemEquipo>();

        // El estado en memoria pasa a ser AUTORITATIVO: ya se puede persistir.
        EstadoCargado = true;

        if (piezas != null)
        {
            bool hayPos = posiciones != null && posiciones.Count == piezas.Count;

            for (int idx = 0; idx < piezas.Count; idx++)
            {
                ItemEquipo guardada = piezas[idx];
                if (guardada == null) continue;

                // Apunta al MISMO objeto del inventario (por id).
                ItemEquipo real = inventario.Find(it => it != null && it.id == guardada.id);
                if (real == null) { inventario.Add(guardada); real = guardada; }

                if (hayPos)
                {
                    int p = posiciones[idx];
                    if (p >= 0 && p < equipado.Length && EquipoUtils.SlotDePosicion((PosicionEquipo)p) == real.slot)
                    {
                        equipado[p] = real;
                        continue;
                    }
                }

                // Sin posición válida: primer hueco válido libre.
                PosicionEquipo[] validas = EquipoUtils.PosicionesValidas(real.slot);
                PosicionEquipo destino = validas.Length > 0 ? validas[0] : PosicionEquipo.Arma;
                foreach (PosicionEquipo p in validas)
                    if (equipado[(int)p] == null) { destino = p; break; }

                equipado[(int)destino] = real;
            }
        }

        OnEquipoCambiado?.Invoke();
    }
}