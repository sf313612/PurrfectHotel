using System;
using UnityEngine;

public class CatMovement : MonoBehaviour
{
    [SerializeField] Transform[] waypoints;
    [SerializeField] float moveSpeed = 1.5f;
    [SerializeField] float waypointPauseTime = 1.5f;

    public float SpeedMultiplier { get; set; } = 1f;

    int currentIndex;
    float pauseTimer;

    Transform[] route;
    int routeIndex;
    Action onRouteArrived;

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

        Transform target = waypoints[currentIndex];
        transform.position = Vector2.MoveTowards(
            transform.position, target.position, moveSpeed * SpeedMultiplier * Time.deltaTime);

        if (Vector2.Distance(transform.position, target.position) < 0.05f)
        {
            currentIndex = (currentIndex + 1) % waypoints.Length;
            pauseTimer = waypointPauseTime;
        }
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
