using System;
using System.Collections.Generic;
using PurrfectHotel.Core;
using UnityEngine;
using UnityEngine.UI;

// One compact card for one Active_Cat, with a mood marker and a bar per active need.
public class CatCardView : MonoBehaviour
{
    [Serializable]
    public struct Artwork
    {
        public Sprite background;
        public Sprite portraitFrame;
        public Sprite portrait;
        public Sprite track;
        public Sprite fill;
    }

    public const float Width = 306f;
    const float BarWidth = 264f;
    const float BarHeight = 12f;
    const float RowSpacing = 35f;

    static readonly Color TrackColor = new Color32(229, 218, 202, 255);
    static readonly Color SatisfiedColor = new Color32(104, 170, 127, 255);
    static readonly Color UnsatisfiedColor = new Color32(232, 177, 75, 255);
    static readonly Color CriticalColor = new Color32(213, 83, 78, 255);
    static readonly string[] NeedNames = { "Hunger", "Energy", "Affection" };
    static readonly Color[] NeedColors =
    {
        new Color32(146, 157, 72, 255),
        new Color32(136, 189, 194, 255),
        new Color32(238, 157, 132, 255),
    };

    struct NeedRow
    {
        public NeedType type;
        public Image fill;
        public Text percentage;
    }

    CatActor cat;
    GameConfig config;
    Text personalityText;
    Image personalityPill;
    Image moodDot;
    readonly List<NeedRow> rows = new List<NeedRow>(3);
    readonly List<NeedCategory> categories = new List<NeedCategory>(3);

    public CatActor Cat => cat;
    public float Height { get; private set; }

    public static CatCardView Create(Transform parent, CatActor cat, GameConfig config, Artwork artwork)
    {
        int rows = 0;
        for (int i = 0; i < 3; i++)
            if (cat.Needs.IsActive((NeedType)i)) rows++;

        float h = 82 + rows * RowSpacing;
        var rect = UiKit.Box(parent, "CatCard", 0, 0, Width, h);
        var view = rect.gameObject.AddComponent<CatCardView>();
        view.Height = h;
        view.Build(rect, cat, config, artwork);
        return view;
    }

    void Build(RectTransform rect, CatActor target, GameConfig gameConfig, Artwork artwork)
    {
        cat = target;
        config = gameConfig;
        // The tutorial background has transparent padding around the painted border.
        if (artwork.background)
            Paint(UiKit.Box(rect, "Card background", 0, 0, Width * 1.16f, Height * 1.2f), artwork.background, Color.white);
        else
            UiKit.Surface(rect, Width, Height, UiKit.Cream);

        float top = Height / 2;
        Paint(UiKit.Box(rect, "Portrait frame", -102, top - 37, 72, 72), artwork.portraitFrame, Color.white);
        var portrait = artwork.portrait;
        if (!portrait)
        {
            var animation = cat.GetComponent<CatAnimationController>();
            if (animation != null && animation.VisualRenderer != null) portrait = animation.VisualRenderer.sprite;
        }
        if (portrait)
            Paint(UiKit.Box(rect, "Portrait", -102, top - 37, 51, 51), portrait, cat.Profile.tint)
                .preserveAspect = true;

        UiKit.Label(rect, cat.Profile.displayName, 40, top - 27, 192, 28, 24, true,
            TextAnchor.MiddleLeft);
        moodDot = UiKit.Paint(UiKit.Box(rect, "MoodDot", -61, top - 53, 11, 11), SatisfiedColor);
        personalityPill = UiKit.Paint(UiKit.Box(rect, "PersonalityPill", -4, top - 53, 96, 22),
            PersonalityColor(cat.Profile.personality));
        personalityText = UiKit.Label(rect, cat.Profile.personality.ToString(), -4, top - 53, 96, 22, 15, true);

        float y = top - 83;
        for (int i = 0; i < 3; i++)
        {
            var type = (NeedType)i;
            if (!cat.Needs.IsActive(type)) continue;
            UiKit.Label(rect, NeedNames[i], -76, y, 112, 20, 17, true, TextAnchor.MiddleLeft);
            var percentage = UiKit.Label(rect, "", 105, y, 54, 20, 17, false, TextAnchor.MiddleRight);
            var trackColor = artwork.track ? Color.white : TrackColor;
            Paint(UiKit.Box(rect, "Bar track", 0, y - 15, BarWidth, BarHeight), artwork.track, trackColor);
            var fill = UiKit.Box(rect, "Bar fill", -BarWidth / 2 + 2, y - 15, BarWidth - 4, BarHeight - 3);
            fill.pivot = new Vector2(0, .5f);
            rows.Add(new NeedRow { type = type, percentage = percentage, fill = Paint(fill, artwork.fill, NeedColors[i]) });
            y -= RowSpacing;
        }
        Refresh();
    }

    static Image Paint(RectTransform rect, Sprite sprite, Color color)
    {
        var image = sprite ? rect.gameObject.AddComponent<Image>() : UiKit.Paint(rect, color);
        if (sprite) image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    void Update() => Refresh();

    void Refresh()
    {
        if (cat == null) return;
        categories.Clear();
        foreach (var row in rows)
        {
            float ratio = Mathf.Clamp01(cat.Needs.GetNeedRatio(row.type));
            var category = NeedMath.Categorize(ratio, config.criticalThreshold, config.satisfiedThreshold);
            categories.Add(category);
            row.fill.rectTransform.sizeDelta = new Vector2((BarWidth - 4) * ratio, BarHeight - 3);
            row.fill.color = category == NeedCategory.Critical ? CriticalColor : NeedColors[(int)row.type];
            row.percentage.text = $"{Mathf.RoundToInt(ratio * 100)}%";
        }
        moodDot.color = MoodColor(NeedMath.MoodOf(categories));
        bool isHiding = cat.State == CatState.Hiding;
        personalityText.text = isHiding ? "Hiding" : cat.Profile.personality.ToString();
        personalityPill.color = isHiding ? CriticalColor : PersonalityColor(cat.Profile.personality);
        personalityText.color = isHiding ? Color.white : UiKit.Ink;
    }

    static Color PersonalityColor(Personality personality)
    {
        switch (personality)
        {
            case Personality.Calm: return new Color32(220, 229, 246, 255);
            case Personality.Energetic: return new Color32(250, 229, 185, 255);
            case Personality.Affectionate: return new Color32(248, 218, 223, 255);
            default: return UiKit.Blush;
        }
    }

    static Color MoodColor(Mood mood)
    {
        switch (mood)
        {
            case Mood.Stressed: return CriticalColor;
            case Mood.Uneasy: return UnsatisfiedColor;
            default: return SatisfiedColor;
        }
    }
}
