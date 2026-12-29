using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum PowerType { None, Oil, Cones, Lightning, Slow, Ghost }

// Gives out powers, runs their effects, plays their sounds and shows the player's item on the HUD.
public class PowerManager : MonoBehaviour
{
    public static PowerManager Instance { get; private set; }

    [Header("Icons (HUD, round)")]
    public Sprite emptyIcon;       // shown while the player holds nothing (SkillCircleDefault)
    public Sprite oilIcon;
    public Sprite conesIcon;
    public Sprite lightningIcon;
    public Sprite slowIcon;
    public Sprite ghostIcon;

    [Header("Box sprites (on the road, square)")]
    public Sprite mysteryBox;      // "?" box: gives a random power
    public Sprite oilBox;
    public Sprite conesBox;
    public Sprite lightningBox;
    public Sprite slowBox;
    public Sprite ghostBox;

    [Header("World sprites (optional, a simple shape is used if empty)")]
    public Sprite oilSprite;
    public Sprite coneSprite;

    [Header("Effects (Tools > Apply Visuals fills these)")]
    public Sprite boostFlameSprite;
    public Sprite slowAuraSprite;
    public Sprite spinStarsSprite;
    public Sprite sparkSprite;
    public Sprite sparkleSprite;
    public Sprite playerMarkerSprite;

    [Header("Sounds (optional)")]
    public AudioClip pickupSound;
    public AudioClip oilSound;
    public AudioClip oilHitSound;
    public AudioClip conesSound;
    public AudioClip lightningSound;
    public AudioClip slowSound;
    public AudioClip ghostSound;
    [Range(0f, 1f)] public float volume = 0.8f;

    [Header("Boxes")]
    public float boxSize = 2.6f;
    public float respawnTime = 5f;
    [Tooltip("How far from the racing line a box may appear (m)")]
    public float maxSideOffset = 2f;
    [Tooltip("Minimum distance between boxes, and from cars when a box appears (m)")]
    public float minGap = 10f;

    [Header("Tuning")]
    public float boostMultiplier = 1.5f;
    public float boostTime = 2.5f;
    public float slowMultiplier = 0.5f;
    public float slowTime = 2.5f;
    public float ghostTime = 4f;
    public float oilLife = 10f;
    public float conesLife = 8f;
    public float spinTime = 1f;

    [Header("HUD")]
    public Image itemIcon;
    public TMP_Text itemText;

    private AudioSource audioSource;
    private PlayerCar player;
    private readonly List<Collider> coneColliders = new List<Collider>();

    void Awake()
    {
        Instance = this;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        // Empty sound slots are filled from the SoundBank
        SoundBank b = SoundBank.Get;
        if (b != null)
        {
            pickupSound = SoundBank.Pick(pickupSound, b.pickup);
            oilSound = SoundBank.Pick(oilSound, b.oil);
            oilHitSound = SoundBank.Pick(oilHitSound, b.oilHit);
            conesSound = SoundBank.Pick(conesSound, b.cones);
            lightningSound = SoundBank.Pick(lightningSound, b.lightning);
            slowSound = SoundBank.Pick(slowSound, b.slow);
            ghostSound = SoundBank.Pick(ghostSound, b.ghost);
        }
    }

    private readonly HashSet<Car> ghosts = new HashSet<Car>();

    void Update()
    {
        UpdateHud();

        // Ghosts drive through others exactly as long as they look like ghosts
        // (also right when a second ghost is used early, or after a rewind)
        foreach (Car car in AllCars())
        {
            if (car.IsGhost) { if (ghosts.Add(car)) SetGhostCollisions(car, true); }
            else if (ghosts.Remove(car)) SetGhostCollisions(car, false);
        }
    }

    // ---------------- Giving powers ----------------

    // Leaders mostly get traps, cars at the back mostly get speed and slow
    public PowerType RandomPower(Car car)
    {
        float t = 0.5f;
        RaceManager rm = RaceManager.Instance;
        if (rm != null && rm.Cars != null && rm.Cars.Length > 1)
            t = rm.GetStandings().IndexOf(car) / (float)(rm.Cars.Length - 1); // 0 = leader, 1 = last

        float[] w =
        {
            Mathf.Lerp(3f, 1f, t),   // Oil
            Mathf.Lerp(3f, 1f, t),   // Cones
            Mathf.Lerp(1f, 3f, t),   // Lightning
            Mathf.Lerp(0.5f, 3f, t), // Slow
            2f                       // Ghost
        };
        PowerType[] types = { PowerType.Oil, PowerType.Cones, PowerType.Lightning, PowerType.Slow, PowerType.Ghost };

        float total = 0f;
        foreach (float x in w) total += x;
        float r = Random.value * total;
        for (int i = 0; i < w.Length; i++)
        {
            if (r < w[i]) return types[i];
            r -= w[i];
        }
        return PowerType.Lightning;
    }

    // ---------------- Using powers ----------------

    public void Use(Car car, PowerType power)
    {
        if (car is PlayerCar)
        {
            Missions.Add("power");
            Haptics.Light();
            if (power == PowerType.Lightning) Missions.Add("boost");
        }
        Vector3 behind = car.transform.position - car.transform.forward * (car.stats.carSize + 1.5f);

        switch (power)
        {
            case PowerType.Oil:
                OilSlick.Spawn(behind, car, oilSprite, oilLife);
                Play(oilSound, car);
                break;

            case PowerType.Cones:
                ConeBarrier barrier = ConeBarrier.Spawn(behind, car.transform.rotation, coneSprite, conesLife);
                foreach (Collider c in barrier.GetComponentsInChildren<Collider>())
                {
                    coneColliders.Add(c);
                    foreach (Car other in AllCars())
                        if (other.IsGhost) IgnoreAll(other, c, true);
                }
                Play(conesSound, car);
                break;

            case PowerType.Lightning:
                car.GetComponent<SpeedEffect>().Apply(boostMultiplier, boostTime);
                Play(lightningSound, car);
                break;

            case PowerType.Slow:
                List<Car> standings = RaceManager.Instance.GetStandings();
                int me = standings.IndexOf(car);
                for (int i = 0; i < standings.Count; i++)
                {
                    Car other = standings[i];
                    bool ahead = i < me || me == 0;  // the leader slows everyone
                    if (other != car && ahead && !other.IsGhost)
                        other.GetComponent<SpeedEffect>().Apply(slowMultiplier, slowTime);
                }
                Play(slowSound, car);
                break;

            case PowerType.Ghost:
                car.MakeGhost(ghostTime);   // Update switches the collisions
                Play(ghostSound, car);
                break;
        }
    }

    // A ghost passes through other cars and cones
    public void SetGhostCollisions(Car car, bool ignore)
    {
        foreach (Car other in AllCars())
        {
            if (other == car) continue;
            if (!ignore && other.IsGhost) continue; // the other one is still a ghost
            foreach (Collider a in car.GetComponentsInChildren<Collider>())
                foreach (Collider b in other.GetComponentsInChildren<Collider>())
                    Physics.IgnoreCollision(a, b, ignore);
        }

        coneColliders.RemoveAll(c => c == null);
        foreach (Collider c in coneColliders) IgnoreAll(car, c, ignore);
    }

    void IgnoreAll(Car car, Collider other, bool ignore)
    {
        foreach (Collider a in car.GetComponentsInChildren<Collider>())
            Physics.IgnoreCollision(a, other, ignore);
    }

    Car[] AllCars()
    {
        return RaceManager.Instance != null && RaceManager.Instance.Cars != null
            ? RaceManager.Instance.Cars
            : FindObjectsByType<Car>(FindObjectsSortMode.None);
    }

    // ---------------- Sound and HUD ----------------

    public void Play(AudioClip clip, Car source)
    {
        if (clip == null || !GameAudio.SfxOn) return;
        float v = source is PlayerCar ? volume : volume * 0.5f; // other cars a bit quieter
        audioSource.PlayOneShot(clip, v * GameAudio.SfxLevel);
    }

    void UpdateHud()
    {
        if (itemIcon == null) return;
        if (player == null) player = FindFirstObjectByType<PlayerCar>();
        PowerType held = player != null ? player.HeldPower : PowerType.None;

        // Empty hand -> empty circle; otherwise the power's own circle
        Sprite icon = held == PowerType.None ? emptyIcon : IconFor(held);
        itemIcon.enabled = icon != null;
        itemIcon.sprite = icon;
        if (itemText != null)
            itemText.text = held == PowerType.None || MobileControls.Active ? "" : (icon == null ? held.ToString().ToUpper() + "\n" : "") + Loc.T("<size=60%>SPACE</size>", "<size=60%>BOŞLUK</size>");
    }

    public Sprite IconFor(PowerType p)
    {
        switch (p)
        {
            case PowerType.Oil: return oilIcon;
            case PowerType.Cones: return conesIcon;
            case PowerType.Lightning: return lightningIcon;
            case PowerType.Slow: return slowIcon;
            case PowerType.Ghost: return ghostIcon;
        }
        return null;
    }

    // Square sprite for a box on the road; None = "?" box
    public Sprite BoxSpriteFor(PowerType p)
    {
        switch (p)
        {
            case PowerType.Oil: return oilBox;
            case PowerType.Cones: return conesBox;
            case PowerType.Lightning: return lightningBox;
            case PowerType.Slow: return slowBox;
            case PowerType.Ghost: return ghostBox;
        }
        return mysteryBox;
    }

    // What a box holds each time it appears: "?" or one of the powers, all equally likely
    public PowerType RandomBoxContent()
    {
        PowerType[] options = { PowerType.None, PowerType.Oil, PowerType.Cones, PowerType.Lightning, PowerType.Slow, PowerType.Ghost };
        return options[Random.Range(0, options.Length)];
    }

    // Simple round sprite, used when no image is set
    public static Sprite CircleSprite(Color color)
    {
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                Color c = color;
                c.a = color.a * Mathf.Clamp01((1f - d) * 6f);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
