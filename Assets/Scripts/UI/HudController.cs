using UnityEngine;
using UnityEngine.UI;

// In-day HUD. Put it on a Canvas child (RectTransform) next to FirstDayIntro.
// Shows day number, day progress, active cat count, one card per cat and toasts.
public class HudController : MonoBehaviour
{
    [SerializeField] DayController dayController;

    RectTransform page;
    Text dayText, catsText;
    RectTransform progressFill;
    CatCardListView cards;
    ToastView toast;
    const float ProgressWidth = 400f;

    void Start()
    {
        GameConfig config = dayController.Config;
        page = UiKit.Box(transform, "HudPage", 0, 0, 1920, 1080);

        UiKit.Panel(page, 0, 480, 520, 100);
        dayText = UiKit.Label(page, "", 0, 505, 500, 40, 30, true);
        UiKit.Paint(UiKit.Box(page, "ProgressBack", 0, 462, ProgressWidth, 16), new Color32(218, 183, 179, 255));
        progressFill = UiKit.Box(page, "ProgressFill", -ProgressWidth / 2, 462, 0, 16);
        progressFill.pivot = new Vector2(0, .5f);
        UiKit.Paint(progressFill, UiKit.Gold);
        catsText = UiKit.Label(page, "", 700, 495, 400, 40, 28, true, TextAnchor.MiddleRight);

        cards = CatCardListView.Create(page, config);
        toast = ToastView.Create(page, config.toastSeconds);

        dayController.Toast += toast.Show;
        dayController.CatCheckedIn += cards.Add;
        dayController.CatReturned += cards.Remove;
        dayController.PickupMissed += OnPickupMissed;
        dayController.DayFinished += OnDayFinished;
        HidingSpot.Message += toast.Show;

        OnRectTransformDimensionsChange();
        SetVisible(false);
    }

    void OnDestroy()
    {
        if (dayController != null)
        {
            if (toast != null) dayController.Toast -= toast.Show;
            if (cards != null)
            {
                dayController.CatCheckedIn -= cards.Add;
                dayController.CatReturned -= cards.Remove;
            }
            dayController.PickupMissed -= OnPickupMissed;
            dayController.DayFinished -= OnDayFinished;
        }
        if (toast != null) HidingSpot.Message -= toast.Show;
    }

    // Missed pickups remove the cat without CatReturned, so drop its card here.
    void OnPickupMissed(string catId) => cards.RemoveById(catId);

    void OnDayFinished(DayResult result)
    {
        cards.Clear();
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        if (page != null) page.gameObject.SetActive(visible);
    }

    void OnRectTransformDimensionsChange()
    {
        if (!page) return;
        var area = ((RectTransform)transform).rect;
        page.localScale = Vector3.one * Mathf.Min(area.width / 1920, area.height / 1080);
    }

    void Update()
    {
        if (page == null) return;
        if (dayController.IsRunning && !page.gameObject.activeSelf) page.gameObject.SetActive(true);
        if (!page.gameObject.activeSelf) return;

        dayText.text = $"Day {dayController.DayNumber}";
        catsText.text = $"Cats: {dayController.ActiveCatCount}";
        progressFill.sizeDelta = new Vector2(ProgressWidth * dayController.Progress, 16);
    }
}
