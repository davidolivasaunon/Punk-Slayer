using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class DetectorPulsacionHabilidad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private UIHeroe uiHeroePadre;
    private int indiceHabilidad;
    private bool pulsado = false;
    private Coroutine corrutinaTiempo;

    // Inicializamos desde el script UIHeroe
    public void Inicializar(UIHeroe padre, int indice)
    {
        uiHeroePadre = padre;
        indiceHabilidad = indice;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pulsado = true;
        // Arranca cuenta atrás de 0.4s antes de mostrar el bocadillo
        corrutinaTiempo = StartCoroutine(ContadorParaMostrarInfo());
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (pulsado)
        {
            if (corrutinaTiempo != null) StopCoroutine(corrutinaTiempo);
            pulsado = false;
            uiHeroePadre.OcultarTooltip();
        }
    }

    private IEnumerator ContadorParaMostrarInfo()
    {
        yield return new WaitForSeconds(0.4f); 
        if (pulsado)
        {
            uiHeroePadre.MostrarTooltip(indiceHabilidad);
        }
    }

    private void OnDisable()
    {
        pulsado = false;
        if (corrutinaTiempo != null) StopCoroutine(corrutinaTiempo);
    }
}