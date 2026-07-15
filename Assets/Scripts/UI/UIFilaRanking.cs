using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Una fila del ranking: puesto, nombre, score y (opcional) poder. Se resalta si
// es el jugador. El texto de poder solo se pinta si el prefab tiene el campo
// cableado Y la entrada trae dato (snapshots antiguos no lo traen).
//
// El MISMO prefab se reutiliza en el popup de selección de rival: allí la fila enseña
// su botón PELEAR (ConfigurarBotonPelear). En el ranking normal no se llama, así que
// el botón —si el prefab lo trae— se queda oculto. El resto de la info (puesto, avatar,
// nombre, poder, pts) es idéntica; los pts van donde el prefab los coloque.
public class UIFilaRanking : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textoPuesto;
    [SerializeField] private TextMeshProUGUI textoNombre;
    [SerializeField] private TextMeshProUGUI textoScore;
    [SerializeField] private TextMeshProUGUI textoPoder;   // opcional: "Poder 1.2M" bajo el nombre
    [SerializeField] private Image avatar;
    [SerializeField] private Image fondo;
    [SerializeField] private Color colorNormal = new Color(0f, 0f, 0f, 0f);
    [SerializeField] private Color colorEsYo = new Color(0.78f, 0.59f, 0.24f, 0.35f);

    [Header("Color del nº de puesto en el podio (el resto usa el del prefab)")]
    [SerializeField] private Color colorTop1 = new Color(1f, 0.84f, 0.35f);    // oro
    [SerializeField] private Color colorTop2 = new Color(0.80f, 0.84f, 0.92f); // plata
    [SerializeField] private Color colorTop3 = new Color(0.87f, 0.60f, 0.38f); // bronce

    [Header("Marco especial del nº1 (opcional; el resto usa el sprite del prefab)")]
    [SerializeField] private Sprite spriteTop1;

    [Header("Botón PELEAR (solo popup de rival; el ranking lo deja oculto)")]
    [SerializeField] private Button botonPelear;

    private Color colorPuestoBase;
    private bool colorPuestoCapturado;
    private Sprite spriteFondoBase;
    private bool spriteFondoCapturado;

    public void Configurar(int puesto, string nombre, string score, bool esYo, Sprite iconoAvatar)
    {
        Configurar(puesto, nombre, score, esYo, iconoAvatar, "");
    }

    public void Configurar(int puesto, string nombre, string score, bool esYo, Sprite iconoAvatar, string poder)
    {
        if (textoPuesto != null)
        {
            if (!colorPuestoCapturado) { colorPuestoBase = textoPuesto.color; colorPuestoCapturado = true; }
            textoPuesto.text = $"#{puesto}";
            textoPuesto.color = puesto == 1 ? colorTop1
                              : puesto == 2 ? colorTop2
                              : puesto == 3 ? colorTop3
                              : colorPuestoBase;
        }
        SinDesbordes(textoNombre);
        SinDesbordes(textoPoder);
        if (textoNombre != null) textoNombre.text = AcortarNick(nombre);
        if (textoScore != null) textoScore.text = score;
        if (fondo != null)
        {
            fondo.color = esYo ? colorEsYo : colorNormal;
            if (spriteTop1 != null)
            {
                if (!spriteFondoCapturado) { spriteFondoBase = fondo.sprite; spriteFondoCapturado = true; }
                fondo.sprite = puesto == 1 ? spriteTop1 : spriteFondoBase;
            }
        }
        if (avatar != null)
        {
            avatar.sprite = iconoAvatar;
            avatar.enabled = iconoAvatar != null;
        }
        if (textoPoder != null)
        {
            textoPoder.text = poder;
            textoPoder.gameObject.SetActive(!string.IsNullOrEmpty(poder));
        }
    }

    // Enseña y cablea el botón PELEAR de la fila (solo popup de rival). Si el prefab no
    // trae botón (filas del ranking normal), no hace nada. 'onClick' pelea contra ese
    // rival; 'interactable' lo bloquea si no quedan combates.
    public void ConfigurarBotonPelear(Action onClick, bool interactable)
    {
        if (botonPelear == null) return;
        botonPelear.gameObject.SetActive(true);
        botonPelear.onClick.RemoveAllListeners();
        if (onClick != null) botonPelear.onClick.AddListener(() => onClick());
        botonPelear.interactable = interactable;
    }

    public void SetInteractable(bool v)
    {
        if (botonPelear != null) botonPelear.interactable = v;
    }

    // Una línea que se encoge para caber (hasta ~la mitad del tamaño del prefab,
    // que actúa de techo) y remata con puntos suspensivos si aun así no entra.
    public static void SinDesbordes(TextMeshProUGUI t)
    {
        if (t == null) return;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
        if (!t.enableAutoSizing)
        {
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = Mathf.Max(12f, t.fontSize * 0.55f);
            t.enableAutoSizing = true;
        }
    }

    // Tope duro de caracteres para los nicks del leaderboard (los autogenerados
    // tipo "ReluctantPretendingParrot" se comen la fila aunque se encojan).
    public static string AcortarNick(string nick, int maxCaracteres = 14)
    {
        if (string.IsNullOrEmpty(nick) || nick.Length <= maxCaracteres) return nick;
        return nick.Substring(0, maxCaracteres - 1) + "…";
    }
}
