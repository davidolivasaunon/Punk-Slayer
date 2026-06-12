using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// GESTOR DEL EQUIPAMIENTO DEL HÉROE-DIOS  (modelo de REFERENCIA)
// · inventario = la colección COMPLETA de items (nunca se sacan al equipar).
// · cada loadout (Pisos / Dios) guarda REFERENCIAS a items del inventario.
//   → los dos loadouts son independientes y el MISMO item puede ir en ambos.
// Del loadout de PISOS se aplican los bonus globales (idle); del de DIOS, los
// stats de combate (arena/mazmorras).
// ─────────────────────────────────────────────────────────────────────────────
public class GestorEquipoDios : MonoBehaviour
{
    public static GestorEquipoDios Instance { get; private set; }

    public event Action OnEquipoCambiado;

    public List<ItemEquipo> inventario = new List<ItemEquipo>();

    private ItemEquipo[] loadoutPisos;
    private ItemEquipo[] loadoutDios;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        int n = EquipoUtils.NumPosiciones();
        loadoutPisos = new ItemEquipo[n];
        loadoutDios = new ItemEquipo[n];
    }

    private ItemEquipo[] Loadout(TipoLoadout tipo)
    {
        return tipo == TipoLoadout.Pisos ? loadoutPisos : loadoutDios;
    }

    // ─── Inventario ──────────────────────────────────────────────────────────
    public void AnadirAlInventario(ItemEquipo item)
    {
        if (item == null) return;
        inventario.Add(item);
        OnEquipoCambiado?.Invoke();
    }

    // Borra un item de la colección y de cualquier loadout que lo referencie
    // (para vender/fundir en el futuro).
    public void EliminarDeColeccion(ItemEquipo item)
    {
        if (item == null) return;
        QuitarReferencias(loadoutPisos, item);
        QuitarReferencias(loadoutDios, item);
        inventario.Remove(item);
        OnEquipoCambiado?.Invoke();
    }

    private void QuitarReferencias(ItemEquipo[] set, ItemEquipo item)
    {
        if (set == null) return;
        for (int i = 0; i < set.Length; i++)
            if (set[i] == item) set[i] = null;
    }

    // ─── Equipar / desequipar (referencia, NO se mueve del inventario) ───────
    public bool Equipar(ItemEquipo item, TipoLoadout loadout, PosicionEquipo pos)
    {
        if (item == null) return false;
        if (EquipoUtils.SlotDePosicion(pos) != item.slot) return false; // no encaja
        if (!inventario.Contains(item)) return false;                   // debe estar en la colección

        Loadout(loadout)[(int)pos] = item;
        OnEquipoCambiado?.Invoke();
        return true;
    }

    // Equipa eligiendo posición automáticamente (primer hueco válido libre; si no, el primero).
    public bool Equipar(ItemEquipo item, TipoLoadout loadout)
    {
        if (item == null) return false;

        PosicionEquipo[] validas = EquipoUtils.PosicionesValidas(item.slot);
        if (validas.Length == 0) return false;

        ItemEquipo[] set = Loadout(loadout);
        PosicionEquipo elegida = validas[0];
        foreach (PosicionEquipo p in validas)
            if (set[(int)p] == null) { elegida = p; break; }

        return Equipar(item, loadout, elegida);
    }

    public void Desequipar(TipoLoadout loadout, PosicionEquipo pos)
    {
        ItemEquipo[] set = Loadout(loadout);
        if (set[(int)pos] == null) return;

        set[(int)pos] = null;
        OnEquipoCambiado?.Invoke();
    }

    public ItemEquipo ObtenerEquipado(TipoLoadout loadout, PosicionEquipo pos)
    {
        return Loadout(loadout)[(int)pos];
    }

    // True si el item está equipado en esa posición concreta.
    public bool EstaEquipadoEn(ItemEquipo item, TipoLoadout loadout, PosicionEquipo pos)
    {
        return item != null && Loadout(loadout)[(int)pos] == item;
    }

    // ─── Sumas base (genéricas por loadout) ──────────────────────────────────
    private double SumaBonus(ItemEquipo[] set, TipoBonusEquipo tipo)
    {
        double total = 0.0;
        for (int i = 0; i < set.Length; i++)
        {
            ItemEquipo item = set[i];
            if (item == null || item.bonus == null) continue;
            for (int b = 0; b < item.bonus.Count; b++)
                if (item.bonus[b].tipo == tipo) total += item.bonus[b].valor;
        }
        return total;
    }

    private double SumaStatBase(ItemEquipo[] set, StatCombate stat)
    {
        double total = 0.0;
        for (int i = 0; i < set.Length; i++)
        {
            ItemEquipo item = set[i];
            if (item != null && item.statBaseTipo == stat) total += item.statBaseValor;
        }
        return total;
    }

    // ─── Agregados GLOBALES (por loadout) ────────────────────────────────────
    public double ObtenerBonusGlobalDe(TipoLoadout loadout, TipoBonusEquipo tipo)
    {
        return SumaBonus(Loadout(loadout), tipo);
    }

    // El que aplica al juego: el loadout de Pisos.
    public double ObtenerBonusGlobal(TipoBonusEquipo tipo)
    {
        return ObtenerBonusGlobalDe(TipoLoadout.Pisos, tipo);
    }

    // ─── Agregados de COMBATE (por loadout) ──────────────────────────────────
    public double ObtenerAtaqueDe(TipoLoadout l)
    {
        double plano = SumaStatBase(Loadout(l), StatCombate.Dano) + SumaBonus(Loadout(l), TipoBonusEquipo.CombateAtaque);
        return plano * (1.0 + SumaBonus(Loadout(l), TipoBonusEquipo.CombateAtaquePct));
    }

    public double ObtenerVidaDe(TipoLoadout l)
    {
        double plano = SumaStatBase(Loadout(l), StatCombate.Vida) + SumaBonus(Loadout(l), TipoBonusEquipo.CombateVida);
        return plano * (1.0 + SumaBonus(Loadout(l), TipoBonusEquipo.CombateVidaPct));
    }

    public double ObtenerDefensaDe(TipoLoadout l)
    {
        double plano = SumaStatBase(Loadout(l), StatCombate.Defensa) + SumaBonus(Loadout(l), TipoBonusEquipo.CombateDefensa);
        return plano * (1.0 + SumaBonus(Loadout(l), TipoBonusEquipo.CombateDefensaPct));
    }

    public double ObtenerProbCriticoDe(TipoLoadout l)
    {
        return SumaStatBase(Loadout(l), StatCombate.ProbCritico) + SumaBonus(Loadout(l), TipoBonusEquipo.CombateProbCritico);
    }

    public double ObtenerDanoCriticoDe(TipoLoadout l)
    {
        return SumaStatBase(Loadout(l), StatCombate.DanoCritico) + SumaBonus(Loadout(l), TipoBonusEquipo.CombateDanoCritico);
    }

    public double ObtenerVelocidadAtaqueDe(TipoLoadout l)
    {
        return SumaBonus(Loadout(l), TipoBonusEquipo.CombateVelocidadAtaque);
    }

    // Los que aplican al juego: el loadout del Dios.
    public double ObtenerAtaqueDios()      { return ObtenerAtaqueDe(TipoLoadout.Dios); }
    public double ObtenerVidaDios()        { return ObtenerVidaDe(TipoLoadout.Dios); }
    public double ObtenerDefensaDios()     { return ObtenerDefensaDe(TipoLoadout.Dios); }
    public double ObtenerProbCriticoDios() { return ObtenerProbCriticoDe(TipoLoadout.Dios); }
    public double ObtenerDanoCriticoDios() { return ObtenerDanoCriticoDe(TipoLoadout.Dios); }
    public double ObtenerVelocidadAtaqueDios() { return ObtenerVelocidadAtaqueDe(TipoLoadout.Dios); }

    // ─── Persistencia (paso 4) ───────────────────────────────────────────────
    public List<ItemEquipo> ExportarLoadout(TipoLoadout loadout)
    {
        List<ItemEquipo> lista = new List<ItemEquipo>();
        ItemEquipo[] set = Loadout(loadout);
        for (int i = 0; i < set.Length; i++)
            if (set[i] != null) lista.Add(set[i]);
        return lista;
    }

    public void ImportarEstado(List<ItemEquipo> inv, List<ItemEquipo> piezasPisos, List<ItemEquipo> piezasDios)
    {
        int n = EquipoUtils.NumPosiciones();
        loadoutPisos = new ItemEquipo[n];
        loadoutDios = new ItemEquipo[n];
        inventario = inv != null ? new List<ItemEquipo>(inv) : new List<ItemEquipo>();

        ColocarReferencias(loadoutPisos, piezasPisos);
        ColocarReferencias(loadoutDios, piezasDios);

        OnEquipoCambiado?.Invoke();
    }

    // Coloca cada pieza equipada apuntando al MISMO objeto del inventario (por id).
    private void ColocarReferencias(ItemEquipo[] set, List<ItemEquipo> piezas)
    {
        if (piezas == null) return;
        foreach (ItemEquipo guardada in piezas)
        {
            if (guardada == null) continue;

            ItemEquipo real = inventario.Find(it => it != null && it.id == guardada.id);
            if (real == null) { inventario.Add(guardada); real = guardada; }

            PosicionEquipo[] validas = EquipoUtils.PosicionesValidas(real.slot);
            PosicionEquipo destino = validas.Length > 0 ? validas[0] : PosicionEquipo.Arma;
            foreach (PosicionEquipo p in validas)
                if (set[(int)p] == null) { destino = p; break; }

            set[(int)destino] = real;
        }
    }
}