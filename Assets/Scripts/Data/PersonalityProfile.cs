using UnityEngine;

[CreateAssetMenu(menuName = "PurrfectHotel/Personality Profile")]
public class PersonalityProfile : ScriptableObject
{
    public Personality personality;
    [Tooltip("Hunger, Energy, Affection")]
    public float[] needMultipliers = { 1f, 1f, 1f };
    public float speedMultiplier = 1f;
    public float stressHideChance = 0.3f;
    public float playfulHideChance = 0.3f;
    public float affectionTimeoutSeconds = 30f;
}
