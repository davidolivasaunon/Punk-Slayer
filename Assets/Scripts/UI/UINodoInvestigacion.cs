using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// NODO DE UN ÁRBOL DE INVESTIGACIÓN  (tarjeta minimalista)
// · Muestra solo ICONO + NIVEL (y, opcionalmente, un velo de bloqueado y un
//   indicador de investigación en curso).
// · Al pulsar NO investiga: abre el popup de detalle (UIPopupDetalleInvestigacion)
//   a través del panel padre, donde están la info, el coste y los botones.
// Toda la lógica vive en GestorInvestigacion.
// ─────────────────────────────────────────────────────────────────────────────
public class UINodoInvestigacion : MonoBehaviour
{
    [Header("Contenido visible")]
    [SerializeField] private Image imagenIcono;
    [SerializeField] private TextMeshProUGUI textoNivel;

    [Header("Interacción")]
    [Tooltip("Botón que cubre la tarjeta. Al pulsarlo se abre el popup de detalle.")]
    [SerializeField] private Button botonComprar;   // (nombre histórico) = botón de la tarjeta

    [Header("Estado (opcional)")]
    [Tooltip("Velo que se muestra cuando el nodo no cumple prerrequisitos.")]
    [SerializeField] private GameObject overlayBloqueado;
    [Tooltip("Recuadro/fondo del temporizador (el 'fondoprogreso'). Se muestra SOLO mientras este nodo investiga. Si lo asignas, es lo que se enseña/oculta (en vez del texto suelto).")]
    [SerializeField] private GameObject contenedorTemporizador;
    [Tooltip("Texto opcional con la cuenta atrás cuando se está investigando este nodo.")]
    [SerializeField] private TextMeshProUGUI textoTemporizador;
    [Tooltip("Image (tipo Filled) opcional que muestra el progreso de la investigación.")]
    [SerializeField] private Image imagenProgreso;

    private UIPanelInvestigacion panelPadre;
    private NodoInvestigacion nodo;

    public NodoInvestigacion Nodo => nodo;

    public void Configurar(UIPanelInvestigacion padre, NodoInvestigacion nuevoNodo)
    {
        panelPadre = padre;
        nodo = nuevoNodo;

        if (botonComprar != null)
        {
            botonComprar.onClick.RemoveListener(AbrirDetalle);
            botonComprar.onClick.AddListener(AbrirDetalle);
        }

        Actualizar();
    }

    public void Actualizar()
    {
        GestorInvestigacion g = GestorInvestigacion.Instance;
        if (g == null || nodo == null) return;

        int nivel = g.ObtenerNivel(nodo.id);
        bool desbloqueado = g.EstaDesbloqueado(nodo.id);
        bool investigando = g.EstaInvestigando(nodo.id);

        if (imagenIcono != null && nodo.icono != null) imagenIcono.sprite = nodo.icono;

        if (textoNivel != null)
            textoNivel.text = nodo.sinTope ? $"Nv {nivel}" : $"Nv {nivel}/{nodo.nivelMaximo}";

        if (overlayBloqueado != null) overlayBloqueado.SetActive(!desbloqueado);

        RefrescarProgreso(g, investigando);
    }

    // Refresco ligero del contador/relleno mientras hay investigación en curso.
    private void Update()
    {
        if (nodo == null) return;
        if (contenedorTemporizador == null && textoTemporizador == null && imagenProgreso == null) return;

        GestorInvestigacion g = GestorInvestigacion.Instance;
        if (g == null) return;

        bool investigando = g.EstaInvestigando(nodo.id);
        if (investigando) RefrescarProgreso(g, true);
    }

    private void RefrescarProgreso(GestorInvestigacion g, bool investigando)
    {
        // Mostrar/ocultar el recuadro del temporizador (su fondo): si hay contenedor
        // asignado se enseña/oculta ÉL (con el texto dentro); si no, el texto suelto.
        GameObject objTemporizador = contenedorTemporizador != null
            ? contenedorTemporizador
            : (textoTemporizador != null ? textoTemporizador.gameObject : null);
        if (objTemporizador != null) objTemporizador.SetActive(investigando);

        if (investigando && textoTemporizador != null)
            textoTemporizador.text = FormatearCorto(g.SegundosRestantes(nodo.id));

        if (imagenProgreso != null)
        {
            imagenProgreso.gameObject.SetActive(investigando);
            if (investigando)
            {
                double total = g.DuracionSiguienteSegundos(nodo.id);
                double restante = g.SegundosRestantes(nodo.id);
                imagenProgreso.fillAmount = total > 0 ? Mathf.Clamp01((float)(1.0 - restante / total)) : 1f;
            }
        }
    }

    private void AbrirDetalle()
    {
        if (panelPadre != null && nodo != null) panelPadre.AbrirDetalle(nodo);
    }

    // mm:ss compacto (o h:mm si pasa de una hora; d/h si pasa de un día).
    private static string FormatearCorto(double seg)
    {
        if (seg <= 0) return "0s";
        int s = Mathf.CeilToInt((float)seg);
        int d = s / 86400, h = (s % 86400) / 3600, m = (s % 3600) / 60, sec = s % 60;
        if (d > 0) return $"{d}d {h:00}h";
        if (h > 0) return $"{h}:{m:00}h";
        return $"{m:0}:{sec:00}";
    }
}
