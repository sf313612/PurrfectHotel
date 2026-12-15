using System.Collections.Generic;
using PurrfectHotel.Core;
using UnityEngine;
using UnityEngine.UI;

// One card for one Active_Cat: name, personality, mood, hiding hint and a bar per active need.
public class CatCardView : MonoBehaviour
{
    public const float Width = 380f;
    const float BarWidth = 220f;

    CatActor cat;
    GameConfig config;
    Text moodText;
    Text hidingText;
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

        float h = 110 + rows * 34;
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
        UiKit.Surface(rect, Width, Height, UiKit.Cream);

        float top = Height / 2;
        UiKit.Label(rect, $"{cat.Profile.displayName}  ({cat.Profile.personality})", 0, top - 28, Width - 20, 40, 28, true);
        moodText = UiKit.Label(rect, "", -60, top - 62, 200, 30, 22);
        hidingText = UiKit.Label(rect, "", 100, top - 62, 160, 30, 22, true);

        float y = top - 100;
        string[] names = { "Hunger", "Energy", "Affection" };
        for (int i = 0; i < 3; i++)
        {
            var type = (NeedType)i;
            if (!cat.Needs.IsActive(type)) continue;
            UiKit.Label(rect, names[i], -130, y, 110, 28, 20, false, TextAnchor.MiddleLeft);
            UiKit.Paint(UiKit.Box(rect, "BarBack", 40, y, BarWidth, 20), new Color32(218, 183, 179, 255));
            var fill = UiKit.Box(rect, "BarFill", 40 - BarWidth / 2, y, BarWidth, 20);
            fill.pivot = new Vector2(0, .5f);
            UiKit.Paint(fill, UiKit.Rose);
            rowTypes.Add(type);
            bars.Add(fill);
            y -= 34;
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
            bars[i].sizeDelta = new Vector2(BarWidth * Mathf.Clamp01(ratio), 20);
            bars[i].GetComponent<Image>().color = category == NeedCategory.Critical
                ? new Color32(214, 69, 65, 255)
                : category == NeedCategory.Unsatisfied ? UiKit.Gold : UiKit.Rose;
        }
        moodText.text = NeedMath.MoodOf(categories).ToString();
        hidingText.text = cat.State == CatState.Hiding ? "Hiding!" : "";
    }
}
