using UnityEditor;
using UnityEngine;

public static class DefaultAssetGenerator
{
    const string Root = "Assets/Data";

    [MenuItem("PurrfectHotel/Create Default Data Assets")]
    public static void CreateDefaults()
    {
        EnsureFolder(Root);
        EnsureFolder(Root + "/Personalities");
        EnsureFolder(Root + "/Cats");
        EnsureFolder(Root + "/Days");

        Make<GameConfig>(Root + "/GameConfig.asset", null);

        Make<PersonalityProfile>(Root + "/Personalities/Calm.asset", p =>
        {
            p.personality = Personality.Calm; p.needMultipliers = new[] { 1f, 1.5f, 1f };
        });
        Make<PersonalityProfile>(Root + "/Personalities/Energetic.asset", p =>
        {
            p.personality = Personality.Energetic; p.needMultipliers = new[] { 1f, 1f, 1.5f };
        });
        Make<PersonalityProfile>(Root + "/Personalities/Affectionate.asset", p =>
        {
            p.personality = Personality.Affectionate; p.needMultipliers = new[] { 1f, 1f, 2f };
        });

        CatProfile luna = Cat("Luna", Personality.Calm, Color.white, "Please take good care of Luna!");
        CatProfile mochi = Cat("Mochi", Personality.Energetic, new Color(1f, 0.85f, 0.6f), "Mochi never sits still!");
        CatProfile mimi = Cat("Mimi", Personality.Affectionate, new Color(1f, 0.8f, 0.9f), "Mimi loves attention.");
        CatProfile whiskers = Cat("Whiskers", Personality.Calm, Color.white, "Whiskers is a quiet guest.");

        Day(1, 95f, NeedMask.All, 2, false, 0, new[] { Entry(luna, 2f, 42f), Entry(mochi, 25f, 45f) },
            new[] { 3.5f, 3f, 4f }, 25f);
        Day(2, 360f, NeedMask.All, 3, true, 2, new[] { Entry(luna, 5f, 150f), Entry(mimi, 60f, 150f) });
        Day(3, 420f, NeedMask.All, 3, true, 3, new[] { Entry(luna, 5f, 150f), Entry(mochi, 60f, 150f), Entry(mimi, 120f, 150f) });
        Day(4, 480f, NeedMask.All, 4, true, 4, new[] { Entry(luna, 5f, 180f), Entry(mochi, 40f, 180f), Entry(mimi, 80f, 180f) });
        Day(5, 540f, NeedMask.All, 4, true, 5, new[] { Entry(luna, 5f, 180f), Entry(mochi, 40f, 180f), Entry(mimi, 80f, 180f), Entry(whiskers, 120f, 180f) });

        AssetDatabase.SaveAssets();
        Debug.Log("Default data assets are in " + Root);
    }

    static CatProfile Cat(string name, Personality personality, Color tint, string message)
    {
        return Make<CatProfile>(Root + "/Cats/" + name + ".asset", c =>
        {
            c.id = name.ToLower();
            c.displayName = name;
            c.personality = personality;
            c.tint = tint;
            c.ownerMessage = message;
            c.thankYouMessage = "Thank you for looking after " + name + "!";
        });
    }

    static DayScheduleEntry Entry(CatProfile cat, float arrival, float stay)
    {
        return new DayScheduleEntry { cat = cat, arrivalTime = arrival, stayDuration = stay };
    }

    static void Day(int number, float duration, NeedMask needs, int maxCats, bool hiding, int spots,
        DayScheduleEntry[] schedule, float[] decayMultipliers = null, float pickupTime = 0f)
    {
        Make<DayConfig>(Root + "/Days/Day" + number + ".asset", d =>
        {
            d.dayNumber = number;
            d.durationSeconds = duration;
            d.activeNeeds = needs;
            d.maxActiveCats = maxCats;
            d.hidingEnabled = hiding;
            d.hidingSpotCount = spots;
            d.schedule = schedule;
            if (decayMultipliers != null) d.decayMultipliers = decayMultipliers;
            d.pickupTimeOverride = pickupTime;
        });
    }

    // Creates the asset only if it does not exist; returns the existing or new asset.
    static T Make<T>(string path, System.Action<T> init) where T : ScriptableObject
    {
        T existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null) return existing;
        T asset = ScriptableObject.CreateInstance<T>();
        if (init != null) init(asset);
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int i = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
    }
}
