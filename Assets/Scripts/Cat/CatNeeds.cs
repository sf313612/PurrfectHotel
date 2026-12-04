using UnityEngine;

public class CatNeeds : MonoBehaviour
{
    [SerializeField] float maxHunger      = 100f;
    [SerializeField] float initialHunger  = 60f;
    [SerializeField] float hungerDecayRate = 0.4f;  // units per second
    [SerializeField] float feedAmount     = 50f;    // used by instant Feed()

    public float Hunger     { get; private set; }
    public float MaxHunger  => maxHunger;
    public bool  IsBeingFed { get; set; }           // set by FoodStation; pauses decay

    void Start()
    {
        Hunger = Mathf.Clamp(initialHunger, 0f, maxHunger);
    }

    void Update()
    {
        if (!IsBeingFed)
            Hunger = Mathf.Max(0f, Hunger - hungerDecayRate * Time.deltaTime);
    }

    // Instant top-up (kept for compatibility / future use)
    public void Feed()
    {
        Hunger = Mathf.Min(maxHunger, Hunger + feedAmount);
    }

    // Gradual increment called every frame by FoodStation
    public void AddHunger(float delta)
    {
        Hunger = Mathf.Clamp(Hunger + delta, 0f, maxHunger);
    }
}
