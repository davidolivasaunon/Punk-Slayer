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
    public Image imagenHeroe; // Image de arriba del popup; se enlaza a heroe.fotoDelHeroe
    public Transform contenedorTarjetas;
    public UITarjetaMejora prefabTarjetaMejora;

    [Header("Botones")]
    public Button botonCerrar;

    private GameManager gameManager;
    private int indiceHeroeActual = -1;

    [Header("Refresco automático")]
    [SerializeField] private bool refrescarMientrasEstaAbierto = true;
    [SerializeField] private float intervaloRefresco = 0.15f;

    private float tiempoDesdeUltimoRefresco = 0f;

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

    private void Update()
    {
        if (!refrescarMientrasEstaAbierto)
            return;

        if (panelCompleto == null || !panelCompleto.activeInHierarchy)
            return;

        tiempoDesdeUltimoRefresco += Time.unscaledDeltaTime;

        if (tiempoDesdeUltimoRefresco < intervaloRefresco)
            return;

        tiempoDesdeUltimoRefresco = 0f;

        ActualizarTarjetasGeneradas();
    }

    public void Mostrar(GameManager manager, int indiceHeroe)
    {
        gameManager = manager;
        indiceHeroeActual = indiceHeroe;
        tiempoDesdeUltimoRefresco = 0f;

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

        // Enlaza la imagen del popup con la foto real del héroe mostrado.
        // Fallback: si el héroe no tiene foto, se conserva el sprite puesto a mano
        // en el inspector (y si tampoco hay ninguno, se oculta la Image).
        if (imagenHeroe != null)
        {
            if (heroe.fotoDelHeroe != null)
            {
                imagenHeroe.sprite = heroe.fotoDelHeroe;
                imagenHeroe.enabled = true;
            }
            else
            {
                imagenHeroe.enabled = imagenHeroe.sprite != null;
            }
        }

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

    public void ActualizarTarjetasGeneradas()
    {
        for (int i = tarjetasGeneradas.Count - 1; i >= 0; i--)
        {
            if (tarjetasGeneradas[i] == null)
            {
                tarjetasGeneradas.RemoveAt(i);
                continue;
            }

            tarjetasGeneradas[i].ActualizarTarjeta();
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