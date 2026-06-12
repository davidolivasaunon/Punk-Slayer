using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// CATÁLOGO DE ARTE DEL EQUIPO
// Mapea (slot, tier, idArte) → Sprite. Cada combinación de tipo de pieza Y rareza
// tiene su propia pool de imágenes (p. ej. Arma+Común → 2 artes, Arma+Raro → otros 2…).
// Al generar un item se le asigna un idArte aleatorio de la pool de su (slot, tier),
// y aquí se resuelve al pintarlo. Rellena las pools en el inspector cuando tengas el arte.
// ─────────────────────────────────────────────────────────────────────────────
public class CatalogoArteEquipo : MonoBehaviour
{
    public static CatalogoArteEquipo Instance { get; private set; }

    [System.Serializable]
    public class PoolArte
    {
        public SlotEquipo slot;
        public TierEquipo tier;
        public List<Sprite> sprites = new List<Sprite>();
    }

    [Tooltip("Una entrada por combinación de pieza + rareza, con su pool de imágenes.")]
    public List<PoolArte> pools = new List<PoolArte>();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // Cuántos sprites hay en la pool de un (slot, tier) (lo usa el generador para el idArte).
    public int Cantidad(SlotEquipo slot, TierEquipo tier)
    {
        PoolArte p = Buscar(slot, tier);
        return (p != null && p.sprites != null) ? p.sprites.Count : 0;
    }

    // Sprite concreto de un (slot, tier) por su idArte (null si aún no hay arte).
    public Sprite Obtener(SlotEquipo slot, TierEquipo tier, int idArte)
    {
        PoolArte p = Buscar(slot, tier);
        if (p == null || p.sprites == null || p.sprites.Count == 0) return null;

        if (idArte < 0 || idArte >= p.sprites.Count) idArte = 0;
        return p.sprites[idArte];
    }

    private PoolArte Buscar(SlotEquipo slot, TierEquipo tier)
    {
        for (int i = 0; i < pools.Count; i++)
            if (pools[i] != null && pools[i].slot == slot && pools[i].tier == tier)
                return pools[i];
        return null;
    }
}