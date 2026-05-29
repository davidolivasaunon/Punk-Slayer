using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PopupMejorasHeroe : MonoBehaviour
{
    [Header("Panel")]
    public GameObject panelCompleto;

    [Header("Contenido")]
    public TextMeshProUGUI textoNombreHeroe;
    public Transform contenedorTarjetas;
    public UITarjetaMejora prefabTarjetaMejora;

    [Header("Botones")]
    public Button botonCerrar;

    private GameManager gameManager;
    private int indiceHeroeActual = -1;

    private readonly List<UITarjetaMejora> tarjetasGeneradas = new List<UITarjetaMejora>();

    private void Awake()
    {
        if (botonCerrar != null)
        {
            botonCerrar.onClick.RemoveAllListeners();
            botonCerrar.onClick.AddListener(Cerrar);
        }

        Cerrar();
    }

    public void Mostrar(GameManager manager, int indiceHeroe)
    {
        gameManager = manager;
        indiceHeroeActual = indiceHeroe;

        if (panelCompleto != null)
            panelCompleto.SetActive(true);

        Refrescar();
    }

    public void Cerrar()
    {
        if (panelCompleto != null)
            panelCompleto.SetActive(false);
    }

    public void Refrescar()
    {
        BorrarTarjetas();

        if (gameManager == null) return;
        if (indiceHeroeActual < 0 || indiceHeroeActual >= gameManager.listaHeroes.Count) return;
        if (contenedorTarjetas == null) return;
        if (prefabTarjetaMejora == null) return;

        Heroe heroe = gameManager.listaHeroes[indiceHeroeActual];

        if (textoNombreHeroe != null)
            textoNombreHeroe.text = $"Mejoras de {heroe.nombre}";

        for (int i = 0; i < heroe.listaMejoras.Count; i++)
        {
            if (!gameManager.DebeMostrarMejoraEnUI(indiceHeroeActual, i))
                continue;

            UITarjetaMejora nuevaTarjeta = Instantiate(prefabTarjetaMejora, contenedorTarjetas);

            RectTransform rt = nuevaTarjeta.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                rt.localRotation = Quaternion.identity;
                rt.anchoredPosition = Vector2.zero;
            }

            nuevaTarjeta.Configurar(this, gameManager, indiceHeroeActual, i);
            tarjetasGeneradas.Add(nuevaTarjeta);
        }
        Canvas.ForceUpdateCanvases();

        RectTransform rtContenido = contenedorTarjetas as RectTransform;
        if (rtContenido != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(rtContenido);
        }
    }
    

    public void ComprarMejora(int indiceMejora)
    {
        if (gameManager == null) return;

        gameManager.ComprarMejora(indiceHeroeActual, indiceMejora);
        Refrescar();
    }

    private void BorrarTarjetas()
    {
        for (int i = tarjetasGeneradas.Count - 1; i >= 0; i--)
        {
            if (tarjetasGeneradas[i] != null)
                Destroy(tarjetasGeneradas[i].gameObject);
        }

        tarjetasGeneradas.Clear();
    }
}
