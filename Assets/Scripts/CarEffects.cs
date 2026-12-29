using UnityEngine;

// Visual feedback around a car: boost flame, slow aura, spin stars, crash sparks and the
// player's arrow at the start. Car adds it by itself. The effects are separate objects that
// follow the car, because the car is scaled unevenly (that would squash the pictures).
public class CarEffects : MonoBehaviour
{
    private Car car;
    private SpeedEffect speed;
    private SpriteRenderer flame;
    private SpriteRenderer aura;
    private SpriteRenderer stars;
    private SpriteRenderer marker;
    private float lastSpark;
    private SpriteRenderer body;
    private SpriteRenderer shadow;

    void Start()
    {
        car = GetComponent<Car>();
        speed = GetComponent<SpeedEffect>();
        PowerManager pm = PowerManager.Instance;
        if (pm == null) { enabled = false; return; }

        flame = Make("Flame", pm.boostFlameSprite, -2);
        aura = Make("Aura", pm.slowAuraSprite, -2);
        stars = Make("Stars", pm.spinStarsSprite, 3);
        if (car is PlayerCar) marker = Make("Marker", pm.playerMarkerSprite, 5);

        // Soft drop shadow: a dark copy of the car picture, shifted down-right
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
            if (sr.sprite != null) { body = sr; break; }
        if (body != null)
        {
            shadow = Make("Shadow", body.sprite, body.sortingOrder - 1);
            shadow.gameObject.SetActive(true);
        }
    }

    SpriteRenderer Make(string label, Sprite sprite, int order)
    {
        if (sprite == null) return null;
        GameObject go = new GameObject(name + " " + label);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        go.SetActive(false);
        return sr;
    }

    float Length { get { return transform.lossyScale.z; } }   // car length in meters

    void LateUpdate()
    {
        if (shadow != null && body != null)
        {
            Transform s = shadow.transform;
            float off = Length * 0.07f;
            Vector3 bp = body.transform.position;
            s.position = new Vector3(bp.x + off, Mathf.Max(bp.y - 0.01f, 0.06f), bp.z - off);   // just above the ground; drawn under the car by sorting order
            s.rotation = body.transform.rotation;
            s.localScale = body.transform.lossyScale;
            shadow.sprite = body.sprite;
            shadow.flipX = body.flipX;
            shadow.flipY = body.flipY;
            shadow.color = new Color(0f, 0f, 0f, 0.35f * body.color.a);
            shadow.enabled = body.enabled;
        }

        float m = speed != null ? speed.Multiplier : 1f;
        Vector3 forward = transform.forward;

        // Flame behind the car while boosted
        if (Show(flame, m > 1f && !car.InPit))
        {
            float len = Length * 0.8f * Random.Range(0.85f, 1.1f);
            Vector3 pos = transform.position - forward * (Length * 0.5f + len * 0.45f);
            Place(flame, pos, transform.eulerAngles.y, Length * 0.35f, len, 0.15f);
        }

        // Blue ring under a slowed car
        if (Show(aura, m < 1f))
        {
            float d = Length * 1.5f;
            Place(aura, transform.position, Time.time * 90f, d, d, 0.12f);
        }

        // Stars circling a car that hit oil
        if (Show(stars, car.IsSpinning))
        {
            float d = Length * 1.3f;
            Place(stars, transform.position, -Time.time * 300f, d, d, 1.4f);
        }

        // Arrow over the player: during the countdown and the first seconds of the race
        if (marker != null)
        {
            RaceManager rm = RaceManager.Instance;
            float left = rm == null ? 0f : (rm.Started ? 4f - rm.RaceTime : 4f);
            if (Show(marker, left > 0f))
            {
                float bob = Mathf.Sin(Time.time * 6f) * 0.3f;
                Vector3 pos = transform.position + Vector3.forward * (Length * 0.5f + 1.6f + bob);
                Place(marker, pos, 0f, 1.8f, 1.8f, 1.6f);
                Color c = marker.color;
                c.a = Mathf.Clamp01(left);
                marker.color = c;
            }
        }
    }

    bool Show(SpriteRenderer sr, bool on)
    {
        if (sr == null) return false;
        if (sr.gameObject.activeSelf != on) sr.gameObject.SetActive(on);
        return on;
    }

    // Lays a picture flat on the track: "width" across, "length" along the picture's up direction
    static void Place(SpriteRenderer sr, Vector3 pos, float yaw, float width, float length, float height)
    {
        Transform t = sr.transform;
        t.position = new Vector3(pos.x, height, pos.z);
        t.rotation = Quaternion.Euler(90f, yaw, 0f);
        Vector3 size = sr.sprite.bounds.size;
        t.localScale = new Vector3(width / size.x, length / size.y, 1f);
    }

    // Sparks when this car hits something hard enough
    void OnCollisionEnter(Collision c)
    {
        if (c.relativeVelocity.magnitude < 4f || Time.time - lastSpark < 0.15f) return;
        lastSpark = Time.time;
        PowerManager pm = PowerManager.Instance;
        if (car is PlayerCar && RaceManager.Instance != null) RaceManager.Instance.PlayerCrashed();
        if (car is PlayerCar && c.contactCount > 0) CrashFeel.Hit(Mathf.Abs(Vector3.Dot(c.relativeVelocity, c.GetContact(0).normal)));
        // Crash sound only for the player's car (5 AI cars bumping would be noisy)
        if (pm != null && SoundBank.Get != null && SoundBank.Get.crash != null && GetComponent<PlayerCar>() != null)
            pm.Play(SoundBank.Get.crash, GetComponent<Car>());
        if (pm != null && pm.sparkSprite != null && c.contactCount > 0)
            EffectBurst.Spawn(pm.sparkSprite, c.GetContact(0).point, 1.8f, 0.3f);
    }

    void OnDestroy()
    {
        foreach (SpriteRenderer sr in new[] { flame, aura, stars, marker, shadow })
            if (sr != null) Destroy(sr.gameObject);
    }
}
