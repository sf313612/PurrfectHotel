using UnityEngine;

public class CatMovement : MonoBehaviour
{
    [SerializeField] Transform[] waypoints;
    [SerializeField] float moveSpeed = 1.5f;
    [SerializeField] float waypointPauseTime = 1.5f;

    int currentIndex;
    float pauseTimer;

    void Update()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.deltaTime;
            return;
        }

        Transform target = waypoints[currentIndex];
        transform.position = Vector2.MoveTowards(
            transform.position, target.position, moveSpeed * Time.deltaTime);

        if (Vector2.Distance(transform.position, target.position) < 0.05f)
        {
            currentIndex = (currentIndex + 1) % waypoints.Length;
            pauseTimer = waypointPauseTime;
        }
    }
}
