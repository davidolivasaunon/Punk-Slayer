using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// ITEM del selector de avatar (una opción de personaje).
// · Va en el PREFAB del botón que el UISelectorAvatar instancia por cada héroe.
// · Configurar() rellena icono + nombre, marca si es el elegido y cablea el clic.
// ─────────────────────────────────────────────────────────────────────────────
public class UIBotonAvatar : MonoBehaviour
{
    [SerializeField] private Image icono;
    [SerializeField] private TextMeshProUGUI nombre;
    [SerializeField] private Button boton;
    [Tooltip("Marca opcional (marco/check) que se enciende si es el avatar actual.")]
    [SerializeField] private GameObject marcaSeleccionado;

    public void Configurar(FichaCombatiente ficha, bool seleccionado, Action<string> alElegir)
    {
        if (ficha == null) return;

        if (icono != null) icono.sprite = ficha.icono;
        if (nombre != null) nombre.text = ficha.nombre;
        if (marcaSeleccionado != null) marcaSeleccionado.SetActive(seleccionado);

        if (boton != null)
        {
            boton.onClick.RemoveAllListeners();
            boton.onClick.AddListener(() => alElegir?.Invoke(ficha.id));
        }
    }
}
