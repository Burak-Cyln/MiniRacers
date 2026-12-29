using System.Collections.Generic;
using UnityEngine;

// Power box on the track. It appears at a random spot on the road (TrackSpawner);
// after a car picks it up it comes back somewhere else, with a new random content.
[RequireComponent(typeof(BoxCollider))]
public class PowerBox : MonoBehaviour
{
    public Transform visual;   // pivot that spins; its child holds the sprite

    private float hiddenUntil;
    private bool waitingToMove;
    private BoxCollider box;
    private SpriteRenderer sr;
    private PowerType content;  // None = "?" box (random power)

    // What the rewind keeps of a box
    public struct State
    {
        public Vector3 position;
        public PowerType content;
        public float hiddenLeft;
        public bool waiting;
    }

    public void Save(ref State s)
    {
        s.position = transform.position;
        s.content = content;
        s.hiddenLeft = Mathf.Max(0f, hiddenUntil - Time.time);
        s.waiting = waitingToMove;
    }

    public void Load(ref State s)
    {
        transform.position = s.position;
        hiddenUntil = Time.time + s.hiddenLeft;
        waitingToMove = s.waiting;
        if (content != s.content) { content = s.content; ShowContent(); }
    }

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
        if (visual != null) sr = visual.GetComponentInChildren<SpriteRenderer>();
        box.center = Vector3.up;
        Relocate();
    }

    // Picks what the box holds this time and shows the matching picture
    void PickContent()
    {
        PowerManager pm = PowerManager.Instance;
        if (pm == null) return;

        content = pm.RandomBoxContent();
        ShowContent();
    }

    void ShowContent()
    {
        PowerManager pm = PowerManager.Instance;
        if (pm == null) return;
        Sprite s = pm.BoxSpriteFor(content);
        if (sr != null && s != null) sr.sprite = s;
        ApplySize();
    }

    void ApplySize()
    {
        float size = PowerManager.Instance != null ? PowerManager.Instance.boxSize : 2.6f;
        box.size = new Vector3(size, 2f, size);

        // Pictures can have different pixel sizes: scale each one to the same box size
        if (sr != null && sr.sprite != null)
            sr.transform.localScale = Vector3.one * (size / sr.sprite.bounds.size.x);
    }

    void Relocate()
    {
        PickContent();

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

        if (active && waitingToMove && !RewindManager.Playing)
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

        // "?" box: random power (by race position); other boxes: the power on the picture
        car.HeldPower = content == PowerType.None ? PowerManager.Instance.RandomPower(car) : content;
        if (car is PlayerCar) { Missions.Add("box"); Haptics.Light(); }
        PowerManager.Instance.Play(PowerManager.Instance.pickupSound, car);
        EffectBurst.Spawn(PowerManager.Instance.sparkleSprite, transform.position, PowerManager.Instance.boxSize * 1.6f, 0.5f);

        hiddenUntil = Time.time + PowerManager.Instance.respawnTime;
        waitingToMove = true;
    }
}
