using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UITabsSimple : MonoBehaviour
{
    [System.Serializable]
    public class PestañaUI
    {
        public string nombre;
        public Button boton;
        public GameObject panel;
    }

    [Header("Pestañas")]
    public List<PestañaUI> pestañas = new List<PestañaUI>();

    [SerializeField] private int pestañaInicial = 0;

    [Header("Colores opcionales")]
    [SerializeField] private bool cambiarColorBotones = true;
    [SerializeField] private Color colorActiva = new Color(0.35f, 0.95f, 0.45f);
    [SerializeField] private Color colorInactiva = Color.white;

    private void Awake()
    {
        ConfigurarBotones();
        MostrarPestaña(pestañaInicial);
    }

    private void ConfigurarBotones()
    {
        for (int i = 0; i < pestañas.Count; i++)
        {
            int indice = i;

            if (pestañas[i].boton == null)
                continue;

            pestañas[i].boton.onClick.RemoveAllListeners();
            pestañas[i].boton.onClick.AddListener(() => MostrarPestaña(indice));
        }
    }

    public void MostrarPestaña(int indice)
    {
        if (indice < 0 || indice >= pestañas.Count)
            return;

        for (int i = 0; i < pestañas.Count; i++)
        {
            bool activa = i == indice;

            if (pestañas[i].panel != null)
                pestañas[i].panel.SetActive(activa);

            PintarBoton(pestañas[i].boton, activa);
        }
    }

    private void PintarBoton(Button boton, bool activa)
    {
        if (!cambiarColorBotones || boton == null)
            return;

        ColorBlock colores = boton.colors;

        Color color = activa ? colorActiva : colorInactiva;

        colores.normalColor = color;
        colores.selectedColor = color;
        colores.highlightedColor = color;

        boton.colors = colores;
    }
}
