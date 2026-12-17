using UnityEngine;

public static class GameClock
{
    public static bool IsPaused { get; private set; }

    static float storedTimeScale = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState()
    {
        IsPaused = false;
        storedTimeScale = 1f;
    }

    public static void Pause()
    {
        if (IsPaused) return;
        storedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        IsPaused = true;
    }

    public static void Resume()
    {
        if (!IsPaused) return;
        Time.timeScale = storedTimeScale;
        IsPaused = false;
    }
}
