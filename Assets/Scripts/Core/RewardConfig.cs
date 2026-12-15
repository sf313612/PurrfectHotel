using System;

[Serializable]
public sealed class RewardConfig
{
    public int minReward = 5;
    public int maxReward = 30;
    public float criticalThreshold = 0.25f;
    public float oneStar = 0.25f;
    public float twoStars = 0.5f;
    public float threeStars = 0.8f;
    public int missedPenalty = 1;
    public int minDayReward = 10;
}
