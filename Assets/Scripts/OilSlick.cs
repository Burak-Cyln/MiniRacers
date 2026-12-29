using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Oil puddle dropped behind a car. NavMesh Obstacle (carve): AI drivers route around it.
// A car that drives over it spins out.
public class OilSlick : MonoBehaviour
{
    public const float Radius = 1.4f;          // size of the picture (and what AI drivers avoid)
    // The puddle in the picture is a blob, smaller than the picture's square.
    // The hit circle matches the blob: a wheel touching the puddle's edge counts, passing next to it does not.
    public const float HitRadius = Radius * 0.8f;

    private Car owner;
    private float born;
    private float life;
    private SpriteRenderer sprite;
    private Collider hit;
    private NavMeshObstacle block;

    static readonly List<OilSlick> all = new List<OilSlick>();
    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    // Rewind: puddles dropped after that moment never existed, the others get their time back
    public static void GoBack(float moment, float seconds)
    {
        for (int i = all.Count - 1; i >= 0; i--)
        {
            if (all[i].born > moment) Destroy(all[i].gameObject);
            else all[i].born += seconds;
        }
    }

    public static OilSlick Spawn(Vector3 position, Car owner, Sprite image, float life)
    {
        GameObject go = new GameObject("OilSlick");
        go.transform.position = new Vector3(position.x, 0f, position.z);

        SphereCollider trigger = go.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = HitRadius;
        trigger.center = Vector3.up * 0.5f;

        NavMeshObstacle obstacle = go.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Capsule;
        obstacle.radius = Radius;
        obstacle.height = 2f;
        obstacle.center = Vector3.up;
        obstacle.carving = true;

        GameObject visual = new GameObject("Sprite");
        visual.transform.SetParent(go.transform, false);
        visual.transform.localPosition = Vector3.up * 0.05f;
        visual.transform.localRotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
        SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = image != null ? image : PowerManager.CircleSprite(new Color(0.05f, 0.05f, 0.08f, 0.9f));
        float size = sr.sprite.bounds.size.x;
        visual.transform.localScale = Vector3.one * (Radius * 2f / size);

        OilSlick oil = go.AddComponent<OilSlick>();
        oil.owner = owner;
        oil.born = Time.time;
        oil.life = life;
        oil.sprite = sr;
        oil.hit = trigger;
        oil.block = obstacle;
        return oil;
    }

    void Update()
    {
        // A dried puddle is only hidden at first: a rewind may bring it back
        float now = RewindManager.Clock;
        float left = born + life - now;
        if (left < -RewindManager.Seconds - 1f) { Destroy(gameObject); return; }
        bool there = left > 0f && now >= born;
        if (sprite.enabled != there) sprite.enabled = hit.enabled = block.enabled = there;
        Color c = sprite.color;
        c.a = Mathf.Clamp01(left);
        sprite.color = c;
    }

    void OnTriggerEnter(Collider other)
    {
        Car car = other.GetComponentInParent<Car>();
        if (car == null || car.IsGhost || car.InPit || car.IsSpinning) return;
        if (car == owner && Time.time - born < 1f) return; // the one who dropped it drives away first

        car.SpinOut(PowerManager.Instance != null ? PowerManager.Instance.spinTime : 1f);
        if (car is PlayerCar) Haptics.Medium();
        if (PowerManager.Instance != null) PowerManager.Instance.Play(PowerManager.Instance.oilHitSound, car);
    }
}
