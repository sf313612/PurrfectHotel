using System;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// The pause menu: Resume, Settings (master volume slider) and Exit to Menu.
// It only reports button presses; PauseController decides what they do.
public sealed class PauseMenuView : MonoBehaviour
{
    GameObject menuPage;
    GameObject settingsPage;

    public static PauseMenuView Create(Transform parent, float volume, Action onResume,
        Action<float> onVolume, Action onExit)
    {
        var rect = Box(parent, "PauseMenu", 0, 0, 0, 0);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var view = rect.gameObject.AddComponent<PauseMenuView>();
        view.Build(volume, onResume, onVolume, onExit);
        return view;
    }

    public void Close() => Destroy(gameObject);

    void Build(float volume, Action onResume, Action<float> onVolume, Action onExit)
    {
        // A dim backdrop that also blocks clicks on the hotel behind the menu.
        var dim = Paint(Box(transform, "Dim", 0, 0, 0, 0), new Color(0f, 0f, 0f, 0.5f));
        var dimRect = (RectTransform)dim.transform;
        dimRect.anchorMin = Vector2.zero;
        dimRect.anchorMax = Vector2.one;
        dimRect.offsetMin = dimRect.offsetMax = Vector2.zero;

        var page = Box(transform, "Page", 0, 0, 1920, 1080);
        float scale = Mathf.Min(((RectTransform)transform).rect.width / 1920,
                                ((RectTransform)transform).rect.height / 1080);
        page.localScale = Vector3.one * (scale > 0f ? scale : 1f);

        menuPage = Box(page, "Menu", 0, 0, 1920, 1080).gameObject;
        Panel(menuPage.transform, 0, 0, 600, 560);
        Label(menuPage.transform, "Paused", 0, 190, 500, 80, 56, true);
        ActionButton(menuPage.transform, "Resume", 0, 70, 400, () => onResume?.Invoke());
        ActionButton(menuPage.transform, "Settings", 0, -30, 400, () => Show(true), false);
        ActionButton(menuPage.transform, "Exit to Menu", 0, -130, 400, () => onExit?.Invoke(), false);

        settingsPage = Box(page, "Settings", 0, 0, 1920, 1080).gameObject;
        Panel(settingsPage.transform, 0, 0, 600, 460);
        Label(settingsPage.transform, "Settings", 0, 140, 500, 80, 56, true);
        Label(settingsPage.transform, "Master volume", 0, 60, 500, 48, 32);
        BuildSlider(settingsPage.transform, 0, -10, 400, volume, onVolume);
        ActionButton(settingsPage.transform, "Back", 0, -120, 400, () => Show(false));

        Show(false);
    }

    void Show(bool settings)
    {
        menuPage.SetActive(!settings);
        settingsPage.SetActive(settings);
    }

    static void BuildSlider(Transform parent, float x, float y, float width, float value, Action<float> onChange)
    {
        var root = Box(parent, "VolumeSlider", x, y, width, 40);
        var track = Box(root, "Track", 0, 0, width, 16);
        Paint(track, Ink);

        var fillArea = Box(root, "Fill Area", 0, 0, width, 16);
        var fill = Box(fillArea, "Fill", 0, 0, 0, 16);
        Paint(fill, Rose);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);

        var handleArea = Box(root, "Handle Area", 0, 0, width, 40);
        var handle = Box(handleArea, "Handle", 0, 0, 36, 36);
        var handleImage = Paint(handle, Gold);

        var slider = root.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImage;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(Mathf.Clamp01(value));
        slider.onValueChanged.AddListener(v => onChange?.Invoke(v));
    }
}
