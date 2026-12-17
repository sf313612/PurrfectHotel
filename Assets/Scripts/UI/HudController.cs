using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// In-day HUD. Put it on a Canvas child (RectTransform) next to FirstDayIntro.
// Shows day number, day progress, active cat count, one card per cat and toasts.
public class HudController : MonoBehaviour
{
    [SerializeField] DayController dayController;
    [SerializeField] CatCardView.Artwork catCardArtwork;

    RectTransform page;
    Text dayText, catsText;
    RectTransform progressFill;
    CatCardListView cards;
    ToastView toast;
    RectTransform pickupNotice;
    Text pickupText;
    readonly Dictionary<string, string> waitingPickups = new Dictionary<string, string>();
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

        cards = CatCardListView.Create(page, config, catCardArtwork);
        toast = ToastView.Create(page, config.toastSeconds);
        pickupNotice = UiKit.Box(page, "Pickup reminder", 0, 316, 680, 64);
        UiKit.Surface(pickupNotice, 680, 64, UiKit.Cream);
        pickupText = UiKit.Label(pickupNotice, "", 0, 0, 650, 58, 22, true);
        pickupNotice.gameObject.SetActive(false);

        dayController.Toast += toast.Show;
        dayController.CatCheckedIn += cards.Add;
        dayController.OwnerArrived += OnOwnerArrived;
        dayController.CatReturned += OnCatReturned;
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
            if (cards != null) dayController.CatCheckedIn -= cards.Add;
            dayController.OwnerArrived -= OnOwnerArrived;
            dayController.CatReturned -= OnCatReturned;
            dayController.PickupMissed -= OnPickupMissed;
            dayController.DayFinished -= OnDayFinished;
        }
        if (toast != null) HidingSpot.Message -= toast.Show;
    }

    void OnOwnerArrived(CatActor cat, string _)
    {
        waitingPickups[cat.Profile.id] = cat.Profile.displayName;
        RefreshPickupNotice();
    }

    void OnCatReturned(CatActor cat)
    {
        cards.Remove(cat);
        RemovePickup(cat.Profile.id);
    }

    void OnPickupMissed(string catId)
    {
        cards.RemoveById(catId);
        RemovePickup(catId);
    }

    void RemovePickup(string catId)
    {
        if (waitingPickups.Remove(catId)) RefreshPickupNotice();
    }

    void RefreshPickupNotice()
    {
        int count = waitingPickups.Count;
        pickupNotice.gameObject.SetActive(count > 0);
        if (count == 0) return;

        string names = string.Join(", ", waitingPickups.Values);
        string heading = count == 1 ? "Owner waiting" : "Owners waiting";
        pickupText.text = $"{heading}\nBring {names} to reception.";
    }

    void OnDayFinished(DayResult result)
    {
        cards.Clear();
        waitingPickups.Clear();
        RefreshPickupNotice();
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
