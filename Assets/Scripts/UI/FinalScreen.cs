using System;
using UnityEngine;
using static UiKit;

// Shown after the last day: total coins and a way back to the menu.
public sealed class FinalScreen : MonoBehaviour
{
    public static FinalScreen Create(Transform parent, int totalCoins, Action onMenu)
    {
        var rect = Box(parent, "Final", 0, 0, 0, 0);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var screen = rect.gameObject.AddComponent<FinalScreen>();

        var page = Box(rect, "Page", 0, 0, 1920, 1080);
        float scale = Mathf.Min(rect.rect.width / 1920, rect.rect.height / 1080);
        page.localScale = Vector3.one * (scale > 0f ? scale : 1f);
        Panel(page, 0, 0, 900, 500);
        Label(page, "Thanks for staying!", 0, 140, 800, 92, 60, true);
        Label(page, "Total coins: " + totalCoins, 0, 20, 800, 70, 44);
        ActionButton(page, "Back to menu", 0, -120, 400, () => onMenu?.Invoke());
        return screen;
    }

    public void Close() => Destroy(gameObject);
}
