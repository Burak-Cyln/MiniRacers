using System.Collections.Generic;
using UnityEngine;

// "?" box on the track. It appears at a random spot on the road (TrackSpawner);
// after a car picks it up it comes back somewhere else.
[RequireComponent(typeof(BoxCollider))]
public class PowerBox : MonoBehaviour
{
    public Transform visual;   // pivot that spins; its child holds the sprite

    private float hiddenUntil;
    private bool waitingToMove;
    private BoxCollider box;

    static readonly List<PowerBox> all = new List<PowerBox>();

    void Awake()
    {
        box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        all.Add(this);
    }

    void OnDestroy()
    {
        all.Remove(this);
    }

    void Start()
    {
        ApplySize();
        Relocate();
    }

    void ApplySize()
    {
        float size = PowerManager.Instance != null ? PowerManager.Instance.boxSize : 2.6f;
        box.center = Vector3.up;
        box.size = new Vector3(size, 2f, size);

        if (visual != null && visual.childCount > 0)
        {
            SpriteRenderer sr = visual.GetComponentInChildren<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
                sr.transform.localScale = Vector3.one * (size / sr.sprite.bounds.size.x);
        }
    }

    void Relocate()
    {
        PowerManager pm = PowerManager.Instance;
        List<Vector3> avoid = new List<Vector3>();
        foreach (PowerBox other in all)
            if (other != this) avoid.Add(other.transform.position);

        // Keep away from cars too (no box appearing right in front of someone)
        Car[] cars = RaceManager.Instance != null && RaceManager.Instance.Cars != null
            ? RaceManager.Instance.Cars
            : FindObjectsByType<Car>(FindObjectsSortMode.None);
        foreach (Car car in cars) avoid.Add(car.transform.position);

        float side = pm != null ? pm.maxSideOffset : 2f;
        float gap = pm != null ? pm.minGap : 10f;

        Vector3 p;
        if (TrackSpawner.RandomRoadPoint(out p, side, gap, avoid))
            transform.position = p;
    }

    void Update()
    {
        bool active = Time.time >= hiddenUntil;

        if (active && waitingToMove)
        {
            waitingToMove = false;
            Relocate();
        }

        if (box.enabled != active)
        {
            box.enabled = active;
            if (visual != null) visual.gameObject.SetActive(active);
        }

        if (active && visual != null)
        {
            visual.Rotate(Vector3.up, 60f * Time.deltaTime, Space.World);
            float pulse = 1f + Mathf.Sin(Time.time * 4f) * 0.08f;
            visual.localScale = Vector3.one * pulse;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        Car car = other.GetComponentInParent<Car>();
        if (car == null || car.HeldPower != PowerType.None || PowerManager.Instance == null) return;

        car.HeldPower = PowerManager.Instance.RandomPower(car);
        PowerManager.Instance.Play(PowerManager.Instance.pickupSound, car);

        hiddenUntil = Time.time + PowerManager.Instance.respawnTime;
        waitingToMove = true;
    }
}
