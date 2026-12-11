using UnityEngine;

public class RoadArea : MonoBehaviour
{
    public static RoadArea Instance { get; private set; }
    public Vector2[] outer;
    public Vector2[] inner;

    void Awake()
    {
        Instance = this;
    }

    public bool IsOnRoad(Vector3 position)
    {
        Vector2 p = new Vector2(position.x, position.z);
        return Inside(outer, p) && !Inside(inner, p);
    }

    static bool Inside(Vector2[] poly, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            bool crosses = (poly[i].y > p.y) != (poly[j].y > p.y);
            if (crosses && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
        }
        return inside;
    }
}