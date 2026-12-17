using System;
using PurrfectHotel.Core;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// Title menu: New Game, Continue, How to play, Quit. Built in code with UiKit.
// It only reports choices through callbacks; GameFlow decides what to do next.
public sealed class MainMenuScreen : MonoBehaviour
{
    RectTransform page;
    SaveData save;
    Func<int, bool> dayAvailable;
    Action newGame, continueGame;
    Sprite background;

    public static MainMenuScreen Create(Transform parent, SaveData save, Func<int, bool> dayAvailable,
        Action onNewGame, Action onContinue, Sprite background = null)
    {
        var rect = Box(parent, "MainMenu", 0, 0, 0, 0);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var menu = rect.gameObject.AddComponent<MainMenuScreen>();
        menu.save = save;
        menu.dayAvailable = dayAvailable ?? (_ => true);
        menu.newGame = onNewGame;
        menu.continueGame = onContinue;
        menu.background = background;
        menu.Main();
        return menu;
    }

    public void Close() => Destroy(gameObject);

    void NewPage(string title)
    {
        if (page) Destroy(page.gameObject);
        page = Box(transform, title, 0, 0, 1920, 1080);
        OnRectTransformDimensionsChange();
    }

    void OnRectTransformDimensionsChange()
    {
        if (!page) return;
        var area = ((RectTransform)transform).rect;
        page.localScale = Vector3.one * Mathf.Min(area.width / 1920, area.height / 1080);
    }

    void Main()
    {
        NewPage("Main");
        if (background)
        {
            var art = Box(page, "Background", 0, 0, 1920, 1080).gameObject.AddComponent<Image>();
            art.sprite = background;
            art.preserveAspect = false;
            art.raycastTarget = false;
        }

        BuildCozyLogo();

        ActionButton(page, "New Game", -645, 43, 390, OnNewGame, true, Gold);

        bool hasProgress = SaveValidator.HasProgress(save);
        bool available = hasProgress && dayAvailable(save.day);
        ActionButton(page, "Continue", -645, -57, 390, () => continueGame?.Invoke(), false, Rose);
        var button = page.GetChild(page.childCount - 1).GetComponent<Button>();
        button.interactable = available;
        if (hasProgress)
        {
            string note = available ? "Day " + save.day + "   ·   " + save.coins + " coins"
                                    : "Day " + save.day + " unavailable";
            Label(page, note, -645, -118, 390, 36, 22, false);
        }

        ActionButton(page, "How to play", -645, -197, 390, Help, false);
        ActionButton(page, "Quit", -645, -297, 390, Quit, false);
    }

    void BuildCozyLogo()
    {
        UnityEngine.Font cozyFont = Resources.Load<UnityEngine.Font>("Fonts/TitleFont");
        if (cozyFont == null)
            cozyFont = UnityEngine.Font.CreateDynamicFontFromOSFont(
                new[] { "Comic Sans MS", "Segoe Print", "Trebuchet MS", "Arial" }, 88);

        var topWord = Label(page, "Purrfect", -530, 345, 620, 115, 92, true, TextAnchor.MiddleLeft);
        topWord.color = new Color32(255, 247, 230, 255);
        if (cozyFont != null) topWord.font = cozyFont;
        StyleTitleText(topWord, new Color32(52, 33, 27, 255));

        var bottomWord = Label(page, "✦ Hotel ✦", -495, 250, 620, 95, 68, true, TextAnchor.MiddleLeft);
        bottomWord.color = new Color32(245, 166, 184, 255);
        if (cozyFont != null) bottomWord.font = cozyFont;
        StyleTitleText(bottomWord, new Color32(52, 33, 27, 255));
    }

    static void StyleTitleText(Text txt, Color32 strokeColor)
    {
        var outline = txt.gameObject.AddComponent<Outline>();
        outline.effectColor = strokeColor;
        outline.effectDistance = new Vector2(3.5f, -3.5f);

        var shadow = txt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color32(35, 20, 16, 180);
        shadow.effectDistance = new Vector2(0f, -6f);
    }

    void OnNewGame()
    {
        if (SaveValidator.HasProgress(save)) Confirm();
        else newGame?.Invoke();
    }

    void Confirm()
    {
        NewPage("Confirm");
        Panel(page, 0, 0, 900, 460);
        Label(page, "Start a new game?", 0, 120, 800, 92, 56, true);
        Label(page, "This replaces your saved progress.", 0, 20, 800, 80, 32);
        ActionButton(page, "Start new game", -230, -120, 400, () => newGame?.Invoke(), false, Rose);
        ActionButton(page, "Cancel", 230, -120, 400, Main);
    }

    void Help()
    {
        NewPage("Help");
        Panel(page, 0, 0, 970, 560);
        Label(page, "How to play", 0, 180, 800, 92, 62, true);
        Label(page, "Move with WASD or the arrow keys. Press E near a cat to pick it up. Press E again by the bowls, bed or cat tree. Away from a station, E puts the cat down.", 0, 10, 820, 218, 34);
        ActionButton(page, "Back", 0, -178, 310, Main);
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
