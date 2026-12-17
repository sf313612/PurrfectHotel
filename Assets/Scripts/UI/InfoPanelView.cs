using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// Details panel for one cat: name, personality and a bar for each active need.
// Put it on a HUD canvas object. Open it from ClickInteractor or the Tab key.
public sealed class InfoPanelView : MonoBehaviour
{
    const float PanelW = 520, PanelH = 360, BarW = 300, BarH = 28;
    static readonly string[] NeedNames = { "Hunger", "Energy", "Affection" };

    CatActor target;
    RectTransform panel;
    Text title, personality;
    readonly RectTransform[] fills = new RectTransform[3];
    readonly GameObject[] rows = new GameObject[3];

    public bool IsOpen => panel != null && panel.gameObject.activeSelf;
    public CatActor Target => target;

    void Awake()
    {
        panel = Box(transform, "InfoPanel", -560, 0, PanelW, PanelH);
        Surface(panel, PanelW, PanelH, Cream);
        title = Label(panel, "", 0, 130, PanelW - 40, 60, 44, true);
        personality = Label(panel, "", 0, 80, PanelW - 40, 40, 30);
        for (int i = 0; i < 3; i++) BuildRow(i, 20 - i * 70);
        panel.gameObject.SetActive(false);
    }

    void BuildRow(int index, float y)
    {
        var row = Box(panel, NeedNames[index], 0, y, PanelW, 50);
        rows[index] = row.gameObject;
        Label(row, NeedNames[index], -190, 0, 150, 40, 28, false, TextAnchor.MiddleLeft);
        Paint(Box(row, "BarBack", 80, 0, BarW, BarH), new Color32(86, 48, 49, 90));
        var fill = Box(row, "BarFill", 80 - BarW / 2, 0, BarW, BarH - 6);
        fill.pivot = new Vector2(0, .5f);
        Paint(fill, Rose);
        fills[index] = fill;
    }

    public void Open(CatActor cat)
    {
        if (cat == null) { Close(); return; }
        target = cat;
        var profile = cat.Profile;
        title.text = profile != null ? profile.displayName : cat.name;
        personality.text = profile != null ? profile.personality.ToString() : "";
        for (int i = 0; i < 3; i++) rows[i].SetActive(cat.Needs.IsActive((NeedType)i));
        panel.gameObject.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        target = null;
        if (panel) panel.gameObject.SetActive(false);
    }

    // Tab: close if this cat is already shown, otherwise show it.
    public void Toggle(CatActor cat)
    {
        if (IsOpen && target == cat) Close();
        else Open(cat);
    }

    void Update()
    {
        if (!IsOpen) return;
        if (target == null) { Close(); return; } // The cat was removed from the hotel.
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < 3; i++)
        {
            if (!rows[i].activeSelf) continue;
            float ratio = Mathf.Clamp01(target.Needs.GetNeedRatio((NeedType)i));
            fills[i].sizeDelta = new Vector2(Mathf.Max(BarH - 6, BarW * ratio), BarH - 6);
        }
    }
}
