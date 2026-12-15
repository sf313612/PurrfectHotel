using System.Collections.Generic;

public static class NeedMath
{
    public static float EffectiveDecayRate(float baseRate, float personalityMult, float dayMult)
        => System.Math.Max(0f, baseRate * personalityMult * dayMult);

    public static float Comfort(IReadOnlyList<float> activeRatios)
    {
        if (activeRatios == null || activeRatios.Count == 0) return 1f;
        float sum = 0f;
        for (int i = 0; i < activeRatios.Count; i++) sum += activeRatios[i];
        return sum / activeRatios.Count;
    }

    public static NeedCategory Categorize(float ratio, float criticalThreshold, float satisfiedThreshold)
    {
        if (ratio < criticalThreshold) return NeedCategory.Critical;
        if (ratio < satisfiedThreshold) return NeedCategory.Unsatisfied;
        return NeedCategory.Satisfied;
    }

    public static Mood MoodOf(IReadOnlyList<NeedCategory> active)
    {
        var mood = Mood.Content;
        for (int i = 0; i < active.Count; i++)
        {
            if (active[i] == NeedCategory.Critical) return Mood.Stressed;
            if (active[i] == NeedCategory.Unsatisfied) mood = Mood.Uneasy;
        }
        return mood;
    }

    public static float StepDecay(float value, float rate, float dt)
        => System.Math.Max(0f, value - rate * dt);
}
