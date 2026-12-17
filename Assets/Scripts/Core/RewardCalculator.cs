using System;
using System.Collections.Generic;

public static class RewardCalculator
{
    public static int CatCoins(float comfort, RewardConfig c)
    {
        if (comfort < c.criticalThreshold) return c.minReward;
        float t = Math.Min(1f, (comfort - c.criticalThreshold) / (1f - c.criticalThreshold));
        return c.minReward + (int)Math.Round((c.maxReward - c.minReward) * t);
    }

    public static int CatStars(float comfort, RewardConfig c)
    {
        if (comfort >= c.threeStars) return 3;
        if (comfort >= c.twoStars) return 2;
        return comfort >= c.oneStar ? 1 : 0;
    }

    public static int DayStars(IReadOnlyList<float> returnedComforts, int missed, RewardConfig c)
    {
        if (returnedComforts.Count == 0) return 0;
        float sum = 0f;
        foreach (float v in returnedComforts) sum += v;
        int stars = CatStars(sum / returnedComforts.Count, c) - missed * c.missedPenalty;
        return Math.Max(0, stars);
    }

    public static int DayCoins(IReadOnlyList<CatOutcome> outcomes, RewardConfig c)
    {
        int sum = 0;
        bool allBad = true;
        foreach (CatOutcome o in outcomes)
        {
            sum += o.Coins;
            if (!o.Missed && o.Comfort >= c.criticalThreshold) allBad = false;
        }
        return allBad ? Math.Max(sum, c.minDayReward) : sum;
    }
}
