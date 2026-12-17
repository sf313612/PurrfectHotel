using UnityEngine;

// Creates day cats at the reception. DayController calls Spawn on check-in.
public class CatSpawner : MonoBehaviour
{
    [SerializeField] CatActor catPrefab;
    [SerializeField] Transform spawnPoint;
    [SerializeField] PersonalityProfile[] personalities;
    [SerializeField] Transform[] waypoints;
    [SerializeField] FloorArea floorArea;

    int spawnCount;

    public CatActor Spawn(CatProfile profile, DayConfig day)
    {
        if (catPrefab == null || profile == null || day == null)
        {
            Debug.LogError("CatSpawner: missing cat prefab, profile or day config.", this);
            return null;
        }

        Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
        CatActor cat = Instantiate(catPrefab, pos, Quaternion.identity);
        cat.name = profile.displayName;
        cat.Init(profile);
        CatStatusView statusView = cat.GetComponent<CatStatusView>();
        if (statusView != null) statusView.SetName(profile.displayName);

        PersonalityProfile personality = FindPersonality(profile.personality);
        float[] personalityMult = personality != null ? personality.needMultipliers : null;
        cat.Needs.Configure(day.activeNeeds, personalityMult, day.decayMultipliers);

        cat.Needs.SetStartRatios(profile.startHunger, profile.startEnergy, profile.startAffection);

        if (waypoints != null && waypoints.Length > 0) cat.Movement.SetWaypoints(waypoints);
        if (floorArea != null) cat.Movement.SetFloorArea(floorArea);
        // Different start waypoints so several cats do not walk in lockstep.
        cat.Movement.SetStartIndex(spawnCount++);
        if (personality != null) cat.Movement.SpeedMultiplier = personality.speedMultiplier;

        // Only the cat's own sprite; child renderers are the status icons.
        var animation = cat.GetComponent<CatAnimationController>();
        var body = animation != null && animation.VisualRenderer != null
            ? animation.VisualRenderer
            : cat.GetComponentInChildren<SpriteRenderer>();
        if (body != null) body.color = profile.tint;

        return cat;
    }

    public PersonalityProfile FindPersonality(Personality p)
    {
        if (personalities == null) return null;
        foreach (var item in personalities)
            if (item != null && item.personality == p) return item;
        Debug.LogWarning($"CatSpawner: no PersonalityProfile for {p}.", this);
        return null;
    }
}
