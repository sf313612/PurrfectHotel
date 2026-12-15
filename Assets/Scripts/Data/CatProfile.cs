using UnityEngine;

[CreateAssetMenu(menuName = "PurrfectHotel/Cat Profile")]
public class CatProfile : ScriptableObject
{
    public string id;
    public string displayName;
    public Personality personality;
    [TextArea] public string ownerMessage;
    [TextArea] public string thankYouMessage;
    public Color tint = Color.white;
    [Range(0f, 1f)] public float startHunger = 0.8f;
    [Range(0f, 1f)] public float startEnergy = 0.8f;
    [Range(0f, 1f)] public float startAffection = 0.8f;
}
