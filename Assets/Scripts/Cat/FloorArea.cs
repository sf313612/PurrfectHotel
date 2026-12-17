using UnityEngine;
// The walkable floor for roaming cats. Reads the RoomBoundary EdgeCollider2D as plain data
// (cats move by transform and ignore physics) and keeps a list of obstacle colliders.
public class FloorArea : MonoBehaviour
{
    [SerializeField] EdgeCollider2D boundary;
    [SerializeField] Collider2D[] obstacles;
    Vector2[] polygon;
    public bool IsValid => Polygon.Length >= 3;
    // Floor outline in world space, closed (last point equals the first).
    public Vector2[] Polygon
    {
        get
        {
            if (polygon == null) Refresh();
            return polygon;
        }
    }
    void OnValidate()
    {
        polygon = null;   // rebuilt on next use after the collider points change
    }
    void Refresh()
    {
        if (boundary == null || boundary.points.Length == 0)
        {
            polygon = new Vector2[0];
            return;
        }
        Vector2[] local = boundary.points;
        bool closed = local[0] == local[local.Length - 1];
        polygon = new Vector2[closed ? local.Length : local.Length + 1];
        for (int i = 0; i < local.Length; i++)
            polygon[i] = boundary.transform.TransformPoint(local[i]);
        if (!closed) polygon[polygon.Length - 1] = polygon[0];
    }
    public Bounds GetBounds()
    {
        Vector2[] poly = Polygon;
        var bounds = new Bounds(poly[0], Vector3.zero);
        foreach (Vector2 p in poly) bounds.Encapsulate(p);
        return bounds;
    }
    // True when the point is inside the floor and at least margin away from its edge.
    public bool Contains(Vector2 worldPoint, float margin)
    {
        Vector2[] poly = Polygon;
        if (poly.Length < 3) return false;
        bool inside = false;
        float minSqr = float.MaxValue;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            Vector2 a = poly[i];
            Vector2 b = poly[j];
            if ((a.y > worldPoint.y) != (b.y > worldPoint.y) &&
                worldPoint.x < (b.x - a.x) * (worldPoint.y - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
            Vector2 edge = b - a;
            float len = edge.sqrMagnitude;
            float t = len > 0f ? Mathf.Clamp01(Vector2.Dot(worldPoint - a, edge) / len) : 0f;
            minSqr = Mathf.Min(minSqr, (worldPoint - (a + edge * t)).sqrMagnitude);
        }
        return inside && minSqr >= margin * margin;
    }
    // True when an obstacle collider is within radius of the point.
    public bool IsBlocked(Vector2 worldPoint, float radius)
    {
        if (obstacles == null) return false;
        foreach (Collider2D col in obstacles)
        {
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;
            if (((Vector2)col.ClosestPoint(worldPoint) - worldPoint).sqrMagnitude <= radius * radius)
                return true;
        }
        return false;
    }
    // True when the straight line from a to b passes within radius of an obstacle.
    public bool IsLineBlocked(Vector2 a, Vector2 b, float radius)
    {
        int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / Mathf.Max(0.1f, radius * 0.5f)));
        for (int i = 1; i < steps; i++)
            if (IsBlocked(Vector2.Lerp(a, b, i / (float)steps), radius)) return true;
        return false;
    }
}
