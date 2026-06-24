using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UITarjetaMejora : MonoBehaviour
{
    [Header("Referencias UI")]
    public Image imagenFondo;
    public Image imagenIcono;
    public TextMeshProUGUI textoNombre;
    public TextMeshProUGUI textoDescripcion;
    public TextMeshProUGUI textoRequisitos;
    public TextMeshProUGUI textoEstado;
    public Button botonComprar;
    public TextMeshProUGUI textoBotonComprar;

    [Header("Colores")]
    public Color colorComprada = new Color(0.141f, 0.106f, 0.200f);            // #241B33 morado oscuro (hecho)
    public Color colorDisponibleConDinero = new Color(0.227f, 0.133f, 0.400f); // #3A2266 morado vivo (puedes)
    public Color colorDisponibleSinDinero = new Color(0.227f, 0.165f, 0.094f); // #3A2A18 ámbar oscuro (sin oro)
    public Color colorFaltaNivel = new Color(0.102f, 0.102f, 0.133f);          // #1A1A22 gris oscuro (bloqueada)

    private PopupMejorasHeroe popupPadre;
    private GameManager gameManager;
    private int indiceHeroe;
    private int indiceMejora;

    public void Configurar(PopupMejorasHeroe popup, GameManager manager, int idHeroe, int idMejora)
    {
        popupPadre = popup;
        gameManager = manager;
        indiceHeroe = idHeroe;
        indiceMejora = idMejora;

        if (botonComprar != null)
        {
            botonComprar.onClick.RemoveAllListeners();
            botonComprar.onClick.AddListener(Comprar);
        }

        ActualizarTarjeta();
    }

    public void ActualizarTarjeta()
    {
        if (gameManager == null) return;
        if (indiceHeroe < 0 || indiceHeroe >= gameManager.listaHeroes.Count) return;

        Heroe heroe = gameManager.listaHeroes[indiceHeroe];

        if (indiceMejora < 0 || indiceMejora >= heroe.listaMejoras.Count) return;

        Mejora mejora = heroe.listaMejoras[indiceMejora];

        if (imagenFondo == null)
            imagenFondo = GetComponent<Image>();

        if (imagenIcono != null && mejora.iconoMejora != null)
            imagenIcono.sprite = mejora.iconoMejora;

        if (textoNombre != null)
            textoNombre.text = string.IsNullOrEmpty(mejora.nombre) ? "Mejora sin nombre" : mejora.nombre;

        if (textoDescripcion != null)
            textoDescripcion.text = string.IsNullOrEmpty(mejora.descripcion) ? "Sin descripción." : mejora.descripcion;

        // Antes aquí poníamos nivel + coste + efecto.
        // Ahora dejamos solo el efecto para que no haya información duplicada.
        if (textoRequisitos != null)
            textoRequisitos.text = ObtenerTextoEfecto(mejora);

        // Este campo ahora siempre muestra únicamente el nivel necesario.
        if (textoEstado != null)
            textoEstado.text = $"Requiere Nivel: {mejora.nivelNecesario}";

        bool puedeComprar = gameManager.PuedeComprarMejora(indiceHeroe, indiceMejora);

        string textoCoste = $"{gameManager.FormatearNumero(mejora.coste)} ₵";

        if (mejora.comprada)
            AplicarEstado(colorComprada, false, "Comprada");
        else if (heroe.nivel < mejora.nivelNecesario)
            AplicarEstado(colorFaltaNivel, false, textoCoste);
        else if (gameManager.TieneOroSuficiente(mejora.coste))
            AplicarEstado(colorDisponibleConDinero, puedeComprar, textoCoste); // puedeComprar respeta el orden de la cadena
        else
            AplicarEstado(colorDisponibleSinDinero, false, textoCoste);
    }

    private void AplicarEstado(Color color, bool botonActivo, string textoBoton)
    {
        if (textoBotonComprar != null)
            textoBotonComprar.text = textoBoton;

        if (botonComprar != null)
            botonComprar.interactable = botonActivo;

        if (imagenFondo != null)
            imagenFondo.color = color;
    }

    private string ObtenerTextoEfecto(Mejora mejora)
    {
        switch (mejora.tipoMejora)
        {
            case TipoMejora.MultiplicadorDañoPropio:
                return $"Efecto: daño propio x{mejora.valorEfecto}";

            case TipoMejora.MultiplicadorClickGlobal:
                return $"Efecto: daño de clic x{mejora.valorEfecto}";

            case TipoMejora.MultiplicadorDpsGlobal:
                return $"Efecto: DPS global x{mejora.valorEfecto}";

            case TipoMejora.MultiplicadorOroGlobal:
                return $"Efecto: oro ganado x{mejora.valorEfecto}";

            case TipoMejora.MultiplicadorGananciasOffline:
                return $"Efecto: ganancias offline x{mejora.valorEfecto}";

            case TipoMejora.AumentoTiempoMaximoOffline:
                return $"Efecto: +{mejora.valorEfecto} horas offline";

            case TipoMejora.BonusProbabilidadCriticoClick:
                return $"Efecto: +{mejora.valorEfecto * 100:0.#}% crítico de clic";

            case TipoMejora.BonusDañoCriticoClick:
                return $"Efecto: +{mejora.valorEfecto} daño crítico";

            case TipoMejora.AutoClickPasivo:
                return $"Efecto: +{mejora.valorEfecto} autoclick/s";

            case TipoMejora.BonusClickPorcentajeDpsGlobal:
                return $"Efecto: clic gana {mejora.valorEfecto * 100:0.#}% del DPS";
            
            case TipoMejora.DesbloquearHabilidadActiva:
                return $"Efecto: desbloquea {mejora.habilidadActivaADesbloquear}";

            default:
                return $"Efecto: {mejora.valorEfecto}";
        }
    }

    private void Comprar()
    {
        if (popupPadre == null) return;

        popupPadre.ComprarMejora(indiceMejora);
    }
}