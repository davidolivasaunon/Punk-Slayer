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

    // #62: la cabecera pasa de "retrato gigante centrado" a ficha compacta:
    // retrato pequeño a la izquierda y, a su derecha, los datos que hacen falta
    // para decidir una compra sin cerrar el popup (el nivel, que es lo que piden
    // las mejoras bloqueadas, y el daño que aporta el héroe ahora mismo).
    // Los tres son opcionales: si no están cableados, la cabecera se comporta
    // como antes.
    [Header("Cabecera de ficha (#62)")]
    [Tooltip("Lo que va tras la coma del nombre (\"el Machacacrestas\"). Si no está, el nombre se muestra entero.")]
    public TextMeshProUGUI textoEpitetoHeroe;
    public TextMeshProUGUI textoNivelHeroe;
    public TextMeshProUGUI textoDpsHeroe;

    [Header("Escalado automático (#56)")]
    [Tooltip("Opcional. Explica la regla de x2/x2.5/... cada 25 niveles a partir del nivel 1000.")]
    public TextMeshProUGUI textoEscalado;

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
        ActualizarTextoEscalado();
        ActualizarCabeceraSiProcede();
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

        ActualizarCabecera(heroe);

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

        ActualizarTextoEscalado();
    }

    private void ActualizarCabeceraSiProcede()
    {
        if (gameManager == null) return;
        if (indiceHeroeActual < 0 || indiceHeroeActual >= gameManager.listaHeroes.Count) return;

        ActualizarCabecera(gameManager.listaHeroes[indiceHeroeActual]);
    }

    // #62: rellena la ficha de la cabecera. El nombre viene de los datos como
    // "Javilin, el Machacacrestas": se parte por la primera coma para que el
    // nombre propio pueda ir grande y el epíteto pequeño debajo, en vez de
    // ocupar dos líneas de titular. Si no hay coma (o no hay hueco para el
    // epíteto), se muestra el nombre entero como siempre.
    // Nivel y DPS se refrescan solos porque cambian con el popup abierto: al
    // comprar una mejora sube el daño, y el nivel puede subir desde la lista.
    private void ActualizarCabecera(Heroe heroe)
    {
        if (heroe == null) return;
        if (gameManager == null) return;

        if (textoNombreHeroe != null)
        {
            int coma = heroe.nombre != null ? heroe.nombre.IndexOf(',') : -1;

            if (coma >= 0 && textoEpitetoHeroe != null)
            {
                textoNombreHeroe.text = heroe.nombre.Substring(0, coma).Trim();
                textoEpitetoHeroe.text = heroe.nombre.Substring(coma + 1).Trim();
            }
            else
            {
                textoNombreHeroe.text = heroe.nombre;
                if (textoEpitetoHeroe != null)
                    textoEpitetoHeroe.text = string.Empty;
            }
        }

        if (textoNivelHeroe != null)
            textoNivelHeroe.text = $"Nivel <color=#9B4DCA>{heroe.nivel}</color>";

        if (textoDpsHeroe != null)
        {
            // Mismo criterio que la tarjeta de la lista (UIHeroe): el héroe 0 es
            // el de clics, así que su daño se llama DPC y no DPS.
            double daño = gameManager.ObtenerDpsIndividualReal(indiceHeroeActual);
            string dañoTxt = gameManager.FormatearNumero(daño);

            textoDpsHeroe.text = indiceHeroeActual == 0
                ? $"DPC <color=#9B4DCA>+{dañoTxt}</color>"
                : $"DPS <color=#9B4DCA>{dañoTxt}</color>";
        }
    }

    // #56: línea discreta (sin tarjeta propia, no es una mejora) que explica la
    // regla de escalado automático de nivel. Dos estados nada más:
    //   - Bloqueado (nivel < 1000): no revela el multiplicador, solo que existe.
    //   - Activo (nivel >= 1000): "nivel del próximo salto: base del salto".
    // El héroe de Clics no escala (base x1) así que se oculta la línea entera
    // (idea para más adelante: mecánica propia de progresión, ver #61).
    // Pendiente: icono de candado propio para el estado bloqueado (por ahora
    // solo texto, el emoji no se veía con la fuente del proyecto).
    // Se recalcula en cada refresco porque el nivel puede cambiar con el popup abierto.
    private void ActualizarTextoEscalado()
    {
        if (textoEscalado == null) return;
        if (gameManager == null) return;
        if (indiceHeroeActual < 0 || indiceHeroeActual >= gameManager.listaHeroes.Count) return;

        Heroe heroe = gameManager.listaHeroes[indiceHeroeActual];
        double baseEscalado = heroe.ObtenerBaseEscaladoAutomatico();

        if (baseEscalado <= 1.0)
        {
            textoEscalado.gameObject.SetActive(false);
            return;
        }

        textoEscalado.gameObject.SetActive(true);

        if (heroe.nivel < Heroe.NIVEL_INICIO_ESCALADO)
        {
            // Bloqueado: gris apagado, no debe llamar la atención todavía.
            textoEscalado.text = $"<color=#8A8296>Escalado de poder — se desbloquea en nivel {Heroe.NIVEL_INICIO_ESCALADO}</color>";
        }
        else
        {
            string baseTxt = (baseEscalado == System.Math.Floor(baseEscalado))
                ? baseEscalado.ToString("0")
                : baseEscalado.ToString("0.#");
            int proximoNivel = heroe.ObtenerProximoNivelSaltoEscalado();

            // Activo: blanco. El morado se confundía con las cifras de la ficha
            // (Nivel, DPS) y esta línea no es un dato del héroe, es una regla.
            textoEscalado.text = $"<color=#FFFFFF>Escalado de poder — nivel {proximoNivel}: x{baseTxt}</color>";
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