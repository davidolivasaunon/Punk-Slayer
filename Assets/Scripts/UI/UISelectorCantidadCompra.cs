using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Selector global de cantidad de compra (x1 / x10 / x25 / x100 / MAX) + botón de
// "Comprar Habilidades". Usa SPRITES activo/inactivo en vez de colores.
// - Botones de cantidad: "activo" = el seleccionado.
// - Botón de habilidades: "activo" = hay habilidades que se pueden comprar ahora.
// IMPORTANTE: pon el Transition de estos botones en "None" (en el componente Button),
// para que su propio Sprite Swap no pise el sprite que asignamos aquí. El sprite es
// el fondo/marco; el texto (x1, x10...) va como hijo Text/TMP encima, no horneado en el sprite.
public class UISelectorCantidadCompra : MonoBehaviour
{
    [System.Serializable]
    public class OpcionCompra
    {
        public Button boton;

        [Tooltip("Niveles a comprar (1, 10, 25, 100...). Se ignora si 'esMax' está marcado.")]
        public int cantidad = 1;

        [Tooltip("Si está marcado, este botón activa el modo MAX (ignora 'cantidad').")]
        public bool esMax = false;
    }

    [Header("Referencias")]
    public GameManager gameManager;
    public List<OpcionCompra> opciones = new List<OpcionCompra>();

    [Header("Sprites de cantidad (activo = seleccionado)")]
    public Sprite spriteActivo;
    public Sprite spriteInactivo;

    [Header("Botón Comprar Habilidades")]
    public Button botonHabilidades;
    public Sprite spriteHabilidadesActivo;     // hay habilidades para comprar
    public Sprite spriteHabilidadesInactivo;   // no hay
    [Tooltip("Si está marcado, el botón no se puede pulsar cuando no hay habilidades.")]
    public bool bloquearHabilidadesSinCompra = true;

    [Header("Refresco del botón de habilidades")]
    [Tooltip("Cada cuánto se comprueba si hay habilidades comprables (depende del oro/nivel).")]
    public float intervaloRefrescoHabilidades = 0.3f;
    private float tiempoRefresco = 0f;

    private void Awake()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();

        foreach (OpcionCompra op in opciones)
        {
            if (op == null || op.boton == null)
                continue;

            OpcionCompra capturada = op; // captura para el closure
            op.boton.onClick.RemoveAllListeners();
            op.boton.onClick.AddListener(() => Seleccionar(capturada));
        }
    }

    private void Start()
    {
        RefrescarResaltado();
        RefrescarBotonHabilidades();
    }

    private void Update()
    {
        // "Se puede comprar habilidades" depende del oro y el nivel, que cambian sin
        // parar; en vez de cada frame, lo comprobamos a intervalos.
        if (botonHabilidades == null) return;

        tiempoRefresco += Time.deltaTime;
        if (tiempoRefresco >= intervaloRefrescoHabilidades)
        {
            tiempoRefresco = 0f;
            RefrescarBotonHabilidades();
        }
    }

    private void Seleccionar(OpcionCompra op)
    {
        if (gameManager == null || op == null)
            return;

        int valor = op.esMax ? GameManager.MODO_COMPRA_MAX : op.cantidad;
        gameManager.EstablecerCantidadCompra(valor);
        RefrescarResaltado();
    }

    private void RefrescarResaltado()
    {
        if (gameManager == null)
            return;

        int actual = gameManager.cantidadCompraSeleccionada;

        foreach (OpcionCompra op in opciones)
        {
            if (op == null || op.boton == null)
                continue;

            int valor = op.esMax ? GameManager.MODO_COMPRA_MAX : op.cantidad;
            bool seleccionado = (valor == actual);

            Image img = op.boton.GetComponent<Image>();
            if (img != null && spriteActivo != null && spriteInactivo != null)
                img.sprite = seleccionado ? spriteActivo : spriteInactivo;
        }
    }

    // Pública por si quieres refrescarla al instante desde otro sitio (p. ej. tras comprar).
    public void RefrescarBotonHabilidades()
    {
        if (gameManager == null || botonHabilidades == null)
            return;

        bool hay = gameManager.HayHabilidadesParaComprar();

        Image img = botonHabilidades.GetComponent<Image>();
        if (img != null && spriteHabilidadesActivo != null && spriteHabilidadesInactivo != null)
            img.sprite = hay ? spriteHabilidadesActivo : spriteHabilidadesInactivo;

        if (bloquearHabilidadesSinCompra)
            botonHabilidades.interactable = hay;
    }
}