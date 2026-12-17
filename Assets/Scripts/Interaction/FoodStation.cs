using UnityEngine;

public class FoodStation : Station
{
    [SerializeField] float     feedRate     = 20f;   // hunger units restored per second
    [SerializeField] Transform feedingPoint;          // exact position where the cat sits
    [SerializeField] SpriteRenderer bowlsRenderer;
    [SerializeField] Sprite fullBowls;
    [SerializeField] Sprite emptyBowls;

    // Hunger ratio 0–1 while feeding; consumed by FeedingProgressUI
    public float FeedProgress  { get; private set; }
    public override bool IsProcessing => feedingCat != null;

    CatNeeds feedingCat;

    public override bool CanAccept(CatNeeds cat) => !IsProcessing;

    public override void StartInteraction(CatNeeds cat)
    {
        feedingCat   = cat;
        FeedProgress = cat.Hunger / cat.MaxHunger;
        if (bowlsRenderer && fullBowls)
            bowlsRenderer.sprite = fullBowls;

        cat.IsBeingFed = true;
        cat.GetComponent<CatMovement>().enabled = false;

        if (feedingPoint != null)
            cat.transform.position = feedingPoint.position;
    }

    void Update()
    {
        if (!IsProcessing) return;

        feedingCat.AddHunger(feedRate * Time.deltaTime);
        FeedProgress = feedingCat.Hunger / feedingCat.MaxHunger;

        // Auto-release only when fully fed
        if (feedingCat.Hunger >= feedingCat.MaxHunger)
        {
            if (bowlsRenderer && emptyBowls)
                bowlsRenderer.sprite = emptyBowls;
            ReleaseCat();
        }
    }

    // Called by ReleaseEarly (player E-press) or automatically when hunger reaches max
    public void ReleaseCat()
    {
        if (feedingCat == null) return;
        feedingCat.IsBeingFed = false;
        feedingCat.GetComponent<CatMovement>().enabled = true;
        feedingCat   = null;
        FeedProgress = 0f;
    }

    public override void ReleaseEarly() => ReleaseCat();
}
