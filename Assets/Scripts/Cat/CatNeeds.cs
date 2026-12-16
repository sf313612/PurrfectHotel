using System;
using System.Collections.Generic;
using UnityEngine;

public enum NeedType { Hunger, Energy, Affection }

public class CatNeeds : MonoBehaviour
{
    [Header("Hunger")]
    [SerializeField] float maxHunger = 100f;
    [SerializeField] float initialHunger = 60f;
    [SerializeField] float hungerDecayRate = 0.4f;
    [SerializeField] float feedAmount = 50f;

    [Header("Energy")]
    [SerializeField] float maxEnergy = 100f;
    [SerializeField] float initialEnergy = 75f;
    [SerializeField] float energyDecayRate = 0.3f;
    [SerializeField, Min(1f)] float criticalHungerEnergyDecayMultiplier = 1.4f;

    [Header("Affection")]
    [SerializeField] float maxAffection = 100f;
    [SerializeField] float initialAffection = 70f;
    [SerializeField] float affectionDecayRate = 0.35f;

    [Header("Categories")]
    [SerializeField] float criticalThreshold = 0.25f;
    [SerializeField] float satisfiedThreshold = 0.6f;

    NeedMask activeNeeds = NeedMask.All;
    readonly float[] personalityMult = { 1f, 1f, 1f };
    readonly float[] dayMult = { 1f, 1f, 1f };
    NeedMonitor monitor;
    readonly List<float> ratios = new List<float>(3);

    public NeedMask ActiveNeeds => activeNeeds;
    public bool IsActive(NeedType type) => (activeNeeds & ToMask(type)) != 0;

    public float Comfort
    {
        get
        {
            ratios.Clear();
            for (int i = 0; i < 3; i++)
                if (IsActive((NeedType)i)) ratios.Add(GetNeedRatio((NeedType)i));
            return NeedMath.Comfort(ratios);
        }
    }

    public event Action<NeedType, NeedCategory, NeedCategory> CategoryChanged;
    public event Action<NeedType> BecameCritical;

    public float Hunger { get; private set; }
    public float Energy { get; private set; }
    public float Affection { get; private set; }

    public float MaxHunger => maxHunger;
    public float MaxEnergy => maxEnergy;
    public float MaxAffection => maxAffection;

    public bool IsBeingFed { get; set; }
    public bool IsResting { get; set; }
    public bool IsPlaying { get; set; }

    static NeedMask ToMask(NeedType type) => (NeedMask)(1 << (int)type);

    // Can be called before Start. Null multiplier arrays mean 1 for every need (index = NeedType).
    public void Configure(NeedMask active, float[] personalityMult, float[] dayMult)
    {
        activeNeeds = active;
        for (int i = 0; i < 3; i++)
        {
            this.personalityMult[i] = personalityMult != null && i < personalityMult.Length ? personalityMult[i] : 1f;
            this.dayMult[i] = dayMult != null && i < dayMult.Length ? dayMult[i] : 1f;
        }
    }

    // Sets the starting values as 0..1 ratios. Call before Start (right after Instantiate).
    public void SetStartRatios(float hunger, float energy, float affection)
    {
        initialHunger = Mathf.Clamp01(hunger) * maxHunger;
        initialEnergy = Mathf.Clamp01(energy) * maxEnergy;
        initialAffection = Mathf.Clamp01(affection) * maxAffection;
    }

    void Start()
    {
        monitor = new NeedMonitor(criticalThreshold, satisfiedThreshold);
        Hunger = Mathf.Clamp(initialHunger, 0f, maxHunger);
        Energy = Mathf.Clamp(initialEnergy, 0f, maxEnergy);
        Affection = Mathf.Clamp(initialAffection, 0f, maxAffection);
    }

    void Update()
    {
        if (!IsBeingFed && IsActive(NeedType.Hunger))
            Hunger = NeedMath.StepDecay(Hunger, Rate(NeedType.Hunger, hungerDecayRate), Time.deltaTime);

        if (!IsResting && IsActive(NeedType.Energy))
        {
            float energyRate = Rate(NeedType.Energy, energyDecayRate);
            if (IsActive(NeedType.Hunger) && GetNeedRatio(NeedType.Hunger) < criticalThreshold)
                energyRate *= criticalHungerEnergyDecayMultiplier;
            Energy = NeedMath.StepDecay(Energy, energyRate, Time.deltaTime);
        }

        if (!IsPlaying && IsActive(NeedType.Affection))
            Affection = NeedMath.StepDecay(Affection, Rate(NeedType.Affection, affectionDecayRate), Time.deltaTime);

        CheckCategories();
    }

    float Rate(NeedType type, float baseRate) =>
        NeedMath.EffectiveDecayRate(baseRate, personalityMult[(int)type], dayMult[(int)type]);

    void CheckCategories()
    {
        if (monitor == null) return;
        for (int i = 0; i < 3; i++)
        {
            var type = (NeedType)i;
            if (!IsActive(type)) continue;
            var change = monitor.Update((NeedKind)i, GetNeedRatio(type));
            if (change == null) continue;
            CategoryChanged?.Invoke(type, change.Value.Old, change.Value.New);
            if (change.Value.BecameCritical)
            {
                AudioSystem.Instance?.PlayAt(SfxId.NeedWarning, transform.position);
                BecameCritical?.Invoke(type);
            }
        }
    }

    public void Feed() => AddNeed(NeedType.Hunger, feedAmount);
    public void AddHunger(float delta) => AddNeed(NeedType.Hunger, delta);

    public event System.Action<NeedType> NeedFilled;

    public void AddNeed(NeedType type, float delta)
    {
        switch (type)
        {
            case NeedType.Hunger:
                Hunger = Mathf.Clamp(Hunger + delta, 0f, maxHunger);
                break;
            case NeedType.Energy:
                Energy = Mathf.Clamp(Energy + delta, 0f, maxEnergy);
                break;
            case NeedType.Affection:
                Affection = Mathf.Clamp(Affection + delta, 0f, maxAffection);
                break;
        }
        CheckCategories();
        if (delta > 0 && GetNeedRatio(type) >= 1f) NeedFilled?.Invoke(type);
    }

    public float StartRatio(NeedType type) => Mathf.Clamp01(type switch
    {
        NeedType.Hunger => initialHunger / maxHunger,
        NeedType.Energy => initialEnergy / maxEnergy,
        NeedType.Affection => initialAffection / maxAffection,
        _ => 0f
    });

    public float GetNeedRatio(NeedType type) => type switch
    {
        NeedType.Hunger => Hunger / maxHunger,
        NeedType.Energy => Energy / maxEnergy,
        NeedType.Affection => Affection / maxAffection,
        _ => 1f
    };

    public void SetProcessing(NeedType type, bool active)
    {
        switch (type)
        {
            case NeedType.Hunger: IsBeingFed = active; break;
            case NeedType.Energy: IsResting = active; break;
            case NeedType.Affection: IsPlaying = active; break;
        }
    }
}