using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Selector global de cantidad de compra de niveles de héroe (x1 / x10 / x25 / x100 / MAX).
// Cambia el modo en el GameManager y resalta el botón activo. Pon este componente en el
// contenedor de la fila de botones y rellena la lista "opciones" desde el inspector.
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

    [Header("Resaltado")]
    public Color colorSeleccionado = new Color(0.61f, 0.30f, 0.79f); // morado Punk Sacro
    public Color colorNormal = Color.white;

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

            Image img = op.boton.GetComponent<Image>();
            if (img != null)
                img.color = (valor == actual) ? colorSeleccionado : colorNormal;
        }
    }
}