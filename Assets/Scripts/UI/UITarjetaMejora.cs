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
    // #58: estos colores son un TINTE, y el tinte MULTIPLICA. Antes multiplicaban
    // contra el relleno de la tarjeta, que es casi negro (RGB 12,5,22): cualquier
    // color por casi-negro sigue siendo casi-negro, y por eso los cuatro estados
    // se veían idénticos. Ahora el fondo es MarcoDoble_Blanco (el mismo marco del
    // inventario, desaturado), así que el tinte cae sobre el neón y sí se ve.
    // Por eso son colores CLAROS: sobre un sprite blanco, el tinte es el color final.
    // Los cuatro NO brillan igual, y es a propósito. El volumen va de más a
    // menos: disponible (lo único accionable) > sin oro > bloqueada > comprada.
    // Antes comprada era el verde más brillante de la pantalla, con lo que un
    // héroe con todo comprado era una pared de verde gritando por algo que ya
    // habías hecho.
    [Header("Fondo de la tarjeta por estado")]
    public Color colorTarjetaComprada = new Color(0.176f, 0.588f, 0.451f);  // #2D9673 menta apagado
    public Color colorTarjetaDisponible = new Color(1.00f, 0.843f, 0.00f);  // #FFD700 el oro del juego
    public Color colorTarjetaSinOro = new Color(1.00f, 0.420f, 0.420f);     // #FF6B6B rojo suave
    public Color colorTarjetaBloqueada = new Color(0.290f, 0.275f, 0.345f); // #4A4658 gris amoratado

    // ── Estado visible en el propio BOTÓN (#46): además del fondo de la tarjeta,
    // el botón cambia de texto y color según el estado, para distinguir de un
    // vistazo comprada / disponible / sin oro / bloqueada por nivel.
    // #58: mismo caso que el fondo de la tarjeta. El botón usa el sprite
    // BotonVender(Activado)_Blanco, que es el del inventario desaturado, así que
    // el tinte ES el color final y estos valores son claros. Son exactamente los
    // mismos cuatro colores que el marco de la tarjeta, para que botón y marco
    // digan lo mismo de un vistazo.
    // OJO: si rellenas un spriteBoton* para un estado, ese sprite manda y el
    // tinte se ignora (se pone blanco). Déjalos vacíos para usar el color.
    [Header("Botón por estado (tinte; si asignas sprite para un estado, manda el sprite)")]
    public Color colorBotonComprada = new Color(0.176f, 0.588f, 0.451f);  // #2D9673
    public Color colorBotonDisponible = new Color(1.00f, 0.843f, 0.00f);  // #FFD700
    public Color colorBotonSinOro = new Color(1.00f, 0.420f, 0.420f);     // #FF6B6B
    public Color colorBotonBloqueada = new Color(0.290f, 0.275f, 0.345f); // #4A4658
    public Sprite spriteBotonComprada;
    public Sprite spriteBotonDisponible;
    public Sprite spriteBotonSinOro;
    public Sprite spriteBotonBloqueada;

    // #62: el efecto es lo único accionable de la tarjeta, así que sube al primer
    // plano (encima de la descripción, que pasa a letra pequeña) y se tiñe según
    // el estado. El arte de la tarjeta en sí es otra historia — eso va en #58.
    // Van a juego con el marco, pero NO tan apagados: esto es texto y tiene que
    // seguir leyéndose sobre el fondo casi negro de la tarjeta. El de comprada
    // baja algo respecto al marco, no hasta el mismo tono.
    [Header("Color del efecto por estado (#62)")]
    public Color colorEfectoDisponible = new Color(1.00f, 0.843f, 0.00f); // #FFD700
    public Color colorEfectoComprada = new Color(0.310f, 0.647f, 0.533f); // #4FA588
    public Color colorEfectoApagado = new Color(0.54f, 0.51f, 0.62f);     // gris: bloqueada o sin oro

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

        // #62: "Requiere Nivel: X" se queda apagado. Era la tercera vez que se
        // contaba lo mismo: el botón ya dice "Nivel 50" cuando está bloqueada, y
        // cuando NO lo está el requisito ya no importa. Quitarlo libera una línea
        // entera por tarjeta. No se borra el objeto para no romper el prefab de
        // quien lo tenga cableado.
        if (textoEstado != null && textoEstado.gameObject.activeSelf)
            textoEstado.gameObject.SetActive(false);

        bool puedeComprar = gameManager.PuedeComprarMejora(indiceHeroe, indiceMejora);

        string textoCoste = $"{gameManager.FormatearNumero(mejora.coste)} {IconosMoneda.Oro}";

        if (mejora.comprada)
            // Sin "✓" delante: la fuente del proyecto no tiene ese glifo y salía
            // un cuadrado. Lo mismo vale para cualquier símbolo que se añada aquí
            // — el icono del coste no depende de la fuente, va por Sprite Asset.
            AplicarEstado(EstadoMejora.Comprada, colorTarjetaComprada, false, "Comprada");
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
        if (textoRequisitos != null)
        {
            switch (estado)
            {
                case EstadoMejora.Comprada:   textoRequisitos.color = colorEfectoComprada;   break;
                case EstadoMejora.Disponible: textoRequisitos.color = colorEfectoDisponible; break;
                default:                      textoRequisitos.color = colorEfectoApagado;    break;
            }
        }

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

    // #58: ya no lleva el prefijo "Efecto:" delante. La línea va coloreada y en
    // su propio renglón destacado, así que la etiqueta solo robaba ancho.
    private string ObtenerTextoEfecto(Mejora mejora)
    {
        switch (mejora.tipoMejora)
        {
            case TipoMejora.MultiplicadorDañoPropio:
                return $"Daño propio x{mejora.valorEfecto}";

            case TipoMejora.MultiplicadorClickGlobal:
                return $"Daño de clic x{mejora.valorEfecto}";

            case TipoMejora.MultiplicadorDpsGlobal:
                return $"DPS global x{mejora.valorEfecto}";

            case TipoMejora.MultiplicadorOroGlobal:
                return $"Oro ganado x{mejora.valorEfecto}";

            case TipoMejora.MultiplicadorGananciasOffline:
                return $"Ganancias offline x{mejora.valorEfecto}";

            case TipoMejora.AumentoTiempoMaximoOffline:
                return $"+{mejora.valorEfecto} horas offline";

            case TipoMejora.BonusProbabilidadCriticoClick:
                return $"+{mejora.valorEfecto * 100:0.#}% crítico de clic";

            case TipoMejora.BonusDañoCriticoClick:
                return $"+{mejora.valorEfecto} daño crítico";

            case TipoMejora.AutoClickPasivo:
                return $"+{mejora.valorEfecto} autoclick/s";

            case TipoMejora.BonusClickPorcentajeDpsGlobal:
                return $"Clic gana {mejora.valorEfecto * 100:0.#}% del DPS";
            
            case TipoMejora.DesbloquearHabilidadActiva:
                return $"Desbloquea {mejora.habilidadActivaADesbloquear}";

            default:
                return $"{mejora.valorEfecto}";
        }
    }

    private void Comprar()
    {
        if (popupPadre == null) return;

        popupPadre.ComprarMejora(indiceMejora);
    }
}