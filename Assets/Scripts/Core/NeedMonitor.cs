public readonly struct CategoryChange
{
    public readonly NeedKind Need;
    public readonly NeedCategory Old, New;
    public bool BecameCritical => New == NeedCategory.Critical && Old != NeedCategory.Critical;

    public CategoryChange(NeedKind need, NeedCategory old, NeedCategory now)
    {
        Need = need; Old = old; New = now;
    }
}

public sealed class NeedMonitor
{
    readonly float critical, satisfied;
    readonly NeedCategory[] last = { NeedCategory.Satisfied, NeedCategory.Satisfied, NeedCategory.Satisfied };

    public NeedMonitor(float criticalThreshold, float satisfiedThreshold)
    {
        critical = criticalThreshold;
        satisfied = satisfiedThreshold;
    }

    public NeedCategory CategoryOf(NeedKind need) => last[(int)need];

    public CategoryChange? Update(NeedKind need, float ratio)
    {
        var now = NeedMath.Categorize(ratio, critical, satisfied);
        var old = last[(int)need];
        if (now == old) return null;
        last[(int)need] = now;
        return new CategoryChange(need, old, now);
    }
}
