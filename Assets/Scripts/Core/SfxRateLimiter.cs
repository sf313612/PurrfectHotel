using System.Collections.Generic;

public class SfxRateLimiter
{
    readonly int maxPerWindow;
    readonly float windowSeconds;
    readonly Dictionary<int, Queue<float>> plays = new Dictionary<int, Queue<float>>();

    public SfxRateLimiter(int maxPerWindow, float windowSeconds)
    {
        this.maxPerWindow = maxPerWindow;
        this.windowSeconds = windowSeconds;
    }

    public bool TryPlay(int sfxId, float now)
    {
        if (!plays.TryGetValue(sfxId, out var q)) plays[sfxId] = q = new Queue<float>();
        while (q.Count > 0 && now - q.Peek() >= windowSeconds) q.Dequeue();
        if (q.Count >= maxPerWindow) return false;
        q.Enqueue(now);
        return true;
    }
}
