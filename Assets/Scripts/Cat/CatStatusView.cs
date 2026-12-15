using UnityEngine;

// World-space status above a cat: one icon per critical need, a mood dot and a hiding peek indicator.
// Updates only when CatNeeds reports a category change (no per-frame work).
public class CatStatusView : MonoBehaviour
{
    [SerializeField] CatNeeds needs;

    [Header("Sprites (Assets/FirstStay)")]
    [SerializeField] Sprite hungerIcon;    // meal
    [SerializeField] Sprite energyIcon;    // bed
    [SerializeField] Sprite affectionIcon; // heart
    [SerializeField] Sprite moodSprite;    // placeholder, tinted per mood
    [SerializeField] Sprite hidingSprite;  // placeholder peek indicator

    [Header("Layout")]
    [SerializeField] Vector3 offset = new Vector3(0f, 0.9f, 0f);
    [SerializeField] float iconSize = 0.35f;
    [SerializeField] float spacing = 0.4f;
    [SerializeField] int sortingOrder = 50;

    [Header("Mood colors")]
    [SerializeField] Color contentColor = new Color(0.45f, 0.8f, 0.45f);
    [SerializeField] Color uneasyColor = new Color(0.95f, 0.8f, 0.3f);
    [SerializeField] Color stressedColor = new Color(0.85f, 0.3f, 0.3f);

    readonly NeedCategory[] categories = new NeedCategory[3];
    SpriteRenderer[] needIcons;
    SpriteRenderer moodRenderer;
    SpriteRenderer hidingRenderer;

    void Awake()
    {
        if (needs == null) needs = GetComponentInParent<CatNeeds>();

        var sprites = new[] { hungerIcon, energyIcon, affectionIcon };
        needIcons = new SpriteRenderer[3];
        for (int i = 0; i < 3; i++)
            needIcons[i] = MakeRenderer(((NeedType)i).ToString() + "Icon", sprites[i]);

        moodRenderer = MakeRenderer("Mood", moodSprite);
        hidingRenderer = MakeRenderer("Hiding", hidingSprite);
        hidingRenderer.enabled = false;
    }

    void OnEnable()
    {
        if (needs != null) needs.CategoryChanged += OnCategoryChanged;
        Refresh();
    }

    void OnDisable()
    {
        if (needs != null) needs.CategoryChanged -= OnCategoryChanged;
    }

    // Called by whoever starts or ends hiding (CatActor / HidingDirector).
    public void SetHiding(bool hiding)
    {
        if (hidingRenderer != null) hidingRenderer.enabled = hiding;
    }

    void OnCategoryChanged(NeedType type, NeedCategory oldCategory, NeedCategory newCategory)
    {
        categories[(int)type] = newCategory;
        Refresh();
    }

    void Refresh()
    {
        if (needIcons == null) return;

        var mood = Mood.Content;
        int shown = 0;
        for (int i = 0; i < 3; i++)
        {
            var type = (NeedType)i;
            bool active = needs == null || needs.IsActive(type);
            var category = active ? categories[i] : NeedCategory.Satisfied;

            needIcons[i].enabled = category == NeedCategory.Critical;
            if (category == NeedCategory.Critical)
            {
                needIcons[i].transform.localPosition = offset + new Vector3(spacing * shown, 0f, 0f);
                shown++;
                mood = Mood.Stressed;
            }
            else if (category == NeedCategory.Unsatisfied && mood != Mood.Stressed)
            {
                mood = Mood.Uneasy;
            }
        }

        moodRenderer.transform.localPosition = offset + new Vector3(-spacing, 0f, 0f);
        moodRenderer.enabled = moodSprite != null;
        moodRenderer.color = mood == Mood.Stressed ? stressedColor : mood == Mood.Uneasy ? uneasyColor : contentColor;
        hidingRenderer.transform.localPosition = offset + new Vector3(0f, spacing, 0f);
    }

    SpriteRenderer MakeRenderer(string objectName, Sprite sprite)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        float size = sprite != null ? Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y) : 1f;
        go.transform.localScale = Vector3.one * (size > 0f ? iconSize / size : 1f);
        sr.enabled = false;
        return sr;
    }
}
