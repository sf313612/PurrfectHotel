using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Shared helpers for building runtime UI in code. All positions are in the 1920x1080 reference space.
public static class UiKit
{
    public static readonly Color Gold = new Color32(244, 201, 93, 255);
    public static readonly Color Ink = new Color32(86, 48, 49, 255);
    public static readonly Color Cream = new Color32(255, 249, 234, 255);
    public static readonly Color Rose = new Color32(248, 157, 158, 255);
    public static readonly Color Blush = new Color32(255, 219, 209, 255);

    static Font font;
    static Sprite rounded;

    public static Font Font
    {
        get
        {
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    // One shared nine-slice keeps the corners round at every card width.
    public static Sprite Rounded
    {
        get
        {
            if (!rounded) rounded = RoundCorners();
            return rounded;
        }
    }

    public static RectTransform Box(Transform parent, string title, float x, float y, float w, float h)
    {
        var rect = new GameObject(title, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    public static Image Paint(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = Rounded;
        image.type = Image.Type.Sliced;
        image.color = color;
        return image;
    }

    public static Image Surface(RectTransform rect, float w, float h, Color color)
    {
        Paint(Box(rect, "Shadow", 0, -7, w, h), new Color32(74, 31, 33, 70));
        Paint(Box(rect, "Border", 0, 0, w, h), Ink);
        return Paint(Box(rect, "Face", 0, 0, w - 6, h - 6), color);
    }

    public static void Panel(Transform parent, float x, float y, float w, float h, Color? color = null)
    {
        Surface(Box(parent, "Panel", x, y, w, h), w, h, color ?? Cream);
    }

    public static Text Label(Transform parent, string value, float x, float y, float w, float h,
        int size, bool bold = false, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var text = Box(parent, "Label", x, y, w, h).gameObject.AddComponent<Text>();
        text.font = Font;
        text.fontSize = size;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.alignment = align;
        text.color = Ink;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    public static void ActionButton(Transform parent, string text, float x, float y, float width,
        UnityEngine.Events.UnityAction action, bool primary = true, Color? tint = null)
    {
        var rect = Box(parent, text, x, y, width, 76);
        var face = Surface(rect, width, 76, tint ?? (primary ? Rose : Cream));
        Label(rect, text, 0, 0, width, 76, 32, true);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        var colors = button.colors;
        colors.highlightedColor = new Color32(255, 225, 211, 255);
        colors.pressedColor = new Color32(218, 183, 179, 255);
        button.colors = colors;
        button.onClick.AddListener(() => AudioSystem.Instance?.Play(SfxId.ButtonClick));
        button.onClick.AddListener(action);
        if (primary && EventSystem.current)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    static Sprite RoundCorners()
    {
        var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 64; y++)
        for (int x = 0; x < 64; x++)
        {
            var delta = new Vector2(Mathf.Max(0, Mathf.Abs(x - 31.5f) - 6),
                                    Mathf.Max(0, Mathf.Abs(y - 31.5f) - 6));
            texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(26 - delta.magnitude)));
        }
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, 64, 64), Vector2.one * .5f,
            100, 0, SpriteMeshType.FullRect, Vector4.one * 27);
    }
}
