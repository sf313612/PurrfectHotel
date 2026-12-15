using System;
using System.Collections.Generic;

public static class HideSpotSelector
{
    public static int Pick(IReadOnlyList<bool> isFree, Func<int, int> randomIndex)
    {
        var free = new List<int>();
        for (int k = 0; k < isFree.Count; k++) if (isFree[k]) free.Add(k);
        if (free.Count == 0) return -1;
        return free[randomIndex(free.Count)];
    }
}
