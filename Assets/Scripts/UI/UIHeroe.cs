using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class UIHeroe : MonoBehaviour, IPointerClickHandler
{
    [Header("Referencias UI Básicas")]
    public TextMeshProUGUI textoNombre;
    public TextMeshProUGUI textoRol;  
    public TextMeshProUGUI textoNivel;
    public TextMeshProUGUI textoGanancias;
    public TextMeshProUGUI textoCoste;
    public Image fotoHeroe;
    public Button botonSubirNivel;

    [Header("Referencias UI: Bordes y Colores")]
    public Image bordeFotoHeroe;
    public Color colorBloqueado = Color.red;
    public Color colorDesbloqueado = Color.green;

    // #68: el héroe que aún no has comprado se apaga entero para que la lista
    // diga de un vistazo qué tienes y qué te falta.
    //
    // Ojo con qué se apaga: el botón de precio queda FUERA a propósito. Un héroe
    // sin comprar que además te puedes permitir es el caso más importante de la
    // pantalla, y si apagásemos la tarjeta entera el botón se apagaría con ella.
    // Así el marco se calla pero el botón sigue gritando "cómprame".
    //
    // El "siguiente héroe" no se distingue por 'desbloqueado' sino por nivel 0:
    // GameManager.ComprobarDesbloqueos ya lo pone visible en cuanto el anterior
    // llega a nivel 1, así que desbloqueado significa "sale en la lista", no
    // "es tuyo".
    [Header("Apagado del héroe sin comprar (#68)")]
    [Tooltip("Marco exterior de la tarjeta. Si se deja vacío se busca por nombre (MarcoTarjeta).")]
    public Image marcoTarjeta;
    [Tooltip("Relleno de la tarjeta. Si se deja vacío se busca por nombre (FondoTarjeta).")]
    public Image fondoTarjeta;

    [Tooltip("Tinte cuando el héroe ya es tuyo (nivel > 0). Blanco = tal cual está el arte.")]
    public Color tinteHeroeComprado = Color.white;
    [Tooltip("Tinte del marco y el fondo cuando el héroe todavía no se ha comprado (nivel 0).")]
    public Color tinteHeroeSinComprar = new Color(0.45f, 0.44f, 0.52f);

    // La foto se apaga MENOS que el chrome, y es a propósito: el héroe que aún
    // no tienes es el escaparate, es lo que te hace querer ahorrar para él.
    // Apagar el marco dice "no es tuyo"; apagar el retrato además esconde
    // justo lo que te lo quiere vender.
    [Tooltip("Tinte de la foto del héroe sin comprar. Más claro que el del marco a propósito: el arte tiene que seguir viéndose.")]
    public Color tinteFotoSinComprar = new Color(0.75f, 0.74f, 0.78f);

    [Header("Botón de precio (sprites según si se puede comprar)")]
    [Tooltip("Image del botón de precio. Si se deja vacío, se usa la Image del propio BotonSubirNivel.")]
    public Image imagenBotonPrecio;
    public Sprite spritePrecioComprable;     // hay oro suficiente
    public Sprite spritePrecioNoComprable;   // no llega
    [Tooltip("Si está marcado, el botón no se puede pulsar cuando no hay oro suficiente.")]
    public bool bloquearBotonSinOro = true;

    [Header("Mejoras Dinámicas")]
    public Transform contenedorMejoras;
    public UIMejora prefabBotonMejora;

    private readonly List<UIMejora> botonesMejoraGenerados = new List<UIMejora>();

    private int idHeroe;
    private GameManager gameManager;

    public void Inicializar(int id, GameManager manager)
    {
        idHeroe = id;
        gameManager = manager;

        if (botonSubirNivel != null)
        {
            botonSubirNivel.onClick.RemoveAllListeners();
            botonSubirNivel.onClick.AddListener(() => gameManager.ComprarHeroe(idHeroe));
        }

        CrearBotonesMejoras();
        ActualizarUICompleta();
        ActualizarVisibilidad();
    }

    // Al tocar la tarjeta (cualquier zona que no sea un control hijo que consuma
    // el evento, como BotonSubirNivel) se abre el popup de mejoras de este héroe.
    // uGUI propaga el click hacia arriba: los Button hijos lo capturan ellos mismos
    // y NO llegan hasta aquí, por lo que "mejorar héroe" sigue funcionando aparte.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (gameManager == null) return;
        if (idHeroe < 0 || idHeroe >= gameManager.listaHeroes.Count) return;

        gameManager.AbrirPopupMejorasHeroe(idHeroe);
    }

    public void ActualizarVisibilidad()
    {
        if (gameManager == null) return;
        if (idHeroe < 0 || idHeroe >= gameManager.listaHeroes.Count) return;

        Heroe datosHeroe = gameManager.listaHeroes[idHeroe];
        gameObject.SetActive(datosHeroe.desbloqueado);
    }
    public void ActualizarUICompleta()
    {
        ActualizarTexto();
        ActualizarColoresYMejoras();
    }

    private void ActualizarTexto()
    {
        if (gameManager == null) return;
        if (idHeroe < 0 || idHeroe >= gameManager.listaHeroes.Count) return;

        Heroe datosHeroe = gameManager.listaHeroes[idHeroe];

        if (textoNombre != null)
            textoNombre.text = datosHeroe.nombre;

        // ← AQUÍ pegas el bloque del rol
        if (textoRol != null)
        {
            switch (datosHeroe.tipoHeroe)
            {
                case TipoHeroe.Clicks:
                    textoRol.text = "HÉROE DE CLICS";
                    break;
                case TipoHeroe.DpsPuro:
                    textoRol.text = "HÉROE DPS";
                    break;
                case TipoHeroe.Hibrido:
                    textoRol.text = "HÉROE HÍBRIDO";
                    break;
                case TipoHeroe.Support:
                    textoRol.text = "HÉROE SUPPORT";
                    break;
            }
        }

        if (textoNivel != null)
            textoNivel.text = $"Nivel: <color=#9B4DCA>{datosHeroe.nivel}</color>";

        if (textoGanancias != null)
        {
            double dañoMostrado = gameManager.ObtenerDpsIndividualReal(idHeroe);
            string dañoFormateado = gameManager.FormatearNumero(dañoMostrado);

            textoGanancias.text = idHeroe == 0
                ? $"DPC: <color=#9B4DCA>+{dañoFormateado}</color>"
                : $"DPS: <color=#9B4DCA>{dañoFormateado}</color>";
        }

        if (textoCoste != null)
        {
            int cantidad = gameManager.ResolverCantidadCompra(idHeroe);

            if (cantidad <= 0)
            {
                // Modo MAX sin oro ni para 1 nivel: mostramos el coste de 1.
                double coste1 = datosHeroe.ObtenerCosteParaNiveles(1);
                textoCoste.text = $"{gameManager.FormatearNumero(coste1)} {IconosMoneda.Oro}";
            }
            else
            {
                double costeTotal = gameManager.ObtenerCosteCompra(idHeroe, cantidad);
                string sufijo = cantidad > 1 ? $" (x{cantidad})" : "";
                textoCoste.text = $"{gameManager.FormatearNumero(costeTotal)} {IconosMoneda.Oro}{sufijo}";
            }
        }

        if (fotoHeroe != null && datosHeroe.fotoDelHeroe != null)
            fotoHeroe.sprite = datosHeroe.fotoDelHeroe;
    }

    private void ActualizarColoresYMejoras()
    {
        if (gameManager == null) return;
        if (idHeroe < 0 || idHeroe >= gameManager.listaHeroes.Count) return;

        Heroe datosHeroe = gameManager.listaHeroes[idHeroe];

        if (bordeFotoHeroe != null)
            bordeFotoHeroe.color = datosHeroe.nivel > 0 ? colorDesbloqueado : colorBloqueado;

        AplicarApagadoSinComprar(datosHeroe.nivel > 0);

        bool puedeComprar = gameManager.PuedeComprarHeroe(idHeroe);

        // Sprite del botón de precio según si se puede comprar.
        Image imgPrecio = imagenBotonPrecio != null
            ? imagenBotonPrecio
            : (botonSubirNivel != null ? botonSubirNivel.GetComponent<Image>() : null);

        if (imgPrecio != null && spritePrecioComprable != null && spritePrecioNoComprable != null)
            imgPrecio.sprite = puedeComprar ? spritePrecioComprable : spritePrecioNoComprable;

        if (botonSubirNivel != null)
            botonSubirNivel.interactable = !bloquearBotonSinOro || puedeComprar;

        ActualizarBotonesMejoras();
    }

    // #68: apaga (o enciende) marco, fondo y foto. El botón de precio NO entra
    // aquí: se sigue pintando solo con spritePrecioComprable/NoComprable.
    private void AplicarApagadoSinComprar(bool comprado)
    {
        Color tinteChrome = comprado ? tinteHeroeComprado : tinteHeroeSinComprar;
        Color tinteFoto = comprado ? tinteHeroeComprado : tinteFotoSinComprar;

        ResolverReferenciasApagado();

        if (marcoTarjeta != null) marcoTarjeta.color = tinteChrome;
        if (fondoTarjeta != null) fondoTarjeta.color = tinteChrome;
        if (fotoHeroe != null) fotoHeroe.color = tinteFoto;
    }

    // Las dos referencias nuevas se pueden arrastrar en el inspector, pero si
    // están vacías se buscan por nombre una sola vez. Es una red de seguridad:
    // al reconstruir el prefab es fácil dejarlas sin cablear y el apagado
    // dejaría de verse sin dar ningún error.
    private bool referenciasApagadoResueltas;

    private void ResolverReferenciasApagado()
    {
        if (referenciasApagadoResueltas) return;
        referenciasApagadoResueltas = true;

        if (marcoTarjeta == null) marcoTarjeta = BuscarImagenHija("MarcoTarjeta");
        if (fondoTarjeta == null) fondoTarjeta = BuscarImagenHija("FondoTarjeta");
    }

    private Image BuscarImagenHija(string nombre)
    {
        foreach (Image img in GetComponentsInChildren<Image>(true))
        {
            if (img.gameObject.name == nombre)
                return img;
        }

        return null;
    }

    private void CrearBotonesMejoras()
    {
        BorrarBotonesMejorasActuales();

        if (gameManager == null) return;
        if (contenedorMejoras == null) return;
        if (prefabBotonMejora == null) return;
        if (idHeroe < 0 || idHeroe >= gameManager.listaHeroes.Count) return;

        Heroe datosHeroe = gameManager.listaHeroes[idHeroe];

        for (int i = 0; i < datosHeroe.listaMejoras.Count; i++)
        {
            UIMejora nuevaMejoraUI = Instantiate(prefabBotonMejora, contenedorMejoras);
            nuevaMejoraUI.Configurar(gameManager, idHeroe, i);
            botonesMejoraGenerados.Add(nuevaMejoraUI);
        }
    }

    private void BorrarBotonesMejorasActuales()
    {
        for (int i = botonesMejoraGenerados.Count - 1; i >= 0; i--)
        {
            if (botonesMejoraGenerados[i] != null)
                Destroy(botonesMejoraGenerados[i].gameObject);
        }

        botonesMejoraGenerados.Clear();
    }

    private void ActualizarBotonesMejoras()
    {
        if (gameManager == null) return;
        if (idHeroe < 0 || idHeroe >= gameManager.listaHeroes.Count) return;

        Heroe datosHeroe = gameManager.listaHeroes[idHeroe];

        if (botonesMejoraGenerados.Count != datosHeroe.listaMejoras.Count)
            CrearBotonesMejoras();

        for (int i = 0; i < botonesMejoraGenerados.Count; i++)
        {
            if (botonesMejoraGenerados[i] != null)
                botonesMejoraGenerados[i].ActualizarEstado();
        }
    }
}