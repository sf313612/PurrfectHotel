using System;
using UnityEngine;
using static UiKit;

// End-of-day summary: stars, coins, per-cat comfort, missed pickups and the running coin total.
// It only reports the button press; GameFlow decides what happens next.
public sealed class ResultsScreen : MonoBehaviour
{
    public static ResultsScreen Create(Transform parent, DayResult result, Action onNextDay, bool lastDay = false)
    {
        var rect = Box(parent, "Results", 0, 0, 0, 0);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var screen = rect.gameObject.AddComponent<ResultsScreen>();
        screen.Build(result, onNextDay, lastDay);
        return screen;
    }

    public void Close() => Destroy(gameObject);

    void Build(DayResult result, Action onNextDay, bool lastDay)
    {
        var page = Box(transform, "Page", 0, 0, 1920, 1080);
        page.localScale = Vector3.one * Mathf.Min(((RectTransform)transform).rect.width / 1920,
                                                  ((RectTransform)transform).rect.height / 1080);
        if (page.localScale.x <= 0f) page.localScale = Vector3.one;

        int rows = result.outcomes.Count;
        float height = 520 + rows * 44;
        Panel(page, 0, 0, 900, height);
        float top = height / 2;

        Label(page, "Day " + result.dayNumber + " complete", 0, top - 70, 800, 80, 56, true);
        Label(page, new string('★', result.stars) + new string('☆', Mathf.Max(0, 3 - result.stars)),
            0, top - 150, 600, 80, 64, true).color = Gold;
        Label(page, "Coins earned: " + result.coins, 0, top - 220, 800, 48, 36);

        float y = top - 275;
        foreach (var o in result.outcomes)
        {
            string line = o.Missed ? o.CatId + "   missed pickup"
                : o.CatId + "   comfort " + Mathf.RoundToInt(o.Comfort * 100) + "%   +" + o.Coins;
            Label(page, line, 0, y, 800, 40, 28);
            y -= 44;
        }

        Label(page, "Missed pickups: " + result.missedCount, 0, y - 10, 800, 40, 28);
        Label(page, "Total coins: " + result.projectedTotal, 0, y - 55, 800, 48, 36, true);
        ActionButton(page, lastDay ? "Finish" : "Next Day", 0, -top + 70, 380, () => onNextDay?.Invoke());
    }
}
