using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// POPUP DE PANTALLA COMPLETA MUTUAMENTE EXCLUSIVO
// Se coloca en la raíz de cada popup a pantalla completa que cuelga directo del
// Canvas (PopupArena, PopupMazmorra, PopupInvestigacion, PopupInventario, el
// aviso de "Ganancias offline"...). Al activarse -SetActive(true) desde
// CUALQUIER botón existente, sin tocar su cableado- cierra a sus hermanos que
// también lleven este componente: nunca puede haber dos abiertos a la vez, así
// que sus cabeceras y fondos dejan de solaparse (p.ej. "Ganancias offline"
// quedándose abierto detrás de la Arena).
// NO lo lleva PanelCombate: es un overlay compartido que se abre A PROPÓSITO
// encima de Mazmorra/Arena durante la animación de combate.
// ─────────────────────────────────────────────────────────────────────────────
[DisallowMultipleComponent]
public class PopupExclusivo : MonoBehaviour
{
    private void OnEnable()
    {
        Transform padre = transform.parent;
        if (padre == null) return;

        for (int i = 0; i < padre.childCount; i++)
        {
            Transform hermano = padre.GetChild(i);
            if (hermano == transform || !hermano.gameObject.activeSelf) continue;

            PopupExclusivo otro = hermano.GetComponent<PopupExclusivo>();
            if (otro != null) hermano.gameObject.SetActive(false);
        }
    }
}
