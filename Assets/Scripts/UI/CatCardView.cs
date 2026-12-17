using System.Collections.Generic;
using PurrfectHotel.Core;
using UnityEngine;
using UnityEngine.UI;

// One compact card for one Active_Cat, with a mood marker and a bar per active need.
public class CatCardView : MonoBehaviour
{
    public const float Width = 380f;
    const float BarWidth = 220f;
    const float BarHeight = 18f;
    const float RowSpacing = 32f;

    static readonly Color TrackColor = new Color32(229, 218, 202, 255);
    static readonly Color SatisfiedColor = new Color32(104, 170, 127, 255);
    static readonly Color UnsatisfiedColor = new Color32(232, 177, 75, 255);
    static readonly Color CriticalColor = new Color32(213, 83, 78, 255);

    CatActor cat;
    GameConfig config;
    Text personalityText;
    Image personalityPill;
    Image moodDot;
    readonly List<NeedType> rowTypes = new List<NeedType>();
    readonly List<RectTransform> bars = new List<RectTransform>();
    readonly List<NeedCategory> categories = new List<NeedCategory>(3);

    public CatActor Cat => cat;
    public float Height { get; private set; }

    public static CatCardView Create(Transform parent, CatActor cat, GameConfig config)
    {
        int rows = 0;
        for (int i = 0; i < 3; i++)
            if (cat.Needs.IsActive((NeedType)i)) rows++;

        float h = 64 + rows * 32;
        var rect = UiKit.Box(parent, "CatCard", 0, 0, Width, h);
        var view = rect.gameObject.AddComponent<CatCardView>();
        view.Height = h;
        view.Build(rect, cat, config);
        return view;
    }

    void Build(RectTransform rect, CatActor target, GameConfig gameConfig)
    {
        cat = target;
        config = gameConfig;
        UiKit.Paint(UiKit.Box(rect, "Shadow", 0, -4, Width, Height), new Color32(74, 31, 33, 40));
        UiKit.Paint(UiKit.Box(rect, "Border", 0, 0, Width, Height), new Color32(184, 145, 126, 255));
        UiKit.Paint(UiKit.Box(rect, "Face", 0, 0, Width - 4, Height - 4), UiKit.Cream);

        float top = Height / 2;
        UiKit.Label(rect, cat.Profile.displayName, -66, top - 25, 212, 32, 28, true,
            TextAnchor.MiddleLeft);
        moodDot = UiKit.Paint(UiKit.Box(rect, "MoodDot", 53, top - 25, 14, 14), SatisfiedColor);
        personalityPill = UiKit.Paint(UiKit.Box(rect, "PersonalityPill", 125, top - 25, 116, 28),
            PersonalityColor(cat.Profile.personality));
        personalityText = UiKit.Label(rect, cat.Profile.personality.ToString(), 125, top - 25, 116, 28, 17, true);

        float y = top - 66;
        string[] names = { "Hunger", "Energy", "Affection" };
        for (int i = 0; i < 3; i++)
        {
            var type = (NeedType)i;
            if (!cat.Needs.IsActive(type)) continue;
            UiKit.Label(rect, names[i], -117, y, 110, 24, 18, true, TextAnchor.MiddleLeft);
            UiKit.Paint(UiKit.Box(rect, "BarBack", 63, y, BarWidth, BarHeight), TrackColor);
            var fill = UiKit.Box(rect, "BarFill", 63 - BarWidth / 2, y, BarWidth, BarHeight);
            fill.pivot = new Vector2(0, .5f);
            UiKit.Paint(fill, SatisfiedColor);
            rowTypes.Add(type);
            bars.Add(fill);
            y -= RowSpacing;
        }
        Refresh();
    }

    void Update() => Refresh();

    void Refresh()
    {
        if (cat == null) return;
        categories.Clear();
        for (int i = 0; i < rowTypes.Count; i++)
        {
            float ratio = cat.Needs.GetNeedRatio(rowTypes[i]);
            var category = NeedMath.Categorize(ratio, config.criticalThreshold, config.satisfiedThreshold);
            categories.Add(category);
            bars[i].sizeDelta = new Vector2(BarWidth * Mathf.Clamp01(ratio), BarHeight);
            bars[i].GetComponent<Image>().color = NeedColor(category);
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

    static Color NeedColor(NeedCategory category)
    {
        switch (category)
        {
            case NeedCategory.Critical: return CriticalColor;
            case NeedCategory.Unsatisfied: return UnsatisfiedColor;
            default: return SatisfiedColor;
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
