using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// EDITOR DE NICK (autónomo)
// Ponlo en el MISMO panel donde tengas el input del nick (p. ej. el de opciones),
// que es el que está activo cuando el jugador interactúa. Conecta el botón solo,
// guarda el nick vía GameManager (que lo persiste en local y lo sincroniza con UGS).
// ─────────────────────────────────────────────────────────────────────────────
public class UINick : MonoBehaviour
{
    [SerializeField] private TMP_InputField input;
    [SerializeField] private Button botonGuardar;
    [SerializeField] private TextMeshProUGUI aviso;
    [SerializeField] private GameManager gameManager;

    private void OnEnable()
    {
        if (botonGuardar != null)
        {
            botonGuardar.onClick.RemoveListener(Guardar); // evita duplicar al reabrir
            botonGuardar.onClick.AddListener(Guardar);
        }

        if (gameManager != null && input != null)
            input.text = gameManager.ObtenerNick();

        if (aviso != null) aviso.text = "";
    }

    // También cableado a mano por si lo prefieres en el OnClick.
    public void Guardar()
    {
        _ = GuardarAsync();
    }

    private async Task GuardarAsync()
    {
        if (gameManager == null || input == null) return;

        if (aviso != null) aviso.text = "Guardando...";

        bool ok = await gameManager.EstablecerNick(input.text);

        if (aviso != null)
        {
            string motivo = GestorRanking.Instance != null ? GestorRanking.Instance.UltimoErrorNick : "";
            aviso.text = ok ? "Nick guardado" : (string.IsNullOrEmpty(motivo) ? "No se pudo guardar" : motivo);
        }
    }
}