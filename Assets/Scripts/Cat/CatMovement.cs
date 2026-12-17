using System;
using UnityEngine;

public class CatMovement : MonoBehaviour
{
    [SerializeField] Transform[] waypoints;
    [SerializeField] float moveSpeed = 1.5f;
    [SerializeField] float waypointPauseTime = 1.5f;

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

    int currentIndex;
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
        if (!Application.isPlaying) return;
        zoomiesRemaining = 0f;
        ScheduleNextZoomies();
    }

    public void SetWaypoints(Transform[] points)
    {
        waypoints = points;
        currentIndex = 0;
    }

    public void SetStartIndex(int index)
    {
        if (waypoints == null || waypoints.Length == 0) return;
        currentIndex = ((index % waypoints.Length) + waypoints.Length) % waypoints.Length;
    }

    // Pauses the waypoint loop and walks the given points, then calls onArrived.
    public void FollowRoute(Transform[] points, Action onArrived)
    {
        zoomiesRemaining = 0f;
        ScheduleNextZoomies();
        if (points == null || points.Length == 0)
        {
            onArrived?.Invoke();
            return;
        }

        route = points;
        routeIndex = 0;
        onRouteArrived = onArrived;
    }

    void Update()
    {
        if (route != null)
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

        Transform target = waypoints[currentIndex];
        transform.position = Vector2.MoveTowards(
            transform.position, target.position, moveSpeed * SpeedMultiplier *
            (IsZooming ? zoomiesSpeedMultiplier : 1f) * Time.deltaTime);

        if (Vector2.Distance(transform.position, target.position) < 0.05f)
        {
            currentIndex = (currentIndex + 1) % waypoints.Length;
            pauseTimer = waypointPauseTime;
        }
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
        transform.position = Vector2.MoveTowards(
            transform.position, target.position, moveSpeed * SpeedMultiplier * Time.deltaTime);

        if (Vector2.Distance(transform.position, target.position) >= 0.05f) return;

        routeIndex++;
        if (routeIndex < route.Length) return;

        Action done = onRouteArrived;
        route = null;
        onRouteArrived = null;
        done?.Invoke();
    }
}
