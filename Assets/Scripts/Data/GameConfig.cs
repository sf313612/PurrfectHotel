using UnityEngine;

[CreateAssetMenu(menuName = "PurrfectHotel/Game Config")]
public class GameConfig : ScriptableObject
{
    public float criticalThreshold = 0.25f;
    public float satisfiedThreshold = 0.6f;
    public float pickupTimeSeconds = 45f;
    public float toastSeconds = 3f;
    public float hideCheckInterval = 10f;
    public float foundGraceSeconds = 3f;
    public float hideCooldownSeconds = 20f;
    public RewardConfig reward = new RewardConfig();
    public int minDayReward = 10;
    public int sfxMaxPerWindow = 3;
    public float sfxWindowSeconds = 0.25f;
}
