using System;

public static class HideDecider
{
    public static bool ShouldHide(HideInputs i, HideConfig c, Func<float> rand01)
    {
        if (!i.HidingEnabled || !i.IsRoaming) return false;
        if (i.IsAffectionate && i.AffectionBelowCriticalSeconds > c.affectionTimeout) return true;
        bool hide = false;
        if (i.Stressed && rand01() < c.stressChance) hide = true;
        if (i.IsEnergetic && rand01() < c.playfulChance) hide = true;
        return hide;
    }
}
