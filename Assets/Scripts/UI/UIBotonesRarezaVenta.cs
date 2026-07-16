using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// FILA DE BOTONES DE RAREZA para la venta múltiple (#42). Sustituye al viejo
// desplegable "Marcar hasta rareza…": un botón por rareza PRESENTE en la lista,
// y cada uno alterna marcar/desmarcar TODAS las piezas vendibles de esa rareza
// (aditivo entre rarezas: puedes encender T1 y T3 a la vez).
// · Encendido (toda la rareza marcada): fondo del color del tier, texto oscuro.
// · Apagado: fondo del color del tier muy atenuado, texto del color del tier.
// Los chips los construye este código en runtime (son dinámicos, como lo eran
// las opciones del desplegable); el contenedor con su layout lo crea el menú
// "Tools/Idle/Botones de rareza en venta (quitar desplegable)".
// ─────────────────────────────────────────────────────────────────────────────
public class UIBotonesRarezaVenta : MonoBehaviour
{
    [Tooltip("Tamaño de fuente de la etiqueta de cada chip.")]
    [SerializeField] private float tamanoFuente = 26f;

    private readonly List<Button> botones = new List<Button>();
    private readonly List<Image> fondos = new List<Image>();
    private readonly List<TextMeshProUGUI> etiquetas = new List<TextMeshProUGUI>();

    // Repinta la fila: un chip por rareza de 'presentes' (en orden), con su estado
    // actual según 'rarezaMarcada'; al pulsarse llama a 'alPulsar' con su tier.
    public void Refrescar(List<TierEquipo> presentes,
                          Func<TierEquipo, bool> rarezaMarcada,
                          Action<TierEquipo> alPulsar)
    {
        if (presentes == null) return;

        for (int i = 0; i < presentes.Count; i++)
        {
            if (i >= botones.Count) CrearChip();

            TierEquipo tier = presentes[i]; // captura por valor para el listener
            botones[i].gameObject.SetActive(true);
            botones[i].onClick.RemoveAllListeners();
            if (alPulsar != null) botones[i].onClick.AddListener(() => alPulsar(tier));

            bool encendido = rarezaMarcada != null && rarezaMarcada(tier);
            Color colorTier = EquipoTextos.ColorDeTier(tier);

            fondos[i].color = encendido
                ? colorTier
                : new Color(colorTier.r * 0.22f, colorTier.g * 0.22f, colorTier.b * 0.22f, 0.9f);

            etiquetas[i].text = EquipoTextos.EtiquetaTier(tier);
            etiquetas[i].color = encendido ? new Color(0.08f, 0.08f, 0.10f) : colorTier;
            etiquetas[i].fontSize = tamanoFuente;
        }

        // Chips sobrantes del pool, apagados.
        for (int i = presentes.Count; i < botones.Count; i++)
            botones[i].gameObject.SetActive(false);
    }

    private void CrearChip()
    {
        GameObject go = new GameObject("ChipRareza", typeof(RectTransform), typeof(Image), typeof(Button));
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);

        Image fondo = go.GetComponent<Image>();
        fondo.raycastTarget = true;

        Button boton = go.GetComponent<Button>();
        boton.targetGraphic = fondo;
        // Sin ColorTint: el color del fondo ES el estado; no queremos que Unity lo pise.
        boton.transition = Selectable.Transition.None;

        GameObject textoGo = new GameObject("Etiqueta", typeof(RectTransform));
        textoGo.layer = go.layer;
        textoGo.transform.SetParent(go.transform, false);
        RectTransform rtTexto = textoGo.GetComponent<RectTransform>();
        rtTexto.anchorMin = Vector2.zero;
        rtTexto.anchorMax = Vector2.one;
        rtTexto.offsetMin = Vector2.zero;
        rtTexto.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textoGo.AddComponent<TextMeshProUGUI>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableAutoSizing = false;
        tmp.fontStyle = FontStyles.Bold;
        tmp.raycastTarget = false;

        botones.Add(boton);
        fondos.Add(fondo);
        etiquetas.Add(tmp);
    }
}
