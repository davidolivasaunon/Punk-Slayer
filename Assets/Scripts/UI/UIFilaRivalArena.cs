using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// TARJETA DE RIVAL DE ARENA  (info detallada + botón de pelear)
// Prefab que instancia UIArena por cada rival propuesto.
// ─────────────────────────────────────────────────────────────────────────────
public class UIFilaRivalArena : MonoBehaviour
{
    [SerializeField] private Image avatar;                  // retrato del rival (su avatar elegido)
    [SerializeField] private TextMeshProUGUI textoNombre;   // nick
    [SerializeField] private TextMeshProUGUI textoPuesto;   // "#12"
    [SerializeField] private TextMeshProUGUI textoPoder;    // "Poder: 1.2M"
    [SerializeField] private TextMeshProUGUI textoStats;    // desglose de combate
    [SerializeField] private Button botonPelear;

    private Action alPelear;

    private void Awake()
    {
        if (botonPelear != null)
            botonPelear.onClick.AddListener(() => alPelear?.Invoke());
    }

    public void Configurar(GestorRankingArena.EntradaArena rival, GameManager gm, Action alPelearRival)
    {
        alPelear = alPelearRival;

        // Mismo trato que las filas del ranking: nick acotado y texto que se
        // encoge con elipsis en vez de desbordar la tarjeta.
        UIFilaRanking.SinDesbordes(textoNombre);
        if (textoNombre != null) textoNombre.text = UIFilaRanking.AcortarNick(rival.nombre);
        if (textoPuesto != null) textoPuesto.text = "#" + rival.puesto;

        ArenaSnapshot s = rival.snapshot;

        if (avatar != null)
        {
            Sprite sp = ResolverIcono(s != null ? s.avatarId : null);
            avatar.sprite = sp;
            avatar.enabled = sp != null;
        }
        if (textoPoder != null)
            textoPoder.text = "Poder: " + Fmt(gm, s != null ? s.poder : 0);

        if (textoStats != null)
        {
            if (s != null)
            {
                textoStats.text =
                    $"ATQ {Fmt(gm, s.ataque)} · VID {Fmt(gm, s.vida)} · DEF {Fmt(gm, s.defensa)}\n" +
                    $"Crít {s.probCritico * 100:0.#}% · DañoCrít +{s.danoCritico * 100:0.#}% · Vel {s.velocidadAtaque:0.##}/s";
            }
            else
            {
                textoStats.text = "(sin datos de equipo)";
            }
        }
    }

    public void SetInteractable(bool v)
    {
        if (botonPelear != null) botonPelear.interactable = v;
    }

    private static string Fmt(GameManager gm, double v)
    {
        return gm != null ? gm.FormatearNumero(v) : v.ToString("0.##");
    }

    // Resuelve un id de avatar a su sprite vía el catálogo central. Null si no hay.
    private static Sprite ResolverIcono(string avatarId)
    {
        if (string.IsNullOrEmpty(avatarId)) return null;
        if (PerfilJugador.Instance == null || PerfilJugador.Instance.Catalogo == null) return null;
        FichaCombatiente ficha = PerfilJugador.Instance.Catalogo.Buscar(avatarId);
        return ficha != null ? ficha.icono : null;
    }
}
