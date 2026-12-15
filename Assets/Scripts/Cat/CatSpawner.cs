using UnityEngine;

// Creates day cats at the reception. DayController calls Spawn on check-in.
public class CatSpawner : MonoBehaviour
{
    [SerializeField] CatActor catPrefab;
    [SerializeField] Transform spawnPoint;
    [SerializeField] PersonalityProfile[] personalities;
    [SerializeField] Transform[] waypoints;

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

        PersonalityProfile personality = FindPersonality(profile.personality);
        float[] personalityMult = personality != null ? personality.needMultipliers : null;
        cat.Needs.Configure(day.activeNeeds, personalityMult, day.decayMultipliers);

        cat.Needs.SetStartRatios(profile.startHunger, profile.startEnergy, profile.startAffection);

        if (waypoints != null && waypoints.Length > 0) cat.Movement.SetWaypoints(waypoints);
        // Different start waypoints so several cats do not walk in lockstep.
        cat.Movement.SetStartIndex(spawnCount++);
        if (personality != null) cat.Movement.SpeedMultiplier = personality.speedMultiplier;

        // Only the cat's own sprite; child renderers are the status icons.
        var body = cat.GetComponent<SpriteRenderer>();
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
