#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

// ─────────────────────────────────────────────────────────────────────────────
// PROBADOR DE RECOMPENSAS DE ATENCIÓN  (ventana de editor, solo en Play)
// Fuerza el popup fugaz con CADA premio de la tabla real del gestor (mismo
// otorgado que en producción: cantidades, ligado a fuente, fallbacks...) y
// activa buffs a pelo para ver los chips y su parpadeo sin esperar a la suerte.
// ─────────────────────────────────────────────────────────────────────────────
public class ProbadorRecompensas : EditorWindow
{
    [MenuItem("Punk Slayer/Recompensas/Probador (Play)")]
    public static void Abrir()
    {
        GetWindow<ProbadorRecompensas>("Probador recompensas");
    }

    private Vector2 scroll;

    // Repinta en Play para que las cuentas atrás de los buffs se vean vivas.
    private void Update()
    {
        if (Application.isPlaying) Repaint();
    }

    private void OnGUI()
    {
        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Dale a Play para usar el probador.", MessageType.Info);
            return;
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);

        DibujarSeccionPopup();
        EditorGUILayout.Space(10);
        DibujarSeccionBuffs();

        EditorGUILayout.EndScrollView();
    }

    private void DibujarSeccionPopup()
    {
        EditorGUILayout.LabelField("Popup fugaz", EditorStyles.boldLabel);

        GestorRecompensaFugaz popup = GestorRecompensaFugaz.Instance;
        if (popup == null)
        {
            EditorGUILayout.HelpBox("No hay GestorRecompensaFugaz en la escena.", MessageType.Warning);
            return;
        }

        if (GUILayout.Button("Popup YA (tirada normal)"))
            popup.DebugForzarPopup(null);

        EditorGUILayout.LabelField("Forzar premio concreto (tabla real):");
        List<EntradaRecompensa> tabla = popup.DebugTabla;
        if (tabla == null || tabla.Count == 0)
        {
            EditorGUILayout.HelpBox("La tabla del popup está vacía.", MessageType.Warning);
            return;
        }

        foreach (EntradaRecompensa e in tabla)
        {
            if (e == null) continue;
            if (GUILayout.Button(EtiquetaEntrada(e)))
                popup.DebugForzarPopup(e);
        }
    }

    private void DibujarSeccionBuffs()
    {
        EditorGUILayout.LabelField("Buffs directos (sin popup)", EditorStyles.boldLabel);

        GestorBuffs g = GestorBuffs.Instance;
        if (g == null)
        {
            EditorGUILayout.HelpBox("No hay GestorBuffs en la escena.", MessageType.Warning);
            return;
        }

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("×2 Oro · 60 s")) g.ActivarBuff(TipoBuff.Oro, 2, 60f);
        if (GUILayout.Button("×2 Daño · 60 s")) g.ActivarBuff(TipoBuff.Dano, 2, 60f);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("×2 Oro · 12 s (ver parpadeo)")) g.ActivarBuff(TipoBuff.Oro, 2, 12f);
        if (GUILayout.Button("×2 Daño · 12 s (ver parpadeo)")) g.ActivarBuff(TipoBuff.Dano, 2, 12f);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Estado ahora mismo:");
        DibujarEstadoBuff(g, TipoBuff.Oro, "Oro");
        DibujarEstadoBuff(g, TipoBuff.Dano, "Daño");
    }

    private static void DibujarEstadoBuff(GestorBuffs g, TipoBuff tipo, string nombre)
    {
        string valor = g.Activo(tipo)
            ? $"×{g.ObtenerMultiplicador(tipo):0.#} · quedan {g.SegundosRestantes(tipo):0} s"
            : "—";
        EditorGUILayout.LabelField("  " + nombre, valor);
    }

    private static string EtiquetaEntrada(EntradaRecompensa e)
    {
        switch (e.tipo)
        {
            case TipoRecompensaAtencion.Buff:
                string que = e.buffTipo == TipoBuff.Dano ? "Daño" : "Oro";
                return $"Buff ×{e.buffMultiplicador:0.#} {que} · {e.buffSegundos:0} s";
            case TipoRecompensaAtencion.Llave:
                return "Llave" + (string.IsNullOrEmpty(e.idMazmorraLlave) ? " (al azar)" : $" ({e.idMazmorraLlave})");
            default:
                string extra = e.ligarAFuente ? $" (fuente ×{e.multiplicador:0.##})" : "";
                return e.tipo + extra;
        }
    }
}
#endif
