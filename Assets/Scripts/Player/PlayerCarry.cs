using UnityEngine;
using UnityEngine.InputSystem;

// Handles picking up cats, depositing them at stations, and dropping them.
// Add this alongside PlayerController on the Player GameObject.
[RequireComponent(typeof(PlayerController))]
public class PlayerCarry : MonoBehaviour
{
    [SerializeField] float pickupRadius  = 1.3f;
    [SerializeField] float stationRadius = 1.8f;
    [SerializeField, Tooltip("Offset of the carried cat's visible center from the player's sprite center.")]
    Vector2 carryOffset = new Vector2(0f, -0.1f);
    [SerializeField] LayerMask catLayer;

    public CatNeeds CarriedCat { get; private set; }

    SpriteRenderer playerRenderer;
    SpriteRenderer carriedRenderer;
    Collider2D carriedCollider;
    bool carriedColliderWasEnabled;

    void Awake()
    {
        playerRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (GameClock.IsPaused) return;

        var kb = Keyboard.current;
        if (kb == null || !kb.eKey.wasPressedThisFrame) return;

        if (CarriedCat == null)
            TryPickup();
        else
            TryUseStationOrDrop();
    }

    void LateUpdate()
    {
        if (CarriedCat == null) return;

        Vector3 target = (Vector2)transform.position + carryOffset;
        if (playerRenderer != null && carriedRenderer != null)
        {
            Vector3 visualOffset = carriedRenderer.bounds.center - CarriedCat.transform.position;
            target = playerRenderer.bounds.center + (Vector3)carryOffset - visualOffset;
        }

        CarriedCat.transform.position = target;
    }

    public bool IsInRange(Collider2D col) =>
        col != null && Vector2.Distance(transform.position, col.ClosestPoint(transform.position)) <= stationRadius;

    // Order: free cat, then IInteractable, then release of a processing station.
    void TryPickup()
    {
        var hit = Physics2D.OverlapCircle(transform.position, pickupRadius, catLayer);
        if (hit != null)
        {
            var cat      = hit.GetComponent<CatNeeds>();
            var actor    = cat != null ? cat.GetComponent<CatActor>() : null;
            var movement = cat != null ? cat.GetComponent<CatMovement>() : null;
            bool free = actor != null ? actor.CanBeCarried : (movement == null || movement.enabled);
            if (cat != null && free)
            {
                CarriedCat = cat;
                var animation = cat.GetComponent<CatAnimationController>();
                carriedRenderer = animation != null && animation.VisualRenderer != null
                    ? animation.VisualRenderer
                    : cat.GetComponentInChildren<SpriteRenderer>();
                carriedCollider = cat.GetComponent<Collider2D>();
                if (carriedCollider != null)
                {
                    carriedColliderWasEnabled = carriedCollider.enabled;
                    carriedCollider.enabled = false;
                }
                AudioSystem.Instance?.Play(SfxId.PickedUp);
                if (actor != null) actor.SetCarried(true);
                else if (movement != null) movement.enabled = false;
                return;
            }
        }

        if (TryInteract()) return;
        TryRelease();
    }

    public bool TryInteract()
    {
        foreach (var h in Physics2D.OverlapCircleAll(transform.position, stationRadius))
        {
            if (h.gameObject == gameObject) continue;
            var interactable = h.GetComponent<IInteractable>();
            if (interactable == null || !interactable.CanInteract(this)) continue;
            interactable.Interact(this);
            return true;
        }
        return false;
    }

    // E = early release of a cat at a nearby processing station.
    public bool TryRelease()
    {
        foreach (var h in Physics2D.OverlapCircleAll(transform.position, stationRadius))
        {
            if (h.gameObject == gameObject) continue;
            var station = h.GetComponent<Station>();
            if (station != null && station.IsProcessing)
            {
                station.ReleaseEarly();
                return true;
            }
        }
        return false;
    }

    // Hands the carried cat to a nearby station that accepts it.
    public bool TryUseStation()
    {
        if (CarriedCat == null) return false;

        Station closestStation = null;
        float closestDistance = float.PositiveInfinity;
        foreach (var h in Physics2D.OverlapCircleAll(transform.position, stationRadius))
        {
            if (h.gameObject == gameObject) continue;
            var station = h.GetComponent<Station>();
            if (station == null || !station.CanAccept(CarriedCat)) continue;

            float distance = ((Vector2)(station.transform.position - transform.position)).sqrMagnitude;
            if (distance >= closestDistance) continue;
            closestStation = station;
            closestDistance = distance;
        }

        if (closestStation == null) return false;

        var cat = CarriedCat;
        CarriedCat = null;
        carriedRenderer = null;
        cat.transform.position = closestStation.transform.position;
        RestoreCarriedCollider();
        closestStation.StartInteraction(cat);
        return true;
    }

    void TryUseStationOrDrop()
    {
        if (TryUseStation()) return;
        ReleaseCatAt((Vector2)transform.position + Vector2.down * 1.2f);
    }

    // Exposed so Station can call it if needed in future mechanics.
    public void ReleaseCatAt(Vector3 position)
    {
        if (CarriedCat == null) return;
        CarriedCat.transform.position = position;
        AudioSystem.Instance?.Play(SfxId.Placed);
        var actor = CarriedCat.GetComponent<CatActor>();
        if (actor != null) actor.SetCarried(false);
        else CarriedCat.GetComponent<CatMovement>().enabled = true;
        RestoreCarriedCollider();
        CarriedCat = null;
        carriedRenderer = null;
    }

    void RestoreCarriedCollider()
    {
        if (carriedCollider != null)
            carriedCollider.enabled = carriedColliderWasEnabled;
        carriedCollider = null;
        carriedColliderWasEnabled = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, pickupRadius);
        Gizmos.color = new Color(1f, 1f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, stationRadius);
    }
}
