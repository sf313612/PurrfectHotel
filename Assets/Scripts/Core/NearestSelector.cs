using System.Collections.Generic;

public static class NearestSelector
{
    // Returns the index of the closest point, or -1 if there are none.
    public static int Nearest(float px, float py, IReadOnlyList<float> xs, IReadOnlyList<float> ys)
    {
        int best = -1;
        float bestSqr = float.MaxValue;
        for (int i = 0; i < xs.Count; i++)
        {
            float dx = xs[i] - px, dy = ys[i] - py;
            float d = dx * dx + dy * dy;
            if (d < bestSqr) { bestSqr = d; best = i; }
        }
        return best;
    }
}
