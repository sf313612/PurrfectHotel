using System;
using UnityEngine;

public class CatMovement : MonoBehaviour
{
    [SerializeField] Transform[] waypoints;
    [SerializeField] float moveSpeed = 1.5f;
    [SerializeField, Min(0f)] float waypointPauseMin = 0.5f;
    [SerializeField, Min(0f)] float waypointPauseMax = 4f;
    [SerializeField, Min(0f)] float waypointOffsetRadius = 0.3f;
    [SerializeField, Min(0.01f)] float accelerationTime = 0.3f;
    [Header("Random floor points")]
    [SerializeField] FloorArea floorArea;
    [SerializeField, Min(0f)] float floorMargin = 0.6f;
    [SerializeField, Min(0f)] float obstacleRadius = 0.7f;
    [SerializeField, Min(1)] int randomPointTries = 12;
    [SerializeField, Range(0f, 1f)] float waypointBias = 0.2f;

    [Header("Zoomies")]
    [SerializeField, Min(1f)] float zoomiesMinInterval = 15f;
    [SerializeField, Min(1f)] float zoomiesMaxInterval = 35f;
    [SerializeField, Range(0f, 1f)] float zoomiesChance = 0.55f;
    [SerializeField, Min(0.1f)] float zoomiesMinDuration = 1f;
    [SerializeField, Min(0.1f)] float zoomiesMaxDuration = 2f;
    [SerializeField, Min(1f)] float zoomiesSpeedMultiplier = 2f;
    [SerializeField, Min(0f)] float zoomiesEnergyCost = 8f;
    [SerializeField, Range(0f, 1f)] float zoomiesMinEnergyRatio = 0.4f;

    public float SpeedMultiplier { get; set; } = 1f;
    public bool IsZooming => zoomiesRemaining > 0f;
    public Vector2 WalkingStep { get; private set; }

    int currentIndex;
    int previousIndex = -1;
    Vector2 destination;
    bool hasDestination;
    float moveTime;
    float pauseTimer;
    float zoomiesTimer;
    float zoomiesRemaining;

    Transform[] route;
    int routeIndex;
    Action onRouteArrived;
    CatActor actor;
    CatNeeds needs;

    void Start()
    {
        actor = GetComponent<CatActor>();
        needs = GetComponent<CatNeeds>();
        ScheduleNextZoomies();
    }

    void OnDisable()
    {
        WalkingStep = Vector2.zero;
        if (!Application.isPlaying) return;
        zoomiesRemaining = 0f;
        moveTime = 0f;
        ScheduleNextZoomies();
    }

    public void SetWaypoints(Transform[] points)
    {
        waypoints = points;
        currentIndex = 0;
        previousIndex = -1;
        hasDestination = false;
    }

    public void SetFloorArea(FloorArea area)
    {
        floorArea = area;
        hasDestination = false;
    }
    public void SetStartIndex(int index)
    {
        if (waypoints == null || waypoints.Length == 0) return;
        currentIndex = ((index % waypoints.Length) + waypoints.Length) % waypoints.Length;
        previousIndex = -1;
        hasDestination = false;
    }

    // Pauses the waypoint loop and walks the given points, then calls onArrived.
    public void FollowRoute(Transform[] points, Action onArrived)
    {
        zoomiesRemaining = 0f;
        moveTime = 0f;
        ScheduleNextZoomies();
        routeIndex = 0;
        if (points == null || points.Length == 0)
        {
            route = null;
            onRouteArrived = null;
            onArrived?.Invoke();
            return;
        }

        route = points;
        onRouteArrived = onArrived;
    }

    void Update()
    {
        WalkingStep = Vector2.zero;
        if (route != null && routeIndex < route.Length)
        {
            UpdateRoute();
            return;
        }

        if (waypoints == null || waypoints.Length == 0) return;

        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.deltaTime;
            return;
        }

        UpdateZoomies(Time.deltaTime);

        if (!hasDestination)
        {
            SetDestination();
            if (!hasDestination)
            {
                pauseTimer = 0.5f;   // nothing found, try again shortly
                return;
            }
        }

        float maxSpeed = moveSpeed * SpeedMultiplier * (IsZooming ? zoomiesSpeedMultiplier : 1f);
        moveTime += Time.deltaTime;
        float distance = Vector2.Distance(transform.position, destination);
        // Ramp up after a pause, ease out when close to the destination.
        float ramp = Mathf.Min(Mathf.Clamp01(moveTime / accelerationTime),
            Mathf.Clamp01(distance / Mathf.Max(0.01f, maxSpeed * accelerationTime)));
        StepTowards(destination, maxSpeed * ramp * Time.deltaTime);

        if (distance < 0.05f)
        {
            transform.position = destination;
            PickNextWaypoint();
            moveTime = 0f;
            pauseTimer = UnityEngine.Random.Range(
                Mathf.Min(waypointPauseMin, waypointPauseMax), Mathf.Max(waypointPauseMin, waypointPauseMax));
        }
    }

    bool HasFloor => floorArea != null && floorArea.IsValid;
    void SetDestination()
    {
        bool hasWaypoints = waypoints != null && waypoints.Length > 0;
        if (HasFloor && !(hasWaypoints && UnityEngine.Random.value < waypointBias) &&
            TryPickFloorPoint(out destination))
        {
            hasDestination = true;
            return;
        }
        if (!hasWaypoints) return;
        destination = (Vector2)waypoints[currentIndex].position + UnityEngine.Random.insideUnitCircle * waypointOffsetRadius;
        hasDestination = true;
    }

    // Random point on the floor, away from the edge and obstacles. Prefers a clear straight line.
    bool TryPickFloorPoint(out Vector2 point)
    {
        Bounds bounds = floorArea.GetBounds();
        Vector2 from = transform.position;
        bool found = false;
        point = Vector2.zero;
        for (int i = 0; i < randomPointTries; i++)
        {
            var candidate = new Vector2(
                UnityEngine.Random.Range(bounds.min.x, bounds.max.x),
                UnityEngine.Random.Range(bounds.min.y, bounds.max.y));
            if (!floorArea.Contains(candidate, floorMargin) ||
                floorArea.IsBlocked(candidate, obstacleRadius)) continue;
            if (!found)
            {
                point = candidate;   // fallback if every line is blocked
                found = true;
            }
            if (!floorArea.IsLineBlocked(from, candidate, obstacleRadius))
            {
                point = candidate;
                return true;
            }
        }
        return found;
    }
    // Random next waypoint: not the current one, and not the previous one when 3+ exist.
    void PickNextWaypoint()
    {
        hasDestination = false;
        if (waypoints == null) return;
        int count = waypoints.Length;
        if (count < 2) return;
        int next;
        do next = UnityEngine.Random.Range(0, count);
        while (next == currentIndex || (count > 2 && next == previousIndex));
        previousIndex = currentIndex;
        currentIndex = next;
    }

    void UpdateZoomies(float dt)
    {
        if (actor == null || actor.State != CatState.Roaming || needs == null ||
            !needs.IsActive(NeedType.Energy))
        {
            zoomiesRemaining = 0f;
            return;
        }

        if (zoomiesRemaining > 0f)
        {
            zoomiesRemaining = Mathf.Max(0f, zoomiesRemaining - dt);
            return;
        }

        zoomiesTimer -= dt;
        if (zoomiesTimer > 0f) return;
        ScheduleNextZoomies();

        if (zoomiesChance <= 0f || UnityEngine.Random.value > zoomiesChance) return;

        float energyCost = Mathf.Max(0f, zoomiesEnergyCost);
        float minimumEnergy = Mathf.Max(energyCost, needs.MaxEnergy * zoomiesMinEnergyRatio);
        if (needs.Energy < minimumEnergy) return;

        needs.AddNeed(NeedType.Energy, -energyCost);
        zoomiesRemaining = UnityEngine.Random.Range(
            Mathf.Min(zoomiesMinDuration, zoomiesMaxDuration),
            Mathf.Max(zoomiesMinDuration, zoomiesMaxDuration));
    }

    void ScheduleNextZoomies()
    {
        zoomiesTimer = UnityEngine.Random.Range(
            Mathf.Min(zoomiesMinInterval, zoomiesMaxInterval),
            Mathf.Max(zoomiesMinInterval, zoomiesMaxInterval));
    }

    void UpdateRoute()
    {
        Transform target = route[routeIndex];
        StepTowards(target.position, moveSpeed * SpeedMultiplier * Time.deltaTime);

        if (Vector2.Distance(transform.position, target.position) >= 0.05f) return;

        routeIndex++;
        if (routeIndex < route.Length) return;

        Action done = onRouteArrived;
        route = null;
        onRouteArrived = null;
        done?.Invoke();
    }

    void StepTowards(Vector2 target, float maxDistance)
    {
        Vector3 current = transform.position;
        Vector2 next = Vector2.MoveTowards(current, target, maxDistance);
        WalkingStep = next - (Vector2)current;
        transform.position = new Vector3(next.x, next.y, current.z);
    }
}
