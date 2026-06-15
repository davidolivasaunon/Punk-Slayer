using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// CONTROLADOR DE REROLLS  (MonoBehaviour: orquesta chatarra + reroll de bonus)
// · La LÓGICA pura vive en RerollEquipo; aquí se cobra la chatarra, se aplica el
//   roll, se guarda y se avisa a la UI.
// · El ESTADO de bloqueos lo lleva la UI (qué substats están bloqueados); se pasa
//   en cada llamada. Este controlador no guarda "item actual".
//
// Cómo lo usará la UI (cuando se monte):
//   - Mostrar los substats del item con un candado por substat.
//   - Coste a mostrar: ControladorReroll.Instance.Costo(nBloqueados).
//   - Botón Rolear: interactable = PuedeRolear(item, bloqueos).
//   - Al pulsar: Rolear(item, bloqueos) → si true, refrescar la ficha.
//   - Suscribirse a OnRerolled para refrescar tras cada roll.
// ─────────────────────────────────────────────────────────────────────────────
public class ControladorReroll : MonoBehaviour
{
    public static ControladorReroll Instance { get; private set; }

    // Se dispara tras un reroll exitoso (para que la UI repinte el item/chatarra).
    public event Action OnRerolled;

    private GameManager gameManager;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void Start()
    {
        gameManager = FindAnyObjectByType<GameManager>();
    }

    // Coste de un roll con N substats bloqueados (para mostrarlo en la UI).
    public long Costo(int bloqueados)
    {
        return RerollEquipo.Costo(bloqueados);
    }

    // ¿Se puede rolear ya? No todos bloqueados Y hay chatarra suficiente.
    public bool PuedeRolear(ItemEquipo item, IReadOnlyList<bool> bloqueos)
    {
        int nBloq = RerollEquipo.ContarBloqueados(bloqueos);
        if (!RerollEquipo.PuedeRolear(item, nBloq)) return false;

        long chatarra = gameManager != null ? gameManager.ObtenerChatarra() : 0;
        return chatarra >= RerollEquipo.Costo(nBloq);
    }

    // Ejecuta el roll: cobra chatarra, re-rola los substats no bloqueados, guarda
    // y avisa. Devuelve true si se realizó.
    public bool Rolear(ItemEquipo item, IReadOnlyList<bool> bloqueos)
    {
        if (gameManager == null) return false;

        int nBloq = RerollEquipo.ContarBloqueados(bloqueos);
        if (!RerollEquipo.PuedeRolear(item, nBloq)) return false;

        long costo = RerollEquipo.Costo(nBloq);
        if (!gameManager.GastarChatarra(costo)) return false; // sin chatarra suficiente

        RerollEquipo.Rerolear(item, bloqueos);

        // Si la pieza está equipada, recalcular stats del Dios y refrescar UI/ranking.
        if (GestorEquipoDios.Instance != null)
            GestorEquipoDios.Instance.NotificarCambio();

        gameManager.GuardarPartida();
        OnRerolled?.Invoke();
        return true;
    }
}
