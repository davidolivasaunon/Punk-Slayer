using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class ThemeManager : MonoBehaviour
{
    public static ThemeManager Instance { get; private set; }

    [Header("Referencias UI")]
    public Image backgroundImage;

    [Header("Audio")]
    public AudioSource audioSource;

    [Header("Temas disponibles (ordenados por fromZone)")]
    public List<ZoneTheme> themes = new List<ZoneTheme>();

    private ZoneTheme currentTheme;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void ApplyThemeForZone(int zone)
    {
        ZoneTheme theme = GetThemeForZone(zone);
        if (theme == null || theme == currentTheme) return;
        ApplyTheme(theme);
    }

    public void ApplyTheme(ZoneTheme theme)
    {
        currentTheme = theme;

        if (backgroundImage != null && theme.background != null)
            backgroundImage.sprite = theme.background;

        if (audioSource != null && theme.ambientMusic != null)
        {
            audioSource.clip = theme.ambientMusic;
            audioSource.loop = true;
            audioSource.Play();
        }
    }

    public ZoneTheme GetCurrentTheme() => currentTheme;

    private ZoneTheme GetThemeForZone(int zone)
    {
        ZoneTheme result = null;
        foreach (var t in themes)
        {
            if (zone >= t.fromZone) result = t;
            else break;
        }
        return result;
    }
}