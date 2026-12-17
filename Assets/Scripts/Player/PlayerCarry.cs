using UnityEngine;
using UnityEngine.InputSystem;

// Handles picking up cats, depositing them at stations, and dropping them.
// Add this alongside PlayerController on the Player GameObject.
[RequireComponent(typeof(PlayerController))]
public class PlayerCarry : MonoBehaviour
{
    [SerializeField] float pickupRadius  = 1.3f;
    [SerializeField] float stationRadius = 1.8f;
    [SerializeField] Vector2 carryOffset = new Vector2(0f, 0.75f);
    [SerializeField] LayerMask catLayer;

    public CatNeeds CarriedCat { get; private set; }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !kb.eKey.wasPressedThisFrame) return;

        if (CarriedCat == null)
            TryPickup();
        else
            TryUseStationOrDrop();
    }

    void LateUpdate()
    {
        if (CarriedCat != null)
            CarriedCat.transform.position = (Vector2)transform.position + carryOffset;
    }

    void TryPickup()
    {
        // Try to pick up a free cat
        var hit = Physics2D.OverlapCircle(transform.position, pickupRadius, catLayer);
        if (hit != null)
        {
            var cat      = hit.GetComponent<CatNeeds>();
            var movement = cat?.GetComponent<CatMovement>();
            if (cat != null && (movement == null || movement.enabled))
            {
                CarriedCat = cat;
                if (movement != null) movement.enabled = false;
                return;
            }
        }

        // No free cat — try to release a cat from a nearby processing station (E = early release)
        var hits = Physics2D.OverlapCircleAll(transform.position, stationRadius);
        foreach (var sh in hits)
        {
            if (sh.gameObject == gameObject) continue;
            var station = sh.GetComponent<Station>();
            if (station != null && station.IsProcessing)
            {
                station.ReleaseEarly();
                return;
            }
        }
    }

    void TryUseStationOrDrop()
    {
        // Check all nearby colliders for a Station component
        var hits = Physics2D.OverlapCircleAll(transform.position, stationRadius);
        Station closestStation = null;
        float closestDistance = float.PositiveInfinity;
        foreach (var hit in hits)
        {
            if (hit.gameObject == gameObject) continue;
            var station = hit.GetComponent<Station>();
            if (station == null || !station.CanAccept(CarriedCat)) continue;

            float distance = ((Vector2)(station.transform.position - transform.position)).sqrMagnitude;
            if (distance >= closestDistance) continue;
            closestStation = station;
            closestDistance = distance;
        }

        if (closestStation != null)
        {
            var cat = CarriedCat;
            CarriedCat = null;
            cat.transform.position = closestStation.transform.position;
            closestStation.StartInteraction(cat);
            return;
        }

        // No usable station nearby — drop cat safely
        ReleaseCatAt((Vector2)transform.position + Vector2.down * 0.9f);
    }

    // Exposed so Station can call it if needed in future mechanics.
    public void ReleaseCatAt(Vector3 position)
    {
        if (CarriedCat == null) return;
        CarriedCat.transform.position = position;
        CarriedCat.GetComponent<CatMovement>().enabled = true;
        CarriedCat = null;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, pickupRadius);
        Gizmos.color = new Color(1f, 1f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, stationRadius);
    }
}
