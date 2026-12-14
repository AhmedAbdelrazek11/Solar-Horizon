using UnityEngine;

[CreateAssetMenu(fileName = "New Planet", menuName = "Space Game/Planet Data")]
public class PlanetData : ScriptableObject
{
    public string planetName;

    public Color titleColor = Color.white;

    [TextArea(10, 25)] 
    public string description;

    public Sprite planetIcon;
}