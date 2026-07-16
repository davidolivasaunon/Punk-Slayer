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

    // Campos RENOMBRADOS a propósito (#46): los nombres antiguos tenían valores
    // serializados en el prefab casi iguales entre sí; al renombrar, Unity los
    // descarta y estos defaults (bien diferenciados) entran sin tocar el editor.
    [Header("Fondo de la tarjeta por estado")]
    public Color colorTarjetaComprada = new Color(0.10f, 0.28f, 0.18f);   // verde oscuro
    public Color colorTarjetaDisponible = new Color(0.227f, 0.133f, 0.40f); // morado vivo del tema
    public Color colorTarjetaSinOro = new Color(0.35f, 0.10f, 0.12f);     // rojo vino
    public Color colorTarjetaBloqueada = new Color(0.07f, 0.07f, 0.09f);  // casi negro

    // ── Estado visible en el propio BOTÓN (#46): además del fondo de la tarjeta,
    // el botón cambia de texto y color según el estado, para distinguir de un
    // vistazo comprada / disponible / sin oro / bloqueada por nivel.
    [Header("Botón por estado (tinte; si asignas sprite para un estado, manda el sprite)")]
    public Color colorBotonComprada = new Color(0.15f, 0.42f, 0.28f);    // verde apagado
    public Color colorBotonDisponible = new Color(0.94f, 0.72f, 0.20f);  // dorado
    public Color colorBotonSinOro = new Color(0.52f, 0.18f, 0.18f);      // rojo apagado
    public Color colorBotonBloqueada = new Color(0.22f, 0.22f, 0.28f);   // gris
    public Sprite spriteBotonComprada;
    public Sprite spriteBotonDisponible;
    public Sprite spriteBotonSinOro;
    public Sprite spriteBotonBloqueada;

    [Header("Texto del botón por estado")]
    public Color colorTextoBotonNormal = Color.white;
    public Color colorTextoBotonSinOro = new Color(1f, 0.55f, 0.5f);     // coste en rojo claro

    private enum EstadoMejora { Comprada, Disponible, SinOro, Bloqueada }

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
            AplicarEstado(EstadoMejora.Comprada, colorTarjetaComprada, false, "✓ Comprada");
        else if (heroe.nivel < mejora.nivelNecesario)
            // Bloqueada: el botón dice POR QUÉ (el nivel que falta), no el coste.
            AplicarEstado(EstadoMejora.Bloqueada, colorTarjetaBloqueada, false, $"Nivel {mejora.nivelNecesario}");
        else if (gameManager.TieneOroSuficiente(mejora.coste))
            AplicarEstado(EstadoMejora.Disponible, colorTarjetaDisponible, puedeComprar, textoCoste); // puedeComprar respeta el orden de la cadena
        else
            AplicarEstado(EstadoMejora.SinOro, colorTarjetaSinOro, false, textoCoste);
    }

    private void AplicarEstado(EstadoMejora estado, Color colorFondo, bool botonActivo, string textoBoton)
    {
        if (textoBotonComprar != null)
        {
            textoBotonComprar.text = textoBoton;
            textoBotonComprar.color = estado == EstadoMejora.SinOro
                ? colorTextoBotonSinOro
                : colorTextoBotonNormal;
        }

        if (botonComprar != null)
        {
            botonComprar.interactable = botonActivo;

            // El botón también cambia de cara: sprite por estado si lo hay, y si
            // no, tinte de color (verde/dorado/rojo/gris).
            Image imgBoton = botonComprar.image != null
                ? botonComprar.image
                : botonComprar.GetComponent<Image>();
            if (imgBoton != null)
            {
                Sprite sprite;
                Color tinte;
                switch (estado)
                {
                    case EstadoMejora.Comprada:   sprite = spriteBotonComprada;   tinte = colorBotonComprada;   break;
                    case EstadoMejora.Disponible: sprite = spriteBotonDisponible; tinte = colorBotonDisponible; break;
                    case EstadoMejora.SinOro:     sprite = spriteBotonSinOro;     tinte = colorBotonSinOro;     break;
                    default:                      sprite = spriteBotonBloqueada;  tinte = colorBotonBloqueada;  break;
                }

                if (sprite != null)
                {
                    imgBoton.sprite = sprite;
                    imgBoton.color = Color.white;
                }
                else
                {
                    imgBoton.color = tinte;
                }
            }
        }

        if (imagenFondo != null)
            imagenFondo.color = colorFondo;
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