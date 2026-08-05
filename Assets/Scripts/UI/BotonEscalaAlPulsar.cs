using UnityEngine;
using UnityEngine.EventSystems;
using PrimeTween;

// Feedback tactil simple para botones que son solo un icono (sin caja de
// fondo ni texto, como los de la barra de navegacion inferior, #45): al no
// haber cambio de color que se note, sin esto apenas se percibe que se ha
// pulsado. Encoge el boton al pulsar y vuelve a su tamano al soltar.
//
// Uso: añadir este componente al mismo GameObject que tiene el Button
// (o el Image del icono). No requiere configurar nada mas, los valores
// por defecto ya dan un "click" visible pero sutil.
[RequireComponent(typeof(RectTransform))]
public class BotonEscalaAlPulsar : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Tooltip("Escala relativa al pulsar (1 = sin cambio). 0.88 = encoge un 12%.")]
    public float escalaAlPulsar = 0.88f;

    [Tooltip("Duracion de la animacion, tanto al encoger como al volver.")]
    public float duracion = 0.08f;

    private RectTransform rect;
    private Vector3 escalaOriginal;

    void Awake()
    {
        rect = (RectTransform)transform;
        escalaOriginal = rect.localScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        Tween.StopAll(rect);
        Tween.Scale(rect, escalaOriginal * escalaAlPulsar, duracion, Ease.OutQuad);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Volver();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // Si el dedo/raton se sale del boton mientras seguia pulsado, tambien
        // hay que recuperar el tamano o se quedaria encogido para siempre.
        Volver();
    }

    private void Volver()
    {
        Tween.StopAll(rect);
        Tween.Scale(rect, escalaOriginal, duracion, Ease.OutBack);
    }
}
