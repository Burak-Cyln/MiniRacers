using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Finds random spots on the racing road. Used for anything that should appear at a random place.
//  1) pick a random point on the AI racing line (between two waypoints) and shift it sideways,
//  2) snap it onto the NavMesh (NavMesh.SamplePosition) so it is reachable and away from walls,
//  3) keep it only if it is on the road and not too close to things that should be avoided.
public static class TrackSpawner
{
    public static bool RandomRoadPoint(out Vector3 point, float maxSide, float minGap, List<Vector3> avoid)
    {
        point = Vector3.zero;
        RaceManager rm = RaceManager.Instance;
        if (rm == null || rm.Waypoints == null) return false;

        Vector3[] w = rm.Waypoints;
        int n = w.Length;

        for (int attempt = 0; attempt < 40; attempt++)
        {
            int i = Random.Range(0, n);
            Vector3 a = w[i];
            Vector3 b = w[(i + 1) % n];
            Vector3 dir = (b - a).normalized;
            Vector3 side = new Vector3(dir.z, 0f, -dir.x);
            Vector3 p = Vector3.Lerp(a, b, Random.value) + side * Random.Range(-maxSide, maxSide);

            NavMeshHit hit;
            if (!NavMesh.SamplePosition(p, out hit, 1.5f, NavMesh.AllAreas)) continue;
            p = new Vector3(hit.position.x, 0f, hit.position.z);

            if (RoadArea.Instance != null && !RoadArea.Instance.IsOnRoad(p)) continue;

            bool clear = true;
            if (avoid != null)
                foreach (Vector3 q in avoid)
                {
                    Vector3 d = q - p;
                    d.y = 0f;
                    if (d.sqrMagnitude < minGap * minGap) { clear = false; break; }
                }
            if (!clear) continue;

            point = p;
            return true;
        }
        return false;
    }
}
