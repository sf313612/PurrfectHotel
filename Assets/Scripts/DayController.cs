using System;
using System.Collections.Generic;
using PurrfectHotel.Core;
using UnityEngine;

// Summary of one finished day. Shown by the results screen.
public class DayResult
{
    public int dayNumber;
    public List<CatOutcome> outcomes = new List<CatOutcome>();
    public int missedCount;
    public int stars;
    public int coins;
    public int projectedTotal;   // coins before this day + coins earned today
}

// Runs one day: ticks DayRun, spawns cats on check-in and cleans up after pickups.
// GameFlow calls StartDay; the HUD and results screen listen to the events below.
public class DayController : MonoBehaviour
{
    [SerializeField] GameConfig gameConfig;
    [SerializeField] CatSpawner spawner;
    [SerializeField] Reception reception;
    [SerializeField] HidingDirector hidingDirector;

    DayRun run;
    DayConfig day;
    int coinsBefore;
    readonly Dictionary<string, CatActor> cats = new Dictionary<string, CatActor>();
    readonly Dictionary<string, CatProfile> profiles = new Dictionary<string, CatProfile>();
    readonly List<CatOutcome> outcomes = new List<CatOutcome>();

    public bool IsRunning { get; private set; }
    public int DayNumber => day != null ? day.dayNumber : 0;
    public float Elapsed => run != null ? run.Elapsed : 0f;
    public float Duration => day != null ? day.durationSeconds : 0f;
    public float Progress => Duration > 0f ? Mathf.Clamp01(Elapsed / Duration) : 0f;
    public int ActiveCatCount => cats.Count;
    public IEnumerable<CatActor> ActiveCats => cats.Values;
    public GameConfig Config => gameConfig;

    // Short message for the toast view (check-in, hiding, pickup reminder, reward).
    public event Action<string> Toast;
    public event Action<CatActor> CatCheckedIn;
    // Owner arrived for a cat: show the owner view at Reception.OwnerAnchor.
    public event Action<CatActor, string> OwnerArrived;
    public event Action<string> PickupMissed;       // cat id
    public event Action<CatActor> CatReturned;
    public event Action<DayResult> DayFinished;

    void OnEnable()
    {
        if (reception != null) reception.CatHandedOver += OnHandedOver;
        if (hidingDirector != null) hidingDirector.HidingStarted += OnHidingStarted;
    }

    void OnDisable()
    {
        if (reception != null) reception.CatHandedOver -= OnHandedOver;
        if (hidingDirector != null) hidingDirector.HidingStarted -= OnHidingStarted;
    }

    // savedCoins is the coin total before this day (used for DayResult.projectedTotal).
    public void StartDay(DayConfig dayConfig, int savedCoins)
    {
        if (gameConfig == null)
        {
            Debug.LogError("DayController: GameConfig is missing, day not started.", this);
            return;
        }
        int spots = FindObjectsByType<HidingSpot>(FindObjectsSortMode.None).Length;
        string error = DayConfigValidator.Validate(dayConfig, spots);
        if (error != null)
        {
            Debug.LogError("DayController: " + error + ", day not started.", this);
            return;
        }

        day = dayConfig;
        coinsBefore = savedCoins;
        cats.Clear();
        profiles.Clear();
        outcomes.Clear();

        var schedule = new List<ScheduleEntry>();
        foreach (var e in day.schedule)
        {
            if (e == null || e.cat == null) continue;
            profiles[e.cat.id] = e.cat;
            schedule.Add(new ScheduleEntry(e.cat.id, e.arrivalTime, e.stayDuration));
        }

        float pickupTime = day.pickupTimeOverride > 0f ? day.pickupTimeOverride : gameConfig.pickupTimeSeconds;
        run = new DayRun(schedule, day.maxActiveCats, day.durationSeconds, pickupTime);
        if (reception != null) reception.Bind(run, gameConfig.reward);
        if (hidingDirector != null) hidingDirector.BeginDay(gameConfig, day);
        IsRunning = true;
        AudioSystem.Instance?.StartMusic();
    }

    // Stops the day without a result (Exit to Menu).
    public void StopDay()
    {
        IsRunning = false;
        AudioSystem.Instance?.StopMusic();
        if (hidingDirector != null) hidingDirector.EndDay();
        foreach (var cat in cats.Values)
            if (cat != null) cat.RemoveFromHotel();
        cats.Clear();
    }

    void Update()
    {
        if (!IsRunning || GameClock.IsPaused) return;

        bool anyHiding = hidingDirector != null && hidingDirector.AnyHiding;
        foreach (var e in run.Tick(Time.deltaTime, anyHiding))
        {
            switch (e.Kind)
            {
                case DayEventKind.CheckedIn: OnCheckedIn(e.CatId); break;
                case DayEventKind.PickupStarted: OnPickupStarted(e.CatId); break;
                case DayEventKind.PickupMissed: OnPickupMissed(e.CatId); break;
                case DayEventKind.Finished: OnFinished(); break;
            }
        }
    }

    void OnCheckedIn(string id)
    {
        CatActor cat = spawner.Spawn(profiles[id], day);
        if (cat == null) return;
        cats[id] = cat;
        if (hidingDirector != null) hidingDirector.Register(cat);

        CatProfile p = cat.Profile;
        Toast?.Invoke($"{p.displayName} ({p.personality}): {p.ownerMessage}");
        CatCheckedIn?.Invoke(cat);
    }

    void OnPickupStarted(string id)
    {
        if (!cats.TryGetValue(id, out CatActor cat) || cat == null) return;
        AudioSystem.Instance?.Play(SfxId.OwnerArrival);
        OwnerArrived?.Invoke(cat, cat.Profile.ownerMessage);
    }

    void OnPickupMissed(string id)
    {
        float comfort = 0f;
        if (cats.TryGetValue(id, out CatActor cat) && cat != null)
        {
            comfort = cat.Needs.Comfort;
            if (hidingDirector != null) hidingDirector.Unregister(cat);
            cat.RemoveFromHotel();
        }
        cats.Remove(id);

        outcomes.Add(new CatOutcome(id, true, comfort, 0, 0));
        Toast?.Invoke("The owner left without their cat.");
        PickupMissed?.Invoke(id);
    }

    void OnHandedOver(CatActor cat, string thanks, float comfort, int coins, int stars)
    {
        string id = cat.Profile.id;
        cats.Remove(id);
        if (hidingDirector != null) hidingDirector.Unregister(cat);
        outcomes.Add(new CatOutcome(id, false, comfort, coins, stars));
        Toast?.Invoke($"{thanks} (+{coins} coins)");
        CatReturned?.Invoke(cat);
    }

    void OnHidingStarted(CatActor cat) => Toast?.Invoke("Cat is hiding!");

    void OnFinished()
    {
        IsRunning = false;
        AudioSystem.Instance?.StopMusic();
        if (hidingDirector != null) hidingDirector.EndDay();

        var result = new DayResult { dayNumber = day.dayNumber, outcomes = new List<CatOutcome>(outcomes) };
        var returned = new List<float>();
        foreach (var o in outcomes)
        {
            if (o.Missed) result.missedCount++;
            else returned.Add(o.Comfort);
        }
        result.stars = RewardCalculator.DayStars(returned, result.missedCount, gameConfig.reward);
        result.coins = RewardCalculator.DayCoins(outcomes, gameConfig.reward);
        result.projectedTotal = coinsBefore + result.coins;
        DayFinished?.Invoke(result);
    }
}
