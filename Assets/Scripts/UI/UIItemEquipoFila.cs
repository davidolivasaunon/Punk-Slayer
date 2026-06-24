using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Fila reutilizable: muestra un texto y ejecuta una acción al pulsar.
// Se usa tanto para los slots del loadout como para los ítems del inventario.
public class UIItemEquipoFila : MonoBehaviour
{
    public TextMeshProUGUI texto;
    public Button boton;

    private Action onClick;

    public void Configurar(string contenido, Action alPulsar)
    {
        if (texto != null)
            texto.text = contenido;

        onClick = alPulsar;

        if (boton != null)
        {
            boton.onClick.RemoveAllListeners();
            boton.onClick.AddListener(() => onClick?.Invoke());
        }
    }
}