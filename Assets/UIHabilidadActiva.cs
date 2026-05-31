using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIHabilidadActiva : MonoBehaviour
{
    [Header("Configuración")]
    public TipoHabilidadActiva tipoHabilidad = TipoHabilidadActiva.LluviaDeGolpes;

    [Header("Referencias UI")]
    public TextMeshProUGUI textoNombre;
    public TextMeshProUGUI textoDescripcion;
    public TextMeshProUGUI textoEstado;

    public Button botonUsar;
    public TextMeshProUGUI textoBotonUsar;

    public Image imagenFondo;
    public Image imagenIcono;

    [Header("Colores")]
    public Color colorLista = new Color(0.12f, 0.35f, 0.18f);
    public Color colorCooldown = new Color(0.22f, 0.22f, 0.22f);
    public Color colorBloqueada = new Color(0.10f, 0.10f, 0.10f);

    private ActiveSkillManager manager;

    private void Awake()
    {
        if (botonUsar == null)
            botonUsar = GetComponentInChildren<Button>();
    }

    private void Start()
    {
        if (manager == null)
        {
            ActiveSkillManager managerEncontrado = FindAnyObjectByType<ActiveSkillManager>();

            if (managerEncontrado != null)
                Configurar(managerEncontrado);
        }
    }

    public void Configurar(ActiveSkillManager nuevoManager)
    {
        manager = nuevoManager;

        if (botonUsar != null)
        {
            botonUsar.onClick.RemoveAllListeners();
            botonUsar.onClick.AddListener(() => manager.UsarHabilidad(tipoHabilidad));
        }

        Actualizar();
    }

    public void Actualizar()
    {
        if (manager == null)
            return;

        if (textoNombre != null)
            textoNombre.text = manager.ObtenerNombre(tipoHabilidad);

        if (textoDescripcion != null)
            textoDescripcion.text = manager.ObtenerDescripcion(tipoHabilidad);

        if (textoEstado != null)
        {
            string estado = manager.ObtenerEstado(tipoHabilidad);
            textoEstado.text = estado;
            textoEstado.gameObject.SetActive(!string.IsNullOrWhiteSpace(estado));
        }

        bool puedeUsarse = manager.PuedeUsarHabilidad(tipoHabilidad);

        if (botonUsar != null)
            botonUsar.interactable = puedeUsarse;

        if (textoBotonUsar != null)
            textoBotonUsar.text = manager.ObtenerTextoBoton(tipoHabilidad);

        if (imagenFondo != null)
        {
            if (puedeUsarse)
                imagenFondo.color = colorLista;
            else if (manager.EstaEnCooldown(tipoHabilidad))
                imagenFondo.color = colorCooldown;
            else
                imagenFondo.color = colorBloqueada;
        }
    }
}