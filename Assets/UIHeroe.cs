using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIHeroe : MonoBehaviour
{
    [Header("Referencias UI Básicas")]
    public TextMeshProUGUI textoNombre;     
    public TextMeshProUGUI textoNivel;      
    public TextMeshProUGUI textoGanancias;  
    public TextMeshProUGUI textoCoste;      
    public Image fotoHeroe;
    public Button botonSubirNivel;

    [Header("Referencias UI: Bordes y Colores")]
    public Image bordeFotoHeroe; 
    public Image[] bordesHabilidades; 
    public Color colorBloqueado = Color.red;
    public Color colorDesbloqueado = Color.green;
    public Color colorFaltaNivel = Color.gray; 

    [Header("Sistema de Tooltip (Información)")]
    public GameObject panelTooltip; 
    public TextMeshProUGUI textoTooltipNombre;
    public TextMeshProUGUI textoTooltipDescripcion;
    public TextMeshProUGUI textoTooltipRequisitos;
    
    private int idHeroe;
    private GameManager gameManager;

    public void Inicializar(int id, GameManager manager)
    {
        idHeroe = id;
        gameManager = manager;
        
        // Configurar botón principal de subida de nivel
        if (botonSubirNivel != null)
        {
            botonSubirNivel.onClick.RemoveAllListeners(); 
            botonSubirNivel.onClick.AddListener(() => {
                gameManager.ComprarHeroe(idHeroe);
                ActualizarUICompleta(); 
            });
        }

        // Configurar botones de las habilidades automáticamente
        for (int i = 0; i < bordesHabilidades.Length; i++)
        {
            if (bordesHabilidades[i] == null) continue;

            int indiceHabilidad = i; 
            Button botonMejora = bordesHabilidades[i].GetComponentInChildren<Button>();

            if (botonMejora != null)
            {
                botonMejora.onClick.RemoveAllListeners();
                botonMejora.onClick.AddListener(() => {
                    gameManager.ComprarMejora(idHeroe, indiceHabilidad);
                });

                DetectorPulsacionHabilidad detector = botonMejora.gameObject.GetComponent<DetectorPulsacionHabilidad>();
                if (detector == null) 
                {
                    detector = botonMejora.gameObject.AddComponent<DetectorPulsacionHabilidad>();
                }
                detector.Inicializar(this, i);
            }
        }

        OcultarTooltip();
        
        // ¡ORDEN CRUCIAL REPARADO!: Primero actualizamos todo el contenido y colores,
        // y AL FINAL del todo decidimos si la fila entera se muestra o se esconde.
        ActualizarUICompleta();
        ActualizarVisibilidad();
    }

    public void ActualizarVisibilidad()
    {
        Heroe datosHeroe = gameManager.listaHeroes[idHeroe];
        
        if (transform.parent != null)
        {
            transform.parent.gameObject.SetActive(datosHeroe.desbloqueado);
        }
        else
        {
            this.gameObject.SetActive(datosHeroe.desbloqueado);
        }
    }

    public void ActualizarUICompleta()
    {
        ActualizarTexto();
        ActualizarColoresYHabilidades();
    }

    public void ActualizarTexto()
    {
        Heroe datosHeroe = gameManager.listaHeroes[idHeroe];
        double costeSiguiente = datosHeroe.ObtenerPrecioActual();
        
        if (textoNombre != null) textoNombre.text = datosHeroe.nombre;
        if (textoNivel != null) textoNivel.text = $"Nivel: <color=#58A6FF>{datosHeroe.nivel}</color>";
        
        if (textoGanancias != null)
        {
            if (idHeroe == 0)
            {
                double aporteClickHeroe = datosHeroe.nivel > 0 ? datosHeroe.ObtenerDañoActual() : 0;

                string dpcFormateado = gameManager.FormatearNumero(aporteClickHeroe);
                textoGanancias.text = $"DPC: +{dpcFormateado}";
            }
            else
            {
                string dpsFormateado = gameManager.FormatearNumero(datosHeroe.ObtenerDañoActual());
                textoGanancias.text = $"DPS: {dpsFormateado}";
            }
        }

        if (textoCoste != null) 
            textoCoste.text = $"{gameManager.FormatearNumero(costeSiguiente)} ₵";
            
            if (fotoHeroe != null && datosHeroe.fotoDelHeroe != null)
            {
                fotoHeroe.sprite = datosHeroe.fotoDelHeroe;
            }
        }

    public void ActualizarColoresYHabilidades()
    {
        Heroe datosHeroe = gameManager.listaHeroes[idHeroe];

        // 1. MARCO DE LA FOTO DEL HÉROE: Forzado por código según nivel real
        if (bordeFotoHeroe != null)
        {
            bordeFotoHeroe.color = (datosHeroe.nivel > 0) ? colorDesbloqueado : colorBloqueado;
        }

        // 2. Si el héroe es nivel 0, APAGAMOS físicamente las casillas blancas y salimos
        if (datosHeroe.nivel == 0)
        {
            for (int i = 0; i < bordesHabilidades.Length; i++)
            {
                if (bordesHabilidades[i] != null) 
                    bordesHabilidades[i].gameObject.SetActive(false);
            }
            return; 
        }

        // 3. Si es nivel >= 1, calculamos qué habilidades mostrar en cascada
        int cantidadMejorasCompradas = datosHeroe.ObtenerMejorasCompradas();

        for (int i = 0; i < bordesHabilidades.Length; i++)
        {
            if (bordesHabilidades[i] == null) continue;

            if (i >= datosHeroe.listaMejoras.Count)
            {
                bordesHabilidades[i].gameObject.SetActive(false);
                continue;
            }

            Mejora mejoraActual = datosHeroe.listaMejoras[i];
            Button botonMejora = bordesHabilidades[i].GetComponentInChildren<Button>();

            Image imagenIcono = bordesHabilidades[i].transform.Find("Icono")?.GetComponent<Image>(); 
            if (imagenIcono == null) imagenIcono = bordesHabilidades[i].GetComponentInChildren<Image>();

            if (imagenIcono != null && mejoraActual.iconoMejora != null)
            {
                imagenIcono.sprite = mejoraActual.iconoMejora;
            }

            // Lógica de visualización en cascada
            if (mejoraActual.comprada)
            {
                bordesHabilidades[i].gameObject.SetActive(true);
                bordesHabilidades[i].color = colorDesbloqueado; // Verde
                if (botonMejora != null) botonMejora.interactable = false;
            }
            else if (i == cantidadMejorasCompradas)
            {
                bordesHabilidades[i].gameObject.SetActive(true);
                
                if (datosHeroe.nivel >= mejoraActual.nivelNecesario)
                {
                    bordesHabilidades[i].color = colorBloqueado; // Roja
                    if (botonMejora != null) botonMejora.interactable = true;
                }
                else
                {
                    bordesHabilidades[i].color = colorFaltaNivel; // Gris
                    if (botonMejora != null) botonMejora.interactable = false;
                }
            }
            else
            {
                bordesHabilidades[i].gameObject.SetActive(false); // Ocultar futuras mejoras
            }
        }
    }

    public void MostrarTooltip(int indiceHabilidad)
    {
        Heroe datosHeroe = gameManager.listaHeroes[idHeroe];
        
        if (indiceHabilidad >= datosHeroe.listaMejoras.Count) return;

        Mejora mejora = datosHeroe.listaMejoras[indiceHabilidad];

        if (textoTooltipNombre != null) 
        {
            textoTooltipNombre.text = string.IsNullOrEmpty(mejora.nombre) ? "Sin Nombre" : "Mejora: " + mejora.nombre;
        }

        if (textoTooltipDescripcion != null) 
        {
            string descBase = string.IsNullOrEmpty(mejora.descripcion) ? "Falta descripción" : mejora.descripcion;
            textoTooltipDescripcion.text = idHeroe == 0 ? descBase.Replace("producción", "daño de clic") : descBase.Replace("producción", "daño pasivo");
        }

        if (textoTooltipRequisitos != null)
    {
        string colorNivel = (datosHeroe.nivel >= mejora.nivelNecesario) ? "#58A6FF" : "#FF6B6B";
        
        // <- MODIFICADO: Formatea el coste de la habilidad antes de pintarlo
        string precioFormateado = gameManager.FormatearNumero(mejora.coste);
        textoTooltipRequisitos.text = $"Coste: <color=#00FFFF>{precioFormateado}</color> ₵ | Req. Nivel: <color={colorNivel}>{mejora.nivelNecesario}</color>";
    }

        if (panelTooltip != null) panelTooltip.SetActive(true);
    }

    public void OcultarTooltip()
    {
        if (panelTooltip != null) panelTooltip.SetActive(false);
    }
}