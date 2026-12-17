using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Lives on the room's HUD. The room itself stays visible behind the cards.
public sealed class FirstDayIntro : MonoBehaviour
{
    [SerializeField] PlayerController player;
    [SerializeField] PlayerCarry carry;
    [SerializeField] CatNeeds needs;
    [SerializeField] CatMovement movement;
    [SerializeField] GameObject catCard, controls;
    [SerializeField] Sprite hotel, paw, poses, glow, guest, meal, bed, heart;
    [SerializeField] Sprite comfort, coin, clock, objective, owner, confetti;
    [SerializeField] Vector2 rug = new Vector2(1.6f, -1.6f);
    [SerializeField] FoodStation foodStation;
    [SerializeField] CareStation playStation;

    enum Stage { Menu, Help, Welcome, Walk, CheckIn, Care, Results }
    Stage stage;
    RectTransform page, marker;
    RectTransform foodLabel, playLabel;
    Sprite rounded, mina, holding;
    Font font;
    Texture2D fade;
    float initialScale, checkInTime;
    int entered;
    bool fed, rested, played;
    Text task;
    static readonly Color Gold = new Color32(244, 201, 93, 255);
    static readonly Color Ink = new Color32(86, 48, 49, 255);
    static readonly Color Cream = new Color32(255, 249, 234, 255);
    static readonly Color Rose = new Color32(248, 157, 158, 255);
    static readonly Color Blush = new Color32(255, 219, 209, 255);

    void Start()
    {
        initialScale = Time.timeScale;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        rounded = RoundCorners();
        // The exported sheet has unevenly spaced poses, measured from the bottom left.
        mina = Sprite.Create(poses.texture, new Rect(48, 184, 94, 172), Vector2.one * .5f);
        holding = Sprite.Create(poses.texture, new Rect(534, 12, 108, 172), Vector2.one * .5f);
        needs.NeedFilled += Record;
        Menu();
    }

    void Show(Stage next)
    {
        if (page)
        {
            page.gameObject.SetActive(false);
            Destroy(page.gameObject);
        }
        stage = next;
        entered = Time.frameCount;
        bool care = next == Stage.Care;
        bool moving = care || next == Stage.Walk;
        Time.timeScale = moving ? initialScale : 0;
        player.enabled = moving;
        if (!moving) player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        player.GetComponent<SpriteRenderer>().enabled = moving;
        needs.gameObject.SetActive(care);
        movement.enabled = needs.enabled = care;
        carry.enabled = false; // Avoid reusing the check-in keystroke as a pickup.
        controls.SetActive(false);
        catCard.SetActive(care);
        page = Box(transform, next.ToString(), 0, 0, 1920, 1080);
        OnRectTransformDimensionsChange();
    }

    void OnRectTransformDimensionsChange()
    {
        if (!page) return;
        var area = ((RectTransform)transform).rect;
        page.localScale = Vector3.one * Mathf.Min(area.width / 1920, area.height / 1080);
        if (stage == Stage.Menu && page.childCount >= 2)
        {
            float width = Mathf.Max(1920, 1080 * area.width / Mathf.Max(1, area.height));
            float height = Mathf.Max(1080, 1920 * area.height / Mathf.Max(1, area.width));
            float cover = Mathf.Max(width / hotel.rect.width, height / hotel.rect.height);
            ((RectTransform)page.GetChild(0)).sizeDelta = hotel.rect.size * cover;
            ((RectTransform)page.GetChild(1)).sizeDelta = new Vector2(width, height);
        }
    }

    void Menu()
    {
        Show(Stage.Menu);
        Art(hotel, 0, 0, 1920, 1080);
        if (fade) Destroy(fade);
        fade = new Texture2D(128, 1);
        fade.wrapMode = TextureWrapMode.Clamp;
        for (int i = 0; i < 128; i++)
            fade.SetPixel(i, 0, new Color(1, .969f, .91f, .96f * (1 - Mathf.SmoothStep(0, 1, i / 91f))));
        fade.Apply();
        Box(page, "Sunlight", 0, 0, 1920, 1080).gameObject.AddComponent<RawImage>().texture = fade;
        OnRectTransformDimensionsChange();
        Art(paw, 802, 424, 112, 112);
        Write("Paws &", -530, 363, 620, 138, 110, true);
        Write("Stay", -530, 256, 620, 122, 100, true).color = new Color32(211, 104, 131, 255);
        Write("A tiny hotel for very important cats.", -530, 155, 620, 60, 28, true);
        ActionButton("New Game", -645, 43, 390, Welcome, true, Gold);
        ActionButton("How to play", -645, -57, 390, Help, false, Rose);
        ActionButton("Quit", -645, -157, 390, Quit, false);
    }

    void Help()
    {
        Show(Stage.Help);
        Panel(0, 0, 970, 560);
        Write("How to play", 0, 180, 800, 92, 62);
        Write("Move with WASD or the arrow keys. Press E near Whiskers to pick him up. Press E again by the bowls, bed or cat tree. Away from a station, E puts him down.", 0, 10, 820, 218, 34);
        ActionButton("Back", 0, -178, 310, Menu);
    }

    void Welcome()
    {
        Show(Stage.Welcome);
        Objective("Welcome your first guest");
        Guide("Hi, I'm Mina! We'll care for one sweet guest together.");
        Art(mina, -546, -212, 215, 380);
        Panel(160, 106, 900, 534);
        Badge("DAY 1   /   FIRST STAY", 160, 298, 350);
        Write("Welcome to Paws &\nStay!", 160, 153, 845, 204, 76);
        Write("A cozy little hotel where every cat leaves happy, rested, and loved.", 160, 3, 780, 93, 31);
        ActionButton("Press any key to begin", 160, -93, 455, Walk);
        ActionButton("Skip tutorial", 748, -435, 306, Care, false);
    }

    void Walk()
    {
        Show(Stage.Walk);
        Objective("Walk to the glowing marker");
        Guide("Move with WASD or the arrow keys. Press F to open or close the entrance.");
        marker = Art(glow, 0, 0, 220, 126).rectTransform;
        marker.GetComponent<Image>().color = new Color(1, 1, 1, .62f);
        var hint = Box(marker, "Target", 0, 94, 200, 52);
        Paint(hint, Gold);
        Label(hint, "Walk here", 0, 0, 200, 52, 26, true);
        Panel(0, -404, 600, 200);
        Write("OR", 0, -410, 90, 48, 22);
        for (int i = 0; i < 8; i++)
        {
            int k = i % 4;
            float x = (i < 4 ? -156 : 156) + (k == 0 ? 0 : (k - 2) * 76);
            var key = Box(page, "Key", x, k == 0 ? -366 : -444, 68, 68);
            Surface(key, 68, 68, Cream);
            Label(key, "WASD↑←↓→"[i].ToString(), 0, 0, 66, 66, 30, true);
        }
        ActionButton("Skip", 742, -435, 220, CheckIn, false);
    }

    void CheckIn()
    {
        Show(Stage.CheckIn);
        Objective("Meet Whiskers");
        Guide("This is Whiskers. His three needs tell us what will help him feel comfortable.");
        Art(holding, -551, -237, 216, 344);
        Art(owner, -815, -80, 108, 108);
        Panel(96, 90, 496, 314);
        Write("Three needs, one happy cat", 96, 193, 475, 69, 30);
        Panel(625, 120, 494, 350);
        Art(guest, 450, 231, 108, 108);
        Write("Whiskers", 675, 253, 290, 52, 36);
        Write("Orange tabby · 3 years", 675, 209, 300, 42, 23);
        NeedRow(meal, "Hunger", "offer a meal", needs.StartRatio(NeedType.Hunger), 109, Rose);
        NeedRow(bed, "Energy", "guide to bed", needs.StartRatio(NeedType.Energy), 44, new Color32(200,180,238,255));
        NeedRow(heart, "Affection", "pet or play", needs.StartRatio(NeedType.Affection), -21, new Color32(120,184,149,255));
        ActionButton("E    Accept check-in", 0, -344, 420, Care);
    }

    void NeedRow(Sprite icon, string title, string detail, float ratio, float y, Color color)
    {
        Art(icon, -104, y, 36, 36);
        Write(title + " · " + detail, 123, y, 398, 55, 26, true);
        Write(title, 496, y + 19, 172, 36, 24, true);
        Write($"{ratio:P0}", 792, y + 19, 115, 36, 22);
        Paint(Box(page, title, 620, y - 10, 420, 14), Blush);
        Paint(Box(page, "Fill", 410 + 210 * ratio, y - 10, 420 * ratio, 14), color);
    }

    void Care()
    {
        Show(Stage.Care);
        checkInTime = Time.time;
        Objective("Feed Whiskers, then let him rest");
        Panel(0, -436, 980, 94);
        Write("E   Pick up, drop or use a care station", 0, -417, 960, 38, 28);
        Write("F   Open or close the entrance", 0, -455, 960, 38, 26);
        foodLabel = CreateStationLabel(foodStation ? foodStation.transform : null, "Eating...");
        if (foodLabel) foodLabel.gameObject.SetActive(false);
        playLabel = CreateStationLabel(playStation ? playStation.transform : null, "Playing...");
        if (playLabel) playLabel.gameObject.SetActive(false);
    }

    RectTransform CreateStationLabel(Transform station, string name)
    {
        if (!station) return null;
        var label = Box(page, name, 0, 0, 170, 44);
        Paint(label, Cream).raycastTarget = false;
        Label(label, name, 0, 0, 170, 44, 24, true);
        PositionMarker(label, station.position);
        return label;
    }

    void PositionMarker(RectTransform target, Vector3 worldPosition)
    {
        var screenPosition = Camera.main.WorldToScreenPoint(worldPosition);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(page, screenPosition, null, out var local);
        target.anchoredPosition = local;
    }

    void Record(NeedType type)
    {
        if (stage != Stage.Care) return;
        fed |= type == NeedType.Hunger;
        rested |= type == NeedType.Energy;
        played |= type == NeedType.Affection;
        task.text = !fed ? "Feed Whiskers" : !rested ? "Help Whiskers rest" : "Ready for pickup";
    }

    void Update()
    {
        if (Time.frameCount == entered) return;
        var kb = Keyboard.current;
        if (stage == Stage.Welcome && kb != null && kb.anyKey.wasPressedThisFrame
            && !kb.enterKey.wasPressedThisFrame && !kb.numpadEnterKey.wasPressedThisFrame) Walk();
        else if (stage == Stage.Walk)
        {
            PositionMarker(marker, rug);
            if (Vector2.Distance(player.transform.position, rug) < .75f) CheckIn();
        }
        else if (stage == Stage.CheckIn && kb != null && kb.eKey.wasPressedThisFrame) Care();
        else if (stage == Stage.Care)
        {
            carry.enabled = true;
            if (foodLabel)
            {
                foodLabel.gameObject.SetActive(foodStation.IsProcessing);
                if (foodStation.IsProcessing)
                    PositionMarker(foodLabel, foodStation.transform.position + new Vector3(-.55f, 2.25f, 0));
            }
            if (playLabel)
            {
                playLabel.gameObject.SetActive(playStation.IsProcessing);
                if (playStation.IsProcessing)
                    PositionMarker(playLabel, needs.transform.position + Vector3.up * 1.15f);
            }
            if (fed && rested && !pickup)
            {
                ActionButton("Finish stay", 697, 446, 355, Results, false);
                pickup = true;
            }
        }
    }

    bool pickup;
    void Results()
    {
        if (needs.IsPlaying || needs.IsResting || needs.IsBeingFed)
        {
            task.text = "Wait for Whiskers to finish";
            return;
        }
        float average = (needs.GetNeedRatio(NeedType.Hunger) + needs.GetNeedRatio(NeedType.Energy)
                         + needs.GetNeedRatio(NeedType.Affection)) / 3;
        int seconds = Mathf.FloorToInt(Time.time - checkInTime);
        Show(Stage.Results);
        Objective("Whiskers reunited with his owner");
        Guide("You did it! Whiskers had a wonderful stay.");
        Art(holding, -551, -237, 216, 344);
        Art(owner, -815, -80, 108, 108);
        Panel(198, 75, 942, 615);
        Art(confetti, 65, 316, 40, 40);
        Write("LEVEL COMPLETE", 227, 316, 300, 52, 26);
        Write("A purr-fect first stay!", 198, 222, 890, 108, 62);
        Write("Whiskers went home cozy, calm, and cared for.", 198, 146, 874, 59, 28);
        Stat(comfort, -78, $"{average:P0}", "COMFORT SCORE", Blush);
        Stat(coin, 198, "+" + (played ? 120 : 100), "COINS EARNED", new Color32(255,237,217,255));
        Stat(clock, 474, $"{seconds/60}:{seconds%60:00}", "STAY TIME", new Color32(239,230,250,255));
        ActionButton("Back to menu", 198, -145, 430, () => SceneManager.LoadScene(gameObject.scene.name));
    }

    void Stat(Sprite icon, float x, string value, string title, Color color)
    {
        Panel(x, 12, 252, 180, color);
        Art(icon, x, 63, 39, 39);
        Write(value, x, 9, 240, 64, 44);
        Write(title, x, -44, 240, 38, 20);
    }

    void Objective(string title)
    {
        Panel(-660, 445, 524, 102);
        Art(objective, -866, 445, 54, 54);
        Write(stage == Stage.Results ? "OBJECTIVE COMPLETE" : "CURRENT OBJECTIVE", -594, 468, 414, 35, 21, true).color = new Color32(183,75,84,255);
        task = Write(title, -594, 428, 414, 48, 24, true);
    }

    void Guide(string message)
    {
        Panel(-582, 115, 460, 175);
        Write("Mina", -574, 168, 410, 43, 24, true).color = new Color32(183,75,84,255);
        Write(message, -574, 94, 410, 116, 25, true);
    }

    void OnDestroy()
    {
        if (needs) needs.NeedFilled -= Record;
        if (!rounded) return;
        Time.timeScale = initialScale;
        Destroy(rounded.texture);
        Destroy(rounded);
        Destroy(mina);
        Destroy(holding);
        Destroy(fade);
    }

    void Panel(float x, float y, float w, float h, Color? color = null)
    {
        Surface(Box(page, "Panel", x, y, w, h), w, h, color ?? Cream);
    }

    Image Art(Sprite sprite, float x, float y, float w, float h)
    {
        var image = Box(page, sprite.name, x, y, w, h).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    Text Write(string value, float x, float y, float w, float h, int size, bool left = false)
        => Label(page, value, x, y, w, h, size, !left, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Badge(string text, float x, float y, float width)
    {
        var badge = Box(page, "Badge", x, y, width, 52);
        Paint(badge, Blush);
        Label(badge, text, 0, 0, width, 52, 24, true);
    }

    void ActionButton(string text, float x, float y, float width, UnityEngine.Events.UnityAction action, bool primary = true, Color? tint = null)
    {
        var rect = Box(page, text, x, y, width, 76);
        var face = Surface(rect, width, 76, tint ?? (primary ? Rose : Cream));
        Label(rect, text, 0, 0, width, 76, 32, true);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        var colors = button.colors;
        colors.highlightedColor = new Color32(255, 225, 211, 255);
        colors.pressedColor = new Color32(218, 183, 179, 255);
        button.colors = colors;
        button.onClick.AddListener(action);
        if (primary && EventSystem.current)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    Text Label(Transform parent, string value, float x, float y, float w, float h,
        int size, bool bold = false, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var text = Box(parent, "Label", x, y, w, h).gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.alignment = align;
        text.color = Ink;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    static RectTransform Box(Transform parent, string title, float x, float y, float w, float h)
    {
        var rect = new GameObject(title, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    Image Surface(RectTransform rect, float w, float h, Color color)
    {
        Paint(Box(rect, "Shadow", 0, -7, w, h), new Color32(74, 31, 33, 70));
        Paint(Box(rect, "Border", 0, 0, w, h), Ink);
        return Paint(Box(rect, "Face", 0, 0, w - 6, h - 6), color);
    }

    Image Paint(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.color = color;
        return image;
    }

    // One shared nine-slice keeps the corners round at every card width.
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
