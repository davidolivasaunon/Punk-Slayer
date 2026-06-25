using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─────────────────────────────────────────────────────────────────────────────
// PANEL DE RANKING
// Dos pestañas (Poder de equipo / Piso máximo). Lista el top N, resalta tu fila
// y muestra tu puesto. Permite fijar el nick. Lee del GestorRanking.
// ─────────────────────────────────────────────────────────────────────────────
public class UIRanking : MonoBehaviour
{
    private enum Tabla { Poder, Piso }

    [Header("Pestañas")]
    [SerializeField] private Button botonTabPoder;
    [SerializeField] private Button botonTabPiso;
    [SerializeField] private Color colorTabActiva = new Color(0.78f, 0.59f, 0.24f, 1f);
    [SerializeField] private Color colorTabInactiva = new Color(0.25f, 0.25f, 0.25f, 1f);

    [Header("Lista")]
    [SerializeField] private Transform contenedorFilas;   // Content del ScrollView
    [SerializeField] private GameObject prefabFila;        // con UIFilaRanking
    [SerializeField] private GameObject textoCargando;
    [SerializeField] private GameObject textoVacio;
    [SerializeField] private TextMeshProUGUI textoMiPuesto;
    [SerializeField] private int cuantos = 20;

    [Header("Refs")]
    [SerializeField] private GameManager gameManager;

    private Tabla tablaActual = Tabla.Poder;
    private int refrescoToken = 0; // evita duplicados por refrescos solapados

    private void OnEnable()
    {
        CablearBotones();
        PintarTabs();
        Refrescar();
    }

    // Conecta los botones asignados en el inspector a sus métodos, sin tener que
    // cablear el OnClick a mano. RemoveListener evita duplicar al reabrir el panel.
    private void CablearBotones()
    {
        if (botonTabPoder != null)
        {
            botonTabPoder.onClick.RemoveListener(MostrarPoder);
            botonTabPoder.onClick.AddListener(MostrarPoder);
        }
        if (botonTabPiso != null)
        {
            botonTabPiso.onClick.RemoveListener(MostrarPiso);
            botonTabPiso.onClick.AddListener(MostrarPiso);
        }
    }

    // ─── Pestañas (cablea cada botón a estos) ────────────────────────────────
    public void MostrarPoder() { tablaActual = Tabla.Poder; PintarTabs(); Refrescar(); }
    public void MostrarPiso()  { tablaActual = Tabla.Piso;  PintarTabs(); Refrescar(); }

    // Abrir desde el panel de opciones (OnClick del botón → UIRanking.Abrir()).
    public void Abrir() { gameObject.SetActive(true); }

    public void Cerrar() { gameObject.SetActive(false); }

    // Botón refrescar.
    public void Refrescar() { _ = RefrescarAsync(); }

    // Id del avatar que lleva el jugador ahora mismo (saneado contra el catálogo).
    private string AvatarLocalId()
    {
        return PerfilJugador.Instance != null ? PerfilJugador.Instance.AvatarId : "";
    }

    // Resuelve un id de avatar a su sprite usando el catálogo central. Null si no se encuentra.
    private Sprite ResolverIcono(string avatarId)
    {
        if (string.IsNullOrEmpty(avatarId)) return null;
        if (PerfilJugador.Instance == null || PerfilJugador.Instance.Catalogo == null) return null;
        FichaCombatiente ficha = PerfilJugador.Instance.Catalogo.Buscar(avatarId);
        return ficha != null ? ficha.icono : null;
    }

    private string IdActual()
    {
        if (GestorRanking.Instance == null) return null;
        return tablaActual == Tabla.Poder
            ? GestorRanking.Instance.LeaderboardPoderId
            : GestorRanking.Instance.LeaderboardPisoId;
    }

    private string FormatearScore(double score)
    {
        // El piso es un entero; el poder lo formateamos con sufijos.
        if (tablaActual == Tabla.Piso) return ((long)score).ToString();
        return gameManager != null ? gameManager.FormatearNumero(score) : score.ToString("0");
    }

    private async System.Threading.Tasks.Task RefrescarAsync()
    {
        if (GestorRanking.Instance == null) return;

        int miToken = ++refrescoToken;

        if (textoCargando != null) textoCargando.SetActive(true);
        if (textoVacio != null) textoVacio.SetActive(false);

        string id = IdActual();
        List<GestorRanking.EntradaRanking> top = await GestorRanking.Instance.ObtenerTop(id, cuantos);
        var mio = await GestorRanking.Instance.ObtenerMiPuesto(id);

        // Si entró otra petición mientras esperábamos, abortamos: que pinte solo la última.
        if (miToken != refrescoToken) return;

        // Limpiamos JUSTO antes de pintar (no antes del await), para no dejar filas duplicadas.
        LimpiarFilas();
        if (textoCargando != null) textoCargando.SetActive(false);

        if (contenedorFilas != null && prefabFila != null)
        {
            string miNick = gameManager != null ? gameManager.ObtenerNick() : "";
            foreach (var e in top)
            {
                string nombre = (e.esYo && !string.IsNullOrEmpty(miNick)) ? miNick : e.nombre;
                // Mi fila usa siempre mi avatar local (lo más actual); el resto, el de su metadata.
                string idAvatar = e.esYo ? AvatarLocalId() : e.avatarId;
                UIFilaRanking fila = Instantiate(prefabFila, contenedorFilas).GetComponent<UIFilaRanking>();
                fila.Configurar(e.puesto, nombre, FormatearScore(e.score), e.esYo, ResolverIcono(idAvatar));
            }
        }

        if (textoVacio != null) textoVacio.SetActive(top.Count == 0);

        // Tu puesto
        if (textoMiPuesto != null)
        {
            string miNick2 = gameManager != null ? gameManager.ObtenerNick() : "";
            string etiqueta = string.IsNullOrEmpty(miNick2) ? "Tu puesto" : miNick2;
            textoMiPuesto.text = mio.HasValue
                ? $"{etiqueta}: #{mio.Value.puesto}  ·  {FormatearScore(mio.Value.score)}"
                : "Aún no estás en este ranking";
        }
    }

    private void PintarTabs()
    {
        SetColorTab(botonTabPoder, tablaActual == Tabla.Poder);
        SetColorTab(botonTabPiso, tablaActual == Tabla.Piso);
    }

    private void SetColorTab(Button b, bool activa)
    {
        if (b == null) return;
        Image img = b.GetComponent<Image>();
        if (img != null) img.color = activa ? colorTabActiva : colorTabInactiva;
    }

    private void LimpiarFilas()
    {
        if (contenedorFilas == null) return;
        for (int i = contenedorFilas.childCount - 1; i >= 0; i--)
            Destroy(contenedorFilas.GetChild(i).gameObject);
    }
}