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
    const string CatAnimatorControllerPath = "Assets/Animation/Cat/Visuals.controller";
    const string PlayerAnimatorControllerPath = "Assets/Animation/Player/PlayerController.controller";
    const string PrototypeScenePath = "Assets/Scenes/PrototypeRoom.unity";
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

        var hudCanvas = BuildHUD(catGO, playerGO, stationGO.GetComponent<FoodStation>(), catSprite);

        var refs = BuildRuntimeObjects(catGO, playerGO, waypoints, hudCanvas);
        WireDataAssets(refs);
        CheckHidingSpots();

        EditorSceneManager.SaveScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene(), scenePath);
        AssetDatabase.Refresh();
        Debug.Log("[PurrfectHotel] Prototype scene saved → " + scenePath);
    }

    // Adds the game systems to the hand-authored PrototypeRoom scene. Existing objects are
    // only linked to, never changed, and anything that is already in the scene is skipped.
    [MenuItem("PurrfectHotel/Add Game Systems To PrototypeRoom")]
    public static void AddGameSystemsToPrototypeRoom()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        var scene = EditorSceneManager.OpenScene(PrototypeScenePath, OpenSceneMode.Single);

        var playerGO     = GameObject.Find("Player");
        var catGO        = GameObject.Find("Cat");
        var hudCanvas    = GameObject.Find("HUD");
        var waypointRoot = GameObject.Find("Waypoints");
        var intro        = Object.FindFirstObjectByType<FirstDayIntro>();
        if (playerGO == null || catGO == null || hudCanvas == null || waypointRoot == null || intro == null)
        {
            Debug.LogError("[PurrfectHotel] PrototypeRoom needs Player, Cat, HUD, Waypoints and FirstDayIntro.");
            return;
        }

        var waypoints = new Transform[waypointRoot.transform.childCount];
        for (int i = 0; i < waypoints.Length; i++)
            waypoints[i] = waypointRoot.transform.GetChild(i);

        var pixel   = GetPixelSprite();
        var player  = playerGO.GetComponent<PlayerCarry>();
        var fresh   = new RuntimeRefs();   // only what this run creates, so only that gets data assets
        bool changed = false;
        SerializedObject so;

        // Reception sits on the left of the floor diamond (see PrototypeRoomRoutes)
        var reception = Object.FindFirstObjectByType<Reception>();
        if (reception == null)
        {
            reception = BuildReception(pixel, new Vector3(-6.8f, -2.2f, 0f),
                                       new Vector3(-5.9f, -2.3f, 0f), new Vector3(-6.8f, -1.0f, 0f),
                                       out Transform _);
            fresh.reception = reception;
            changed = true;
        }

        var director = Object.FindFirstObjectByType<HidingDirector>();
        if (director == null)
        {
            var spots = Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None);
            if (spots.Length == 0) spots = BuildHidingSpots(pixel, PrototypeRoomRoutes);
            System.Array.Sort(spots, (a, b) => string.CompareOrdinal(a.name, b.name));
            director = BuildHidingDirector(spots);
            fresh.hidingDirector = director;
            changed = true;
        }

        var spawner = Object.FindFirstObjectByType<CatSpawner>();
        if (spawner == null)
        {
            var spawnPoint = new SerializedObject(reception).FindProperty("spawnPoint").objectReferenceValue;
            spawner = new GameObject("CatSpawner").AddComponent<CatSpawner>();
            so = new SerializedObject(spawner);
            so.FindProperty("spawnPoint").objectReferenceValue = spawnPoint;
            SetObjects(so.FindProperty("waypoints"), waypoints);
            so.ApplyModifiedPropertiesWithoutUndo();
            fresh.spawner = spawner;
            changed = true;
        }

        if (Object.FindFirstObjectByType<AudioSystem>() == null)
        {
            fresh.audio = new GameObject("AudioSystem").AddComponent<AudioSystem>();
            changed = true;
        }

        var dayController = Object.FindFirstObjectByType<DayController>();
        if (dayController == null)
        {
            dayController = new GameObject("DayController").AddComponent<DayController>();
            so = new SerializedObject(dayController);
            so.FindProperty("spawner").objectReferenceValue        = spawner;
            so.FindProperty("reception").objectReferenceValue      = reception;
            so.FindProperty("hidingDirector").objectReferenceValue = director;
            so.ApplyModifiedPropertiesWithoutUndo();
            fresh.dayController = dayController;
            changed = true;
        }

        var click = Object.FindFirstObjectByType<ClickInteractor>();
        if (click == null)
        {
            click = new GameObject("Interaction").AddComponent<ClickInteractor>();
            so = new SerializedObject(click);
            so.FindProperty("player").objectReferenceValue = player;
            so.ApplyModifiedPropertiesWithoutUndo();
            changed = true;
        }
        if (Object.FindFirstObjectByType<InteractionPrompt>() == null)
        {
            var prompt = click.gameObject.AddComponent<InteractionPrompt>();
            so = new SerializedObject(prompt);
            so.FindProperty("player").objectReferenceValue = player;
            so.ApplyModifiedPropertiesWithoutUndo();
            changed = true;
        }

        if (Object.FindFirstObjectByType<HudController>() == null)
        {
            var hud = CreateHudHost(hudCanvas.transform, "DayHud").AddComponent<HudController>();
            so = new SerializedObject(hud);
            so.FindProperty("dayController").objectReferenceValue = dayController;
            WireCatCardArtwork(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            changed = true;
        }

        var infoView = Object.FindFirstObjectByType<InfoPanelView>();
        if (infoView == null)
        {
            infoView = CreateHudHost(hudCanvas.transform, "InfoPanel").AddComponent<InfoPanelView>();
            changed = true;
        }
        so = new SerializedObject(click);
        if (so.FindProperty("infoPanel").objectReferenceValue == null)
        {
            so.FindProperty("infoPanel").objectReferenceValue = infoView;
            so.ApplyModifiedPropertiesWithoutUndo();
            changed = true;
        }

        var pause = Object.FindFirstObjectByType<PauseController>();
        if (pause == null)
        {
            pause = new GameObject("PauseController").AddComponent<PauseController>();
            so = new SerializedObject(pause);
            so.FindProperty("uiParent").objectReferenceValue = hudCanvas.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
            changed = true;
        }

        if (Object.FindFirstObjectByType<GameFlow>() == null)
        {
            var flow = new GameObject("GameFlow").AddComponent<GameFlow>();
            so = new SerializedObject(flow);
            so.FindProperty("days").arraySize = 5;   // DayConfig assets are assigned in WireDataAssets
            so.FindProperty("uiParent").objectReferenceValue       = hudCanvas.transform;
            so.FindProperty("dayController").objectReferenceValue  = dayController;
            so.FindProperty("intro").objectReferenceValue          = intro;
            so.FindProperty("pause").objectReferenceValue          = pause;
            so.FindProperty("tutorialCat").objectReferenceValue    = catGO;
            so.ApplyModifiedPropertiesWithoutUndo();

            // GameFlow shows the menu now, so the intro must not show its own
            so = new SerializedObject(intro);
            so.FindProperty("standaloneTutorial").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            fresh.gameFlow = flow;
            changed = true;
        }

        // Floor area for random cat destinations; cats stay on waypoints without RoomBoundary
        var boundaryGO = GameObject.Find("RoomBoundary");
        if (boundaryGO == null)
            Debug.LogWarning("[PurrfectHotel] RoomBoundary not found. Cats keep using waypoints.");
        else if (WireFloorArea(boundaryGO, spawner, catGO.GetComponent<CatMovement>()))
            changed = true;
        if (!changed)
        {
            Debug.Log("[PurrfectHotel] PrototypeRoom already has the game systems. Nothing changed.");
            return;
        }

        WireDataAssets(fresh);
        CheckHidingSpots();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.Refresh();
        Debug.Log("[PurrfectHotel] Game systems added to " + PrototypeScenePath);
    }

    // Adds FloorArea to RoomBoundary if missing and fills empty floorArea fields.
    // Returns true if anything was changed.
    static bool WireFloorArea(GameObject boundaryGO, CatSpawner spawner, CatMovement cat)
    {
        bool changed = false;
        var floor = boundaryGO.GetComponent<FloorArea>();
        if (floor == null)
        {
            floor = boundaryGO.AddComponent<FloorArea>();
            var obstacles = new System.Collections.Generic.List<Collider2D>();
            foreach (var col in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // Player and cats walk freely; the boundary is the floor outline, not an obstacle
                if (col.gameObject == boundaryGO ||
                    col.GetComponentInParent<PlayerController>() != null ||
                    col.GetComponentInParent<CatMovement>() != null) continue;
                obstacles.Add(col);
            }
            var floorSO = new SerializedObject(floor);
            floorSO.FindProperty("boundary").objectReferenceValue = boundaryGO.GetComponent<EdgeCollider2D>();
            SetObjects(floorSO.FindProperty("obstacles"), obstacles.ToArray());
            floorSO.ApplyModifiedPropertiesWithoutUndo();
            changed = true;
        }
        if (spawner != null && SetIfEmpty(spawner, "floorArea", floor)) changed = true;
        if (cat != null && SetIfEmpty(cat, "floorArea", floor)) changed = true;
        return changed;
    }
    static bool SetIfEmpty(Object target, string field, Object value)
    {
        var so   = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop.objectReferenceValue != null) return false;
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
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

        go.AddComponent<PlayerController>();   // also adds the Animator it requires
        var animator = go.GetComponent<Animator>();
        if (animator.runtimeAnimatorController == null)
            animator.runtimeAnimatorController =
                LoadAsset<RuntimeAnimatorController>(PlayerAnimatorControllerPath);

        var carry = go.AddComponent<PlayerCarry>();
        var so    = new SerializedObject(carry);
        so.FindProperty("catLayer").intValue = 1 << LayerCat;
        so.FindProperty("carryOffset").vector2Value = new Vector2(0f, -0.1f);
        so.ApplyModifiedPropertiesWithoutUndo();

        return go;
    }

    static GameObject BuildCat(Sprite sprite)
    {
        var go = new GameObject("Cat");
        go.layer = LayerCat;
        go.transform.position = new Vector3(2f, -1f, 0f);

        BuildAnimatedVisual(go, sprite, Color.white);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        var col    = go.AddComponent<CircleCollider2D>();
        col.radius = 0.45f;

        go.AddComponent<CatNeeds>();
        go.AddComponent<CatMovement>();
        go.AddComponent<CatAnimationController>();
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

    // ── Runtime objects (day flow, hiding, reception, audio, UI hosts) ───────────

    // References the data-wiring step (task 18.2) needs to assign assets.
    class RuntimeRefs
    {
        public GameFlow gameFlow;
        public DayController dayController;
        public CatSpawner spawner;
        public HidingDirector hidingDirector;
        public Reception reception;
        public AudioSystem audio;
        public FirstDayIntro intro;
    }

    static RuntimeRefs BuildRuntimeObjects(GameObject catGO, GameObject playerGO,
                                           Transform[] waypoints, GameObject hudCanvas)
    {
        var refs   = new RuntimeRefs();
        var pixel  = GetPixelSprite();
        var player = playerGO.GetComponent<PlayerCarry>();

        refs.reception = BuildReception(pixel, new Vector3(-6.0f, 0.0f, 0f),
                                        new Vector3(-5.9f, -0.9f, 0f), new Vector3(-6.0f, 1.2f, 0f),
                                        out Transform spawnPoint);
        BuildCareStations(pixel);
        refs.hidingDirector = BuildHidingDirector(BuildHidingSpots(pixel, GeneratedRoomRoutes));

        var spawnerGO = new GameObject("CatSpawner");
        refs.spawner = spawnerGO.AddComponent<CatSpawner>();
        var so = new SerializedObject(refs.spawner);
        so.FindProperty("spawnPoint").objectReferenceValue = spawnPoint;
        SetObjects(so.FindProperty("waypoints"), waypoints);
        so.ApplyModifiedPropertiesWithoutUndo();

        var audioGO = new GameObject("AudioSystem");
        refs.audio = audioGO.AddComponent<AudioSystem>();

        var dayGO = new GameObject("DayController");
        refs.dayController = dayGO.AddComponent<DayController>();
        so = new SerializedObject(refs.dayController);
        so.FindProperty("spawner").objectReferenceValue        = refs.spawner;
        so.FindProperty("reception").objectReferenceValue      = refs.reception;
        so.FindProperty("hidingDirector").objectReferenceValue = refs.hidingDirector;
        so.ApplyModifiedPropertiesWithoutUndo();

        var interactGO = new GameObject("Interaction");
        var click = interactGO.AddComponent<ClickInteractor>();
        so = new SerializedObject(click);
        so.FindProperty("player").objectReferenceValue = player;
        so.ApplyModifiedPropertiesWithoutUndo();
        var prompt = interactGO.AddComponent<InteractionPrompt>();
        so = new SerializedObject(prompt);
        so.FindProperty("player").objectReferenceValue = player;
        so.ApplyModifiedPropertiesWithoutUndo();

        // HUD hosts: full-screen children of the canvas (the views build their own UI).
        var hud   = CreateHudHost(hudCanvas.transform, "DayHud");
        var info  = CreateHudHost(hudCanvas.transform, "InfoPanel");
        var intro = CreateHudHost(hudCanvas.transform, "FirstDayIntro");

        so = new SerializedObject(hud.AddComponent<HudController>());
        so.FindProperty("dayController").objectReferenceValue = refs.dayController;
        WireCatCardArtwork(so);
        so.ApplyModifiedPropertiesWithoutUndo();

        var infoView = info.AddComponent<InfoPanelView>();
        so = new SerializedObject(click);
        so.FindProperty("infoPanel").objectReferenceValue = infoView;
        so.ApplyModifiedPropertiesWithoutUndo();

        // The tutorial cat card and controls hint stay hidden until the intro shows them.
        var catCard  = hudCanvas.transform.Find("CatCard").gameObject;
        var controls = hudCanvas.transform.Find("ControlHint").gameObject;
        catCard.SetActive(false);
        controls.SetActive(false);

        refs.intro = intro.AddComponent<FirstDayIntro>();
        so = new SerializedObject(refs.intro);
        so.FindProperty("player").objectReferenceValue   = playerGO.GetComponent<PlayerController>();
        so.FindProperty("carry").objectReferenceValue    = player;
        so.FindProperty("needs").objectReferenceValue    = catGO.GetComponent<CatNeeds>();
        so.FindProperty("movement").objectReferenceValue = catGO.GetComponent<CatMovement>();
        so.FindProperty("catCard").objectReferenceValue  = catCard;
        so.FindProperty("controls").objectReferenceValue = controls;
        so.ApplyModifiedPropertiesWithoutUndo();

        var pauseGO = new GameObject("PauseController");
        var pause   = pauseGO.AddComponent<PauseController>();
        so = new SerializedObject(pause);
        so.FindProperty("uiParent").objectReferenceValue = hudCanvas.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        // SaveSystem is a static class, so there is no scene object for it.
        // Player stays enabled and visible; GameFlow hides tutorialCat on Continue.
        var flowGO = new GameObject("GameFlow");
        refs.gameFlow = flowGO.AddComponent<GameFlow>();
        so = new SerializedObject(refs.gameFlow);
        so.FindProperty("days").arraySize = 5;   // DayConfig assets are assigned in WireDataAssets
        so.FindProperty("uiParent").objectReferenceValue       = hudCanvas.transform;
        so.FindProperty("dayController").objectReferenceValue  = refs.dayController;
        so.FindProperty("intro").objectReferenceValue          = refs.intro;
        so.FindProperty("pause").objectReferenceValue          = pause;
        so.FindProperty("tutorialCat").objectReferenceValue    = catGO;
        so.ApplyModifiedPropertiesWithoutUndo();

        return refs;
    }

    static Reception BuildReception(Sprite pixel, Vector3 position, Vector3 spawnPosition,
                                   Vector3 anchorPosition, out Transform spawnPoint)
    {
        var go = new GameObject("Reception");
        go.transform.position   = position;
        go.transform.localScale = new Vector3(1.2f, 1.0f, 1f);
        AddStationVisual(go, pixel, new Color(0.55f, 0.75f, 0.95f, 0.65f));
        var reception = go.AddComponent<Reception>();

        spawnPoint = new GameObject("SpawnPoint").transform;
        spawnPoint.position = spawnPosition;
        var anchor = new GameObject("OwnerAnchor").transform;
        anchor.position = anchorPosition;

        var so = new SerializedObject(reception);
        so.FindProperty("interactRadius").floatValue         = 2.0f;
        so.FindProperty("spawnPoint").objectReferenceValue   = spawnPoint;
        so.FindProperty("ownerAnchor").objectReferenceValue  = anchor;
        so.ApplyModifiedPropertiesWithoutUndo();
        return reception;
    }

    static void BuildCareStations(Sprite pixel)
    {
        BuildCareStation("Bed",     new Vector3(-3.0f, -2.2f, 0f), new Vector3(1.6f, 0.8f, 1f),
                         NeedType.Energy,    new Color(0.60f, 0.55f, 0.90f, 0.65f));
        BuildCareStation("CatTree", new Vector3( 1.5f,  2.0f, 0f), new Vector3(1.0f, 1.0f, 1f),
                         NeedType.Affection, new Color(0.90f, 0.55f, 0.65f, 0.65f));

        void BuildCareStation(string name, Vector3 pos, Vector3 scale, NeedType need, Color color)
        {
            var go = new GameObject(name + "Station");
            go.transform.position   = pos;
            go.transform.localScale = scale;
            AddStationVisual(go, pixel, color);
            var station = go.AddComponent<CareStation>();

            var sit = new GameObject("SitPoint").transform;
            sit.SetParent(go.transform, false);

            var so = new SerializedObject(station);
            so.FindProperty("interactRadius").floatValue       = 2.0f;
            so.FindProperty("needType").enumValueIndex         = (int)need;
            so.FindProperty("sitPoint").objectReferenceValue   = sit;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void AddStationVisual(GameObject go, Sprite pixel, Color color)
    {
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite       = pixel;
        sr.color        = color;
        sr.sortingOrder = 1;
        go.AddComponent<BoxCollider2D>().isTrigger = true;
    }

    // Hiding routes (cat walks through these in order, last one is the spot).
    // Day 4 and 5 need 4 and 5 spots in the scene (DayConfigValidator).
    static readonly Vector3[][] GeneratedRoomRoutes =
    {
        new[] { new Vector3(-3.0f,  2.0f, 0), new Vector3(-4.8f,  2.4f, 0) },
        new[] { new Vector3( 3.5f,  1.0f, 0), new Vector3( 4.0f,  2.8f, 0) },
        new[] { new Vector3( 0.5f, -3.2f, 0), new Vector3(-2.5f, -3.0f, 0) },
        new[] { new Vector3(-1.0f,  1.5f, 0), new Vector3(-0.2f,  2.8f, 0) },
        new[] { new Vector3( 5.0f,  0.0f, 0), new Vector3( 6.0f,  0.3f, 0) },
    };

    // PrototypeRoom's floor is a diamond: (-8.14,-2.22) (0,0.61) (8.13,-2.22) (0,-4.83).
    // Each spot and its found point (spot + 0.8, -0.6) lies inside it, away from the stations.
    static readonly Vector3[][] PrototypeRoomRoutes =
    {
        new[] { new Vector3(-3.2f, -2.2f, 0), new Vector3(-4.0f, -1.4f, 0) },
        new[] { new Vector3(-0.6f, -3.2f, 0), new Vector3(-1.5f, -3.4f, 0) },
        new[] { new Vector3( 1.8f, -3.1f, 0), new Vector3( 1.0f, -3.3f, 0) },
        new[] { new Vector3( 2.2f, -1.4f, 0), new Vector3( 3.0f, -0.9f, 0) },
        new[] { new Vector3( 4.4f, -1.5f, 0), new Vector3( 5.6f, -1.75f, 0) },
    };

    static HidingSpot[] BuildHidingSpots(Sprite pixel, Vector3[][] routes)
    {
        var root  = new GameObject("HidingSpots");
        var spots = new HidingSpot[routes.Length];
        for (int i = 0; i < routes.Length; i++)
        {
            var end = routes[i][routes[i].Length - 1];
            var go  = new GameObject("HidingSpot" + (i + 1));
            go.transform.SetParent(root.transform);
            go.transform.position = end;

            var area = go.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size      = new Vector2(1.4f, 1.0f);

            var ring = new GameObject("Highlight");
            ring.transform.SetParent(go.transform, false);
            ring.transform.localScale = new Vector3(1.4f, 1.0f, 1f);
            var sr = ring.AddComponent<SpriteRenderer>();
            sr.sprite       = pixel;
            sr.color        = new Color(1f, 0.9f, 0.3f, 0.45f);
            sr.sortingOrder = 1;
            sr.enabled      = false;

            var spot = go.AddComponent<HidingSpot>();
            var so   = new SerializedObject(spot);
            so.FindProperty("highlight").objectReferenceValue = sr;

            var route = new Transform[routes[i].Length];
            for (int j = 0; j < route.Length; j++)
            {
                var pt = new GameObject("Route" + (j + 1)).transform;
                pt.SetParent(go.transform);
                pt.position = routes[i][j];
                route[j] = pt;
            }
            var found = new GameObject("FoundPoint").transform;
            found.SetParent(go.transform);
            found.position = end + new Vector3(0.8f, -0.6f, 0f);

            SetObjects(so.FindProperty("route"), route);
            so.FindProperty("foundPoint").objectReferenceValue = found;
            so.FindProperty("interactArea").objectReferenceValue = area;
            so.ApplyModifiedPropertiesWithoutUndo();
            spots[i] = spot;
        }
        return spots;
    }

    static HidingDirector BuildHidingDirector(HidingSpot[] spots)
    {
        var dirGO    = new GameObject("HidingDirector");
        var director = dirGO.AddComponent<HidingDirector>();
        var dso      = new SerializedObject(director);
        SetObjects(dso.FindProperty("spots"), spots);
        dso.ApplyModifiedPropertiesWithoutUndo();
        return director;
    }

    static GameObject CreateHudHost(Transform canvas, string name)
    {
        var go = CreateUIObject(name, canvas);
        SetAnchors(go, Vector2.zero, Vector2.one, V2(0.5f,0.5f), Vector2.zero, Vector2.zero);
        return go;
    }

    static void SetObjects(SerializedProperty prop, Object[] items)
    {
        prop.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    const string DataPath    = "Assets/Data";
    const string PrefabPath  = "Assets/Prefabs";
    const string SpritePath  = "Assets/FirstStay";

    // Builds cat prefabs, makes sure the default data assets exist and assigns them.
    // A missing asset logs an error and is skipped; the build keeps going.
    static void WireDataAssets(RuntimeRefs refs)
    {
        // Creates only assets that are missing
        DefaultAssetGenerator.CreateDefaults();

        var gameConfig = LoadAsset<GameConfig>(DataPath + "/GameConfig.asset");
        var personalities = new[]
        {
            LoadAsset<PersonalityProfile>(DataPath + "/Personalities/Calm.asset"),
            LoadAsset<PersonalityProfile>(DataPath + "/Personalities/Energetic.asset"),
            LoadAsset<PersonalityProfile>(DataPath + "/Personalities/Affectionate.asset"),
        };
        var days = new DayConfig[5];
        for (int i = 0; i < days.Length; i++)
            days[i] = LoadAsset<DayConfig>(DataPath + "/Days/Day" + (i + 1) + ".asset");

        // Only the objects set in refs are wired, so the PrototypeRoom command can pass
        // just the ones it created (null entries are skipped).
        SerializedObject so;
        if (refs.spawner != null)
        {
            // Cat prefabs share cat.png and differ by tint; the spawner uses the Calm one
            // and recolours it with the CatProfile tint.
            var catSprite = LoadAsset<Sprite>(AssetsPath + "/cat.png");
            var calm = BuildCatPrefab("Cat_Calm",        catSprite, Color.white);
            BuildCatPrefab("Cat_Energetic",              catSprite, new Color(1f, 0.85f, 0.6f));
            BuildCatPrefab("Cat_Affectionate",           catSprite, new Color(1f, 0.8f, 0.9f));

            so = new SerializedObject(refs.spawner);
            so.FindProperty("catPrefab").objectReferenceValue = calm != null ? calm.GetComponent<CatActor>() : null;
            SetObjects(so.FindProperty("personalities"), personalities);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        if (refs.hidingDirector != null)
        {
            so = new SerializedObject(refs.hidingDirector);
            SetObjects(so.FindProperty("personalities"), personalities);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        if (refs.dayController != null)
        {
            so = new SerializedObject(refs.dayController);
            so.FindProperty("gameConfig").objectReferenceValue = gameConfig;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        if (refs.gameFlow != null)
        {
            so = new SerializedObject(refs.gameFlow);
            SetObjects(so.FindProperty("days"), days);
            so.FindProperty("menuBackground").objectReferenceValue = LoadAsset<Sprite>(SpritePath + "/hotel.jpg");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        if (refs.audio != null)
        {
            // Empty bank when there are no clips: AudioSystem stays silent
            var bank = LoadAsset<AudioBank>(DataPath + "/AudioBank.asset", false);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<AudioBank>();
                AssetDatabase.CreateAsset(bank, DataPath + "/AudioBank.asset");
                AssetDatabase.SaveAssets();
            }
            so = new SerializedObject(refs.audio);
            so.FindProperty("bank").objectReferenceValue = bank;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        if (refs.reception != null)
        {
            so = new SerializedObject(refs.reception);
            so.FindProperty("heartSprite").objectReferenceValue    = LoadAsset<Sprite>(SpritePath + "/heart.png");
            so.FindProperty("confettiSprite").objectReferenceValue = LoadAsset<Sprite>(SpritePath + "/confetti.png");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        if (refs.intro != null)
        {
            so = new SerializedObject(refs.intro);
            foreach (var name in new[] { "hotel", "paw", "poses", "glow", "guest", "meal", "bed", "heart",
                                         "comfort", "coin", "clock", "objective", "owner", "confetti" })
                so.FindProperty(name).objectReferenceValue =
                    LoadAsset<Sprite>(SpritePath + "/" + name + (name == "hotel" ? ".jpg" : ".png"));
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void WireCatCardArtwork(SerializedObject hud)
    {
        var artwork = hud.FindProperty("catCardArtwork");
        artwork.FindPropertyRelative("background").objectReferenceValue = LoadAsset<Sprite>(AssetsPath + "/card-bg.png");
        artwork.FindPropertyRelative("portraitFrame").objectReferenceValue = LoadAsset<Sprite>(AssetsPath + "/avatar-frame.png");
        artwork.FindPropertyRelative("portrait").objectReferenceValue = LoadAsset<Sprite>(AssetsPath + "/cat.png");
        artwork.FindPropertyRelative("track").objectReferenceValue = LoadAsset<Sprite>(AssetsPath + "/bar-bg.png");
        artwork.FindPropertyRelative("fill").objectReferenceValue = LoadAsset<Sprite>(AssetsPath + "/bar-fill.png");
    }

    static T LoadAsset<T>(string path, bool logError = true) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null && logError)
            Debug.LogError("[PurrfectHotel] Missing asset: " + path);
        return asset;
    }

    static GameObject BuildCatPrefab(string name, Sprite sprite, Color tint)
    {
        if (!AssetDatabase.IsValidFolder(PrefabPath))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        var go = new GameObject(name);
        go.layer = LayerCat;

        BuildAnimatedVisual(go, sprite, tint);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        go.AddComponent<CircleCollider2D>().radius = 0.45f;

        go.AddComponent<CatNeeds>();
        go.AddComponent<CatMovement>();
        go.AddComponent<CatActor>();
        go.AddComponent<CatAnimationController>();

        var status = go.AddComponent<CatStatusView>();
        var so = new SerializedObject(status);
        so.FindProperty("needs").objectReferenceValue         = go.GetComponent<CatNeeds>();
        so.FindProperty("hungerIcon").objectReferenceValue    = LoadAsset<Sprite>(SpritePath + "/meal.png");
        so.FindProperty("energyIcon").objectReferenceValue    = LoadAsset<Sprite>(SpritePath + "/bed.png");
        so.FindProperty("affectionIcon").objectReferenceValue = LoadAsset<Sprite>(SpritePath + "/heart.png");
        so.FindProperty("hidingSprite").objectReferenceValue  = GetPixelSprite();
        so.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath + "/" + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static void BuildAnimatedVisual(GameObject cat, Sprite sprite, Color tint)
    {
        var visuals = new GameObject("Visuals");
        visuals.layer = cat.layer;
        visuals.transform.SetParent(cat.transform, false);
        visuals.transform.localPosition = new Vector3(0.16f, -0.43f, 0f);
        visuals.transform.localScale = Vector3.one * 0.2f;

        var renderer = visuals.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = tint;
        renderer.sortingOrder = 2;

        var animator = visuals.AddComponent<Animator>();
        animator.runtimeAnimatorController = LoadAsset<RuntimeAnimatorController>(CatAnimatorControllerPath);
    }

    static void CheckHidingSpots()
    {
        int count = Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None).Length;
        if (count < 2 || count > 5)
            Debug.LogError("[PurrfectHotel] Expected 2 to 5 hiding spots, found " + count);
    }

    // ── HUD ───────────────────────────────────────────────────────────────────

    static GameObject BuildHUD(GameObject catGO, GameObject playerGO, FoodStation fs, Sprite catPortrait)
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
        return canvasGO;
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
