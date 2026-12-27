using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Three cones dropped behind a car. Solid, and a NavMesh Obstacle (carve) so AI drivers go around.
public class ConeBarrier : MonoBehaviour
{
    private float life;
    private float born;
    private bool there = true;

    static readonly List<ConeBarrier> all = new List<ConeBarrier>();
    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    // Rewind: cones dropped after that moment never existed, the others get their time back
    public static void GoBack(float moment, float seconds)
    {
        for (int i = all.Count - 1; i >= 0; i--)
        {
            if (all[i].born > moment) Destroy(all[i].gameObject);
            else all[i].born += seconds;
        }
    }

    public static ConeBarrier Spawn(Vector3 position, Quaternion rotation, Sprite image, float life)
    {
        GameObject go = new GameObject("ConeBarrier");
        go.transform.position = new Vector3(position.x, 0f, position.z);
        go.transform.rotation = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);

        for (int i = -1; i <= 1; i++)
        {
            GameObject cone = new GameObject("Cone");
            cone.transform.SetParent(go.transform, false);
            cone.transform.localPosition = new Vector3(i * 1.3f, 0f, 0f);

            CapsuleCollider col = cone.AddComponent<CapsuleCollider>();
            col.radius = 0.4f;
            col.height = 2f;
            col.center = Vector3.up;

            GameObject visual = new GameObject("Sprite");
            visual.transform.SetParent(cone.transform, false);
            visual.transform.localPosition = Vector3.up * 0.1f;
            visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = image != null ? image : PowerManager.CircleSprite(new Color(1f, 0.5f, 0.05f, 1f));
            visual.transform.localScale = Vector3.one * (1f / sr.sprite.bounds.size.x);
        }

        NavMeshObstacle obstacle = go.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.size = new Vector3(3.4f, 2f, 1f);
        obstacle.center = Vector3.up;
        obstacle.carving = true;

        ConeBarrier barrier = go.AddComponent<ConeBarrier>();
        barrier.life = life;
        barrier.born = Time.time;
        return barrier;
    }

    void Update()
    {
        // Old cones are only hidden at first: a rewind may bring them back
        float age = RewindManager.Clock - born;
        if (age > life + RewindManager.Seconds + 1f) { Destroy(gameObject); return; }
        bool now = age >= 0f && age <= life;
        if (now == there) return;
        there = now;
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = now;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = now;
        GetComponent<NavMeshObstacle>().enabled = now;
    }
}
