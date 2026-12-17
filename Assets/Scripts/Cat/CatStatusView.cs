using UnityEngine;

// World-space status above a cat: one icon per critical need, a mood dot and a hiding peek indicator.
// Updates only when CatNeeds reports a category change (no per-frame work).
public class CatStatusView : MonoBehaviour
{
    [SerializeField] CatNeeds needs;

    [Header("Name")]
    [SerializeField] Vector3 nameOffset = new Vector3(0f, 0.65f, 0f);
    [SerializeField] int nameFontSize = 28;
    [SerializeField, Min(0.01f)] float nameCharacterSize = 0.07f;
    [SerializeField] Color nameColor = Color.black;
    [SerializeField] int nameSortingOrder = 51;

    [Header("Sprites (Assets/FirstStay)")]
    [SerializeField] Sprite hungerIcon;    // meal
    [SerializeField] Sprite energyIcon;    // bed
    [SerializeField] Sprite affectionIcon; // heart
    [SerializeField] Sprite hidingSprite;  // placeholder peek indicator

    [Header("Layout")]
    [SerializeField] Vector3 offset = new Vector3(0f, 0.47f, 0f);
    [SerializeField] float iconSize = 0.35f;
    [SerializeField, Min(0.01f)] float moodIconSize = 0.16f;
    [SerializeField] float spacing = 0.4f;
    [SerializeField] int sortingOrder = 50;

    [Header("Mood colors")]
    [SerializeField] Color contentColor = new Color(0.45f, 0.8f, 0.45f);
    [SerializeField] Color uneasyColor = new Color(0.95f, 0.8f, 0.3f);
    [SerializeField] Color stressedColor = new Color(0.85f, 0.3f, 0.3f);

    static Sprite moodCircleSprite;

    readonly NeedCategory[] categories = new NeedCategory[3];
    TextMesh nameText;
    MeshRenderer nameRenderer;
    SpriteRenderer[] needIcons;
    SpriteRenderer moodRenderer;
    SpriteRenderer hidingRenderer;
    bool hidden;

    void Awake()
    {
        if (needs == null) needs = GetComponentInParent<CatNeeds>();

        var nameObject = new GameObject("CatName");
        nameObject.transform.SetParent(transform, false);
        nameObject.transform.localPosition = nameOffset;
        nameText = nameObject.AddComponent<TextMesh>();
        nameText.font = UiKit.Font;
        nameText.fontSize = nameFontSize;
        nameText.characterSize = nameCharacterSize;
        nameText.anchor = TextAnchor.MiddleCenter;
        nameText.alignment = TextAlignment.Center;
        nameText.fontStyle = FontStyle.Bold;
        nameText.color = nameColor;
        nameText.text = string.Empty;
        nameRenderer = nameObject.GetComponent<MeshRenderer>();
        nameRenderer.sortingOrder = nameSortingOrder;
        nameRenderer.enabled = false;

        var sprites = new[] { hungerIcon, energyIcon, affectionIcon };
        needIcons = new SpriteRenderer[3];
        for (int i = 0; i < 3; i++)
            needIcons[i] = MakeRenderer(((NeedType)i).ToString() + "Icon", sprites[i], iconSize);

        moodRenderer = MakeRenderer("Mood", GetMoodCircleSprite(), moodIconSize);
        hidingRenderer = MakeRenderer("Hiding", hidingSprite, iconSize);
        hidingRenderer.enabled = false;
    }

    // True for the renderers this view created (name, icons, mood, hiding), not the cat body.
    public bool OwnsRenderer(Renderer r)
    {
        if (r == null) return false;
        if (r == nameRenderer || r == moodRenderer || r == hidingRenderer) return true;
        if (needIcons != null)
            foreach (var icon in needIcons)
                if (r == icon) return true;
        return false;
    }

    public void SetName(string displayName)
    {
        if (nameText == null) return;
        nameText.text = displayName ?? string.Empty;
        nameRenderer.enabled = !string.IsNullOrEmpty(nameText.text);
    }

    public void SetNameVisible(bool visible)
    {
        if (nameRenderer != null)
            nameRenderer.enabled = visible && nameText != null && !string.IsNullOrEmpty(nameText.text);
    }

    // Hides name, need icons, mood and hiding indicator while the cat hides.
    public void SetHidden(bool value)
    {
        hidden = value;
        SetNameVisible(!value);
        Refresh();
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
        if (hidingRenderer != null) hidingRenderer.enabled = hiding && !hidden;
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

        Vector3 moodPosition = new Vector3(nameOffset.x - spacing, nameOffset.y, nameOffset.z);
        moodRenderer.transform.localPosition = moodPosition;
        nameText.transform.localPosition = nameOffset;
        moodRenderer.enabled = true;
        moodRenderer.color = mood == Mood.Stressed ? stressedColor : mood == Mood.Uneasy ? uneasyColor : contentColor;
        hidingRenderer.transform.localPosition = offset + new Vector3(0f, spacing, 0f);

        if (!hidden) return;
        foreach (var icon in needIcons) icon.enabled = false;
        moodRenderer.enabled = false;
        hidingRenderer.enabled = false;
    }

    SpriteRenderer MakeRenderer(string objectName, Sprite sprite, float targetSize)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        float size = sprite != null ? Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y) : 1f;
        go.transform.localScale = Vector3.one * (size > 0f ? targetSize / size : 1f);
        sr.enabled = false;
        return sr;
    }

    static Sprite GetMoodCircleSprite()
    {
        if (moodCircleSprite != null) return moodCircleSprite;

        const int resolution = 32;
        var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color[resolution * resolution];
        for (int y = 0; y < resolution; y++)
        for (int x = 0; x < resolution; x++)
        {
            float dx = (x + 0.5f - resolution * 0.5f) / (resolution * 0.5f);
            float dy = (y + 0.5f - resolution * 0.5f) / (resolution * 0.5f);
            float alpha = Mathf.Clamp01((1f - Mathf.Sqrt(dx * dx + dy * dy)) * resolution + 0.5f);
            pixels[y * resolution + x] = new Color(1f, 1f, 1f, alpha);
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        moodCircleSprite = Sprite.Create(
            texture, new Rect(0f, 0f, resolution, resolution), Vector2.one * 0.5f, resolution);
        return moodCircleSprite;
    }
}
