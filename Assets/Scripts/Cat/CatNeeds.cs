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

    [Header("Affection")]
    [SerializeField] float maxAffection = 100f;
    [SerializeField] float initialAffection = 70f;
    [SerializeField] float affectionDecayRate = 0.35f;

    public float Hunger { get; private set; }
    public float Energy { get; private set; }
    public float Affection { get; private set; }

    public float MaxHunger => maxHunger;
    public float MaxEnergy => maxEnergy;
    public float MaxAffection => maxAffection;

    public bool IsBeingFed { get; set; }
    public bool IsResting { get; set; }
    public bool IsPlaying { get; set; }

    void Start()
    {
        Hunger = Mathf.Clamp(initialHunger, 0f, maxHunger);
        Energy = Mathf.Clamp(initialEnergy, 0f, maxEnergy);
        Affection = Mathf.Clamp(initialAffection, 0f, maxAffection);
    }

    void Update()
    {
        if (!IsBeingFed)
            Hunger = Mathf.Max(0f, Hunger - hungerDecayRate * Time.deltaTime);

        if (!IsResting)
            Energy = Mathf.Max(0f, Energy - energyDecayRate * Time.deltaTime);

        if (!IsPlaying)
            Affection = Mathf.Max(0f, Affection - affectionDecayRate * Time.deltaTime);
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