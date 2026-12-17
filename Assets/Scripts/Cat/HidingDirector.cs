using System;
using System.Collections.Generic;
using UnityEngine;

// Decides when day cats hide. DayController calls BeginDay, then Register for each spawned cat.
public class HidingDirector : MonoBehaviour
{
    [SerializeField] HidingSpot[] spots;
    [SerializeField] PersonalityProfile[] personalities;

    GameConfig config;
    DayConfig day;
    int enabledSpotCount;
    bool running;
    bool warnedFewSpots;
    float checkTimer;

    readonly List<CatActor> cats = new List<CatActor>();
    readonly Dictionary<CatActor, float> affectionLowSeconds = new Dictionary<CatActor, float>();
    readonly List<bool> freeFlags = new List<bool>();

    // Raised when a cat starts walking to a hiding spot (HUD shows "Cat is hiding!").
    public event Action<CatActor> HidingStarted;

    public bool AnyHiding
    {
        get
        {
            foreach (var cat in cats)
                if (cat != null && cat.State == CatState.Hiding) return true;
            return false;
        }
    }

    // Enables hiding for one day. Pass a day with hidingEnabled false to keep it off.
    public void BeginDay(GameConfig gameConfig, DayConfig dayConfig)
    {
        config = gameConfig;
        day = dayConfig;
        cats.Clear();
        affectionLowSeconds.Clear();
        checkTimer = 0f;
        warnedFewSpots = false;
        running = config != null && day != null && day.hidingEnabled;

        if (spots == null || spots.Length == 0)
            spots = FindObjectsByType<HidingSpot>(FindObjectsSortMode.None);
        enabledSpotCount = day != null ? day.hidingSpotCount : 0;
        if (running && spots.Length < enabledSpotCount && !warnedFewSpots)
        {
            warnedFewSpots = true;
            Debug.LogWarning($"HidingDirector: day wants {enabledSpotCount} spots but the scene has {spots.Length}.", this);
        }
    }

    public void EndDay()
    {
        running = false;
        cats.Clear();
        affectionLowSeconds.Clear();
    }

    public void Register(CatActor cat)
    {
        if (cat == null || cats.Contains(cat)) return;
        cats.Add(cat);
        affectionLowSeconds[cat] = 0f;
    }

    public void Unregister(CatActor cat)
    {
        cats.Remove(cat);
        affectionLowSeconds.Remove(cat);
    }

    void Update()
    {
        if (!running) return;

        cats.RemoveAll(c => c == null);
        UpdateAffectionTimers(Time.deltaTime);

        checkTimer += Time.deltaTime;
        if (checkTimer < config.hideCheckInterval) return;
        checkTimer = 0f;
        CheckCats();
    }

    // Counts seconds that an Affectionate cat's affection stays below critical.
    void UpdateAffectionTimers(float dt)
    {
        foreach (var cat in cats)
        {
            if (!cat.Needs.IsActive(NeedType.Affection)) continue;
            bool low = cat.Needs.GetNeedRatio(NeedType.Affection) < config.criticalThreshold;
            affectionLowSeconds.TryGetValue(cat, out float t);
            affectionLowSeconds[cat] = low ? t + dt : 0f;
        }
    }

    void CheckCats()
    {
        foreach (var cat in cats)
        {
            if (!cat.CanHide) continue;
            PersonalityProfile p = FindPersonality(cat.Profile.personality);
            if (p == null) continue;

            var inputs = new HideInputs
            {
                HidingEnabled = day.hidingEnabled,
                IsRoaming = cat.State == CatState.Roaming,
                Stressed = IsStressed(cat.Needs),
                IsEnergetic = cat.Profile.personality == Personality.Energetic,
                IsAffectionate = cat.Profile.personality == Personality.Affectionate,
                AffectionBelowCriticalSeconds = affectionLowSeconds[cat]
            };
            var hideConfig = new HideConfig
            {
                affectionTimeout = p.affectionTimeoutSeconds,
                stressChance = p.stressHideChance * day.hideChanceScale,
                playfulChance = p.playfulHideChance * day.hideChanceScale
            };

            if (!HideDecider.ShouldHide(inputs, hideConfig, () => UnityEngine.Random.value)) continue;
            TryHide(cat);
        }
    }

    bool IsStressed(CatNeeds needs)
    {
        for (int i = 0; i < 3; i++)
        {
            var type = (NeedType)i;
            if (needs.IsActive(type) && needs.GetNeedRatio(type) < config.criticalThreshold) return true;
        }
        return false;
    }

    void TryHide(CatActor cat)
    {
        int usable = Mathf.Min(enabledSpotCount, spots.Length);
        freeFlags.Clear();
        for (int i = 0; i < usable; i++)
            freeFlags.Add(spots[i] != null && !spots[i].Reserved);

        int index = HideSpotSelector.Pick(freeFlags, n => UnityEngine.Random.Range(0, n));
        if (index < 0) return;

        HidingSpot spot = spots[index];
        spot.Reserve(cat);
        cat.BeginHiding(spot);
        if (cat.State != CatState.Hiding) { spot.Release(); return; }

        affectionLowSeconds[cat] = 0f;
        AudioSystem.Instance?.PlayAt(SfxId.Meow, cat.transform.position);
        AudioSystem.Instance?.Play(SfxId.HideCue);
        HidingStarted?.Invoke(cat);
    }

    PersonalityProfile FindPersonality(Personality p)
    {
        if (personalities == null) return null;
        foreach (var item in personalities)
            if (item != null && item.personality == p) return item;
        return null;
    }
}
