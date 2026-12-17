using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;

// Generates a separate scene so the playable room keeps its hand-authored changes.
public static class PrototypeSceneBuilder
{
    const string GeneratedScenePath = "Assets/Scenes/GeneratedPrototypeRoom.unity";
    const string AssetsPath = "Assets/my-new";
    const int    LayerPlayer = 8;
    const int    LayerCat    = 9;

    [MenuItem("PurrfectHotel/Generate Separate Prototype Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scenePath = AssetDatabase.GenerateUniqueAssetPath(GeneratedScenePath);

        var bgSprite     = ImportSprite($"{AssetsPath}/bg.png",           300,  0.5f, 0.5f);
        var playerSprite = ImportSprite($"{AssetsPath}/player-woman.png", 350,  0.5f, 0.5f);
        var catSprite    = ImportSprite($"{AssetsPath}/cat.png",          800,  0.5f, 0.5f);

        EnsureLayers();

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        AddGlobalLight();
        AddCamera();
        BuildBackground(bgSprite);

        // Invisible room boundary that matches the isometric floor polygon in bg.png
        BuildRoomEdge();
        // Invisible furniture obstacles (player-only physics; cat controlled by waypoints)
        BuildFurniture();

        var catGO     = BuildCat(catSprite);
        var waypoints = BuildWaypoints();
        WireWaypoints(catGO, waypoints);

        var playerGO     = BuildPlayer(playerSprite);
        var feedingPoint = BuildFeedingPoint();
        var stationGO    = BuildFoodStation(feedingPoint);

        BuildHUD(catGO, playerGO, stationGO.GetComponent<FoodStation>(), catSprite);

        EditorSceneManager.SaveScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene(), scenePath);
        AssetDatabase.Refresh();
        Debug.Log("[PurrfectHotel] Prototype scene saved → " + scenePath);
    }

    // ── Layers ───────────────────────────────────────────────────────────────

    static void EnsureLayers()
    {
        var so     = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("ProjectSettings/TagManager.asset"));
        var layers = so.FindProperty("layers");
        TrySetLayer(layers, LayerPlayer, "Player");
        TrySetLayer(layers, LayerCat,    "Cat");
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    static void TrySetLayer(SerializedProperty layers, int index, string name)
    {
        var el = layers.GetArrayElementAtIndex(index);
        if (string.IsNullOrEmpty(el.stringValue)) el.stringValue = name;
    }

    // ── Scene objects ─────────────────────────────────────────────────────────

    static void AddGlobalLight()
    {
        var go    = new GameObject("Global Light 2D");
        var light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.intensity = 1f;
    }

    static void AddCamera()
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = new Vector3(0, 0, -10);

        var cam = go.AddComponent<Camera>();
        cam.orthographic     = true;
        cam.orthographicSize = 5f;
        cam.clearFlags       = CameraClearFlags.SolidColor;
        cam.backgroundColor  = new Color(0.95f, 0.82f, 0.70f);

        go.AddComponent<AudioListener>();
        go.AddComponent<UniversalAdditionalCameraData>();
    }

    static void BuildBackground(Sprite sprite)
    {
        var go = new GameObject("Background");
        go.transform.position = Vector3.zero;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite       = sprite;
        sr.sortingOrder = -2;
        // bg.png at PPU 300 → ~18.3 × 10.2 world units, filling a 16:9 orthoSize-5 camera
    }

    // ── Room boundary (EdgeCollider2D closed loop matching the isometric floor) ───

    // Polygon approximates the isometric floor outline in bg.png.
    // bg.png: 5504×3072 pixels, PPU=300 → world centre at (0,0).
    // Pixel→world: x = (px - 2752)/300,  y = (1536 - py)/300
    static void BuildRoomEdge()
    {
        var go  = new GameObject("RoomBoundary");
        var col = go.AddComponent<EdgeCollider2D>();

        // Six corners of the isometric room floor, closed by repeating the first point
        col.points = new Vector2[]
        {
            new Vector2(-4.5f,  3.5f),   // back-left
            new Vector2( 4.5f,  3.5f),   // back-right
            new Vector2( 7.0f, -0.5f),   // right
            new Vector2( 1.5f, -4.0f),   // front-right
            new Vector2(-1.5f, -4.0f),   // front-left
            new Vector2(-7.0f, -0.5f),   // left
            new Vector2(-4.5f,  3.5f),   // close the loop
        };
    }

    // ── Furniture obstacles (invisible; player can't walk through them) ──────

    static void BuildFurniture()
    {
        var root = new GameObject("Furniture");

        // Sofa (center-left)
        AddObstacle(root, "Sofa",      new Vector2(-2.5f,  0.3f), new Vector2(5.0f, 1.5f));
        // Cat tree (center-back)
        AddObstacle(root, "CatTree",   new Vector2( 1.5f,  2.0f), new Vector2(2.0f, 2.0f));
        // Armchair + ottoman (bottom-left)
        AddObstacle(root, "Armchair",  new Vector2(-5.0f, -2.5f), new Vector2(2.0f, 2.0f));
    }

    static void AddObstacle(GameObject parent, string name, Vector2 center, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform);
        go.transform.position = center;
        var col  = go.AddComponent<BoxCollider2D>();
        col.size = size;   // localScale = 1, so world-space size = col.size
    }

    // ── Characters & stations ─────────────────────────────────────────────────

    static GameObject BuildPlayer(Sprite sprite)
    {
        var go = new GameObject("Player");
        go.layer = LayerPlayer;
        go.transform.position = new Vector3(-3f, 0f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite       = sprite;
        sr.sortingOrder = 2;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints  = RigidbodyConstraints2D.FreezeRotation;

        var col    = go.AddComponent<CircleCollider2D>();
        col.radius = 0.3f;
        col.offset = new Vector2(0f, -0.4f);

        go.AddComponent<PlayerController>();

        var carry = go.AddComponent<PlayerCarry>();
        var so    = new SerializedObject(carry);
        so.FindProperty("catLayer").intValue = 1 << LayerCat;
        so.ApplyModifiedPropertiesWithoutUndo();

        return go;
    }

    static GameObject BuildCat(Sprite sprite)
    {
        var go = new GameObject("Cat");
        go.layer = LayerCat;
        go.transform.position = new Vector3(2f, -1f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite       = sprite;
        sr.sortingOrder = 2;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        var col    = go.AddComponent<CircleCollider2D>();
        col.radius = 0.45f;

        go.AddComponent<CatNeeds>();
        go.AddComponent<CatMovement>();
        return go;
    }

    static Transform[] BuildWaypoints()
    {
        // Placed inside the floor polygon, routes checked to avoid sofa, cat tree, armchair.
        // Loop: right-bottom → center-bottom → left-center → right-top
        Vector3[] positions =
        {
            new Vector3( 4.5f, -1.5f, 0),   // near food bowl area, right side
            new Vector3( 1.0f, -3.2f, 0),   // center-bottom open floor
            new Vector3(-1.5f, -1.0f, 0),   // center-left, below sofa
            new Vector3( 5.5f,  1.0f, 0),   // right-back open area
        };

        var root   = new GameObject("Waypoints");
        var result = new Transform[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            var wp = new GameObject("Waypoint" + (i + 1));
            wp.transform.SetParent(root.transform);
            wp.transform.position = positions[i];
            result[i] = wp.transform;
        }
        return result;
    }

    static void WireWaypoints(GameObject catGO, Transform[] waypoints)
    {
        var so   = new SerializedObject(catGO.GetComponent<CatMovement>());
        var prop = so.FindProperty("waypoints");
        prop.arraySize = waypoints.Length;
        for (int i = 0; i < waypoints.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = waypoints[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Empty Transform that marks where the cat sits while eating at the food bowls
    static Transform BuildFeedingPoint()
    {
        var go = new GameObject("FeedingPoint");
        go.transform.position = new Vector3(4.5f, -1.8f, 0f);
        return go.transform;
    }

    static GameObject BuildFoodStation(Transform feedingPoint)
    {
        var go = new GameObject("FoodStation");
        // Positioned over the drawn food bowls in bg.png
        go.transform.position   = new Vector3(4.0f, -2.0f, 0f);
        go.transform.localScale = new Vector3(1.2f, 0.6f, 1f); // wide, low bowl shape

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite       = GetPixelSprite();
        sr.color        = new Color(0.95f, 0.70f, 0.30f, 0.65f);
        sr.sortingOrder = 1;

        var col     = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;

        var fs = go.AddComponent<FoodStation>();
        var so = new SerializedObject(fs);
        so.FindProperty("interactRadius").floatValue  = 2.0f;
        so.FindProperty("feedRate").floatValue        = 20f;
        so.FindProperty("feedingPoint").objectReferenceValue = feedingPoint;
        so.ApplyModifiedPropertiesWithoutUndo();

        AddFeedingProgress(go, fs);
        return go;
    }

    // ── HUD ───────────────────────────────────────────────────────────────────

    static void BuildHUD(GameObject catGO, GameObject playerGO, FoodStation fs, Sprite catPortrait)
    {
        var esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
        var inputModuleType = System.Type.GetType(
            "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        esGO.AddComponent(inputModuleType ?? typeof(StandaloneInputModule));

        var canvasGO = new GameObject("HUD");
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode        = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        BuildCatCard(canvasGO.transform, catGO.GetComponent<CatNeeds>(), catPortrait);
        BuildControlHint(canvasGO.transform);
    }

    static void BuildCatCard(Transform canvas, CatNeeds catNeeds, Sprite portrait)
    {
        var card = CreateUIObject("CatCard", canvas);
        SetAnchors(card, V2(0,0), V2(0,0), V2(0,0), new Vector2(16, 16), new Vector2(260, 110));
        card.AddComponent<CanvasRenderer>();
        card.AddComponent<Image>().color = new Color(0.98f, 0.94f, 0.90f, 0.92f);

        // Portrait
        var portraitGO = CreateUIObject("Portrait", card.transform);
        SetAnchors(portraitGO, V2(0,0.5f), V2(0,0.5f), V2(0,0.5f), new Vector2(10,0), new Vector2(70,70));
        portraitGO.AddComponent<CanvasRenderer>();
        var pImg = portraitGO.AddComponent<Image>();
        pImg.sprite = portrait; pImg.preserveAspect = true;

        // Name
        var nameGO = CreateUIObject("Name", card.transform);
        SetAnchors(nameGO, V2(0,0.5f), V2(1,1), V2(0,1), new Vector2(90,-4), new Vector2(-10,-32));
        var nameT = nameGO.AddComponent<Text>();
        nameT.text = "Whiskers"; nameT.fontSize = 20; nameT.fontStyle = FontStyle.Bold;
        nameT.color = new Color(0.3f, 0.15f, 0.1f); nameT.alignment = TextAnchor.LowerLeft;

        // Subtitle
        var subGO = CreateUIObject("Subtitle", card.transform);
        SetAnchors(subGO, V2(0,0.5f), V2(1,0.5f), V2(0,1), new Vector2(90,-4), new Vector2(-10,-18));
        var subT = subGO.AddComponent<Text>();
        subT.text = "Orange tabby"; subT.fontSize = 13;
        subT.color = new Color(0.5f, 0.35f, 0.25f); subT.alignment = TextAnchor.UpperLeft;

        // Hunger label
        var labelGO = CreateUIObject("HungerLabel", card.transform);
        SetAnchors(labelGO, V2(0,0), V2(0,0), V2(0,0), new Vector2(90,34), new Vector2(80,18));
        var labelT = labelGO.AddComponent<Text>();
        labelT.text = "Hunger"; labelT.fontSize = 14;
        labelT.color = new Color(0.4f, 0.22f, 0.14f); labelT.alignment = TextAnchor.MiddleLeft;

        // Hunger slider (beige track, red→green fill)
        var (slider, fillImg) = CreateSlider(card.transform,
            V2(0,0), V2(1,0), V2(0,0), new Vector2(90,10), new Vector2(-100, 18));
        fillImg.color = new Color(0.90f, 0.35f, 0.35f);

        // Percentage text — wired to HungerUI so it updates live
        var pctGO = CreateUIObject("HungerPct", card.transform);
        SetAnchors(pctGO, V2(1,0), V2(1,0), V2(1,0), new Vector2(-6,10), new Vector2(44,18));
        var pctText = pctGO.AddComponent<Text>();
        pctText.text = "60%"; pctText.fontSize = 13;
        pctText.alignment = TextAnchor.MiddleRight;
        pctText.color = new Color(0.4f, 0.22f, 0.14f);

        // Wire HungerUI — including the live percentage Text
        var hungerUI = card.AddComponent<HungerUI>();
        var so = new SerializedObject(hungerUI);
        so.FindProperty("cat").objectReferenceValue             = catNeeds;
        so.FindProperty("hungerSlider").objectReferenceValue    = slider;
        so.FindProperty("fillImage").objectReferenceValue       = fillImg;
        so.FindProperty("percentageText").objectReferenceValue  = pctText;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BuildControlHint(Transform canvas)
    {
        var go = CreateUIObject("ControlHint", canvas);
        SetAnchors(go, V2(1,0), V2(1,0), V2(1,0), new Vector2(-16,16), new Vector2(300,36));
        go.AddComponent<CanvasRenderer>();
        go.AddComponent<Image>().color = new Color(0,0,0,0.35f);

        var txt = CreateUIObject("Text", go.transform);
        SetAnchors(txt, Vector2.zero, Vector2.one, V2(0.5f,0.5f), Vector2.zero, new Vector2(-16,0));
        var t = txt.AddComponent<Text>();
        t.text = "WASD: Move   E: Pick up / Use station / Release";
        t.fontSize = 15; t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(1,1,1,0.9f);
    }

    // World-space progress bar above the food station (shows feeding progress)
    static void AddFeedingProgress(GameObject stationGO, FoodStation fs)
    {
        var panelGO = new GameObject("FeedingProgress");
        panelGO.transform.SetParent(stationGO.transform);
        panelGO.transform.localPosition = new Vector3(0f, 2.8f, 0f);
        panelGO.transform.localScale    = new Vector3(0.014f, 0.028f, 1f);

        var canvas = panelGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.WorldSpace;
        canvas.sortingOrder = 15;
        panelGO.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 20);

        var bgGO = CreateUIObject("Track", panelGO.transform);
        SetAnchors(bgGO, Vector2.zero, Vector2.one, V2(0.5f,0.5f), Vector2.zero, Vector2.zero);
        bgGO.AddComponent<CanvasRenderer>();
        bgGO.AddComponent<Image>().color = new Color(0.88f, 0.80f, 0.72f, 0.9f);

        var fillGO = CreateUIObject("Fill", panelGO.transform);
        SetAnchors(fillGO, V2(0,0), V2(1,1), V2(0,0.5f), Vector2.zero, Vector2.zero);
        fillGO.AddComponent<CanvasRenderer>();
        var fillImg        = fillGO.AddComponent<Image>();
        fillImg.color      = new Color(0.95f, 0.60f, 0.20f);
        fillImg.type       = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 0f;

        var fpUI = stationGO.AddComponent<FeedingProgressUI>();
        var so   = new SerializedObject(fpUI);
        so.FindProperty("station").objectReferenceValue      = fs;
        so.FindProperty("progressFill").objectReferenceValue = fillImg;
        so.FindProperty("panel").objectReferenceValue        = panelGO;
        so.ApplyModifiedPropertiesWithoutUndo();

        panelGO.SetActive(false);
    }

    // ── UI helpers ────────────────────────────────────────────────────────────

    static (Slider slider, Image fillImage) CreateSlider(
        Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 pos, Vector2 size)
    {
        var root = CreateUIObject("Slider", parent);
        SetAnchors(root, anchorMin, anchorMax, pivot, pos, size);
        root.AddComponent<CanvasRenderer>();
        root.AddComponent<Image>().color = new Color(0.90f, 0.85f, 0.78f);

        var slider          = root.AddComponent<Slider>();
        slider.minValue     = 0f;
        slider.maxValue     = 1f;
        slider.value        = 0.6f;   // matches initialHunger default (60%)
        slider.interactable = false;
        slider.direction    = Slider.Direction.LeftToRight;

        var fillArea = CreateUIObject("Fill Area", root.transform);
        SetAnchors(fillArea, Vector2.zero, Vector2.one, V2(0.5f,0.5f), Vector2.zero, new Vector2(-20,0));

        var fillGO = CreateUIObject("Fill", fillArea.transform);
        SetAnchors(fillGO, Vector2.zero, Vector2.one, V2(0.5f,0.5f), Vector2.zero, new Vector2(10,0));
        fillGO.AddComponent<CanvasRenderer>();
        var fillImg   = fillGO.AddComponent<Image>();
        fillImg.color = Color.red;
        slider.fillRect = fillGO.GetComponent<RectTransform>();

        var handleArea = CreateUIObject("Handle Slide Area", root.transform);
        SetAnchors(handleArea, Vector2.zero, Vector2.one, V2(0.5f,0.5f), Vector2.zero, new Vector2(-20,0));
        var handleGO = CreateUIObject("Handle", handleArea.transform);
        SetAnchors(handleGO, Vector2.zero, V2(0,1), V2(0.5f,0.5f), Vector2.zero, new Vector2(20,0));
        handleGO.AddComponent<CanvasRenderer>();
        handleGO.AddComponent<Image>().color = Color.clear;
        slider.handleRect = handleGO.GetComponent<RectTransform>();

        return (slider, fillImg);
    }

    static GameObject CreateUIObject(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        return go;
    }

    static void SetAnchors(GameObject go, Vector2 anchorMin, Vector2 anchorMax,
                           Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    static Vector2 V2(float x, float y) => new Vector2(x, y);

    // ── Asset helpers ─────────────────────────────────────────────────────────

    static Sprite ImportSprite(string path, float ppu, float pivotX = 0.5f, float pivotY = 0.5f)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) { Debug.LogWarning("[PurrfectHotel] Missing: " + path); return null; }
        importer.textureType         = TextureImporterType.Sprite;
        importer.spriteImportMode    = SpriteImportMode.Single;
        importer.spritePivot         = new Vector2(pivotX, pivotY);
        importer.spritePixelsPerUnit = ppu;
        importer.mipmapEnabled       = false;
        importer.filterMode          = FilterMode.Bilinear;
        importer.maxTextureSize      = 8192;
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite GetPixelSprite()
    {
        const string assetPath = "Assets/Sprites/pixel.png";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (existing != null) return existing;

        Directory.CreateDirectory(Application.dataPath + "/Sprites");
        var tex    = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var pixels = new Color[16];
        for (int i = 0; i < 16; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels); tex.Apply();
        File.WriteAllBytes(Application.dataPath + "/Sprites/pixel.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(assetPath);
        var imp = (TextureImporter)AssetImporter.GetAtPath(assetPath);
        imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point; imp.mipmapEnabled = false;
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }
}
