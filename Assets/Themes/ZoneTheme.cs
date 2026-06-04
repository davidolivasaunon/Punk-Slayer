using UnityEngine;

[CreateAssetMenu(fileName = "NuevoTema", menuName = "PunkSlayer/ZoneTheme")]
public class ZoneTheme : ScriptableObject
{
    public Sprite background;
    public AudioClip ambientMusic;
    public string themeName;
    public int fromZone = 1;
}