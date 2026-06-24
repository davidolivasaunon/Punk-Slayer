using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// CATÁLOGO DE COMBATIENTES  (registro, ScriptableObject)
// · Lista central de todas las FichaCombatiente del juego. Resuelve id → ficha.
// · Es el único sitio que hay que tocar para "dar de alta" un personaje nuevo:
//   se crea su ficha y se arrastra aquí.
//
// Crear: clic derecho en Project ▸ Create ▸ Punk Slayer ▸ Catálogo de Combatientes.
// ─────────────────────────────────────────────────────────────────────────────
[CreateAssetMenu(menuName = "Punk Slayer/Catálogo de Combatientes", fileName = "CatalogoCombatientes")]
public class CatalogoCombatientes : ScriptableObject
{
    [Tooltip("Todas las fichas del juego (héroes jugables y enemigos).")]
    public List<FichaCombatiente> fichas = new List<FichaCombatiente>();

    // Busca una ficha por su id. Devuelve null si no existe.
    public FichaCombatiente Buscar(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < fichas.Count; i++)
            if (fichas[i] != null && fichas[i].id == id)
                return fichas[i];
        return null;
    }

    // Devuelve solo los héroes seleccionables por el jugador (para el menú de avatar).
    public List<FichaCombatiente> HeroesJugables()
    {
        List<FichaCombatiente> r = new List<FichaCombatiente>();
        for (int i = 0; i < fichas.Count; i++)
            if (fichas[i] != null && fichas[i].esHeroeJugable)
                r.Add(fichas[i]);
        return r;
    }

    // Héroe por defecto (el primero jugable, o el primero de la lista como último recurso).
    // Sirve de fallback cuando el save no trae avatar o trae uno desconocido.
    public FichaCombatiente HeroePorDefecto()
    {
        for (int i = 0; i < fichas.Count; i++)
            if (fichas[i] != null && fichas[i].esHeroeJugable)
                return fichas[i];
        return fichas.Count > 0 ? fichas[0] : null;
    }
}
