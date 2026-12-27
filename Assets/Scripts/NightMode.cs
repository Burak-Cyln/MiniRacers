using UnityEngine;

// Night race: dark track picture with floodlights, lights on the cars, fireflies.
public static class NightMode
{
    public static readonly Color32 Grass = new Color32(16, 43, 54, 255);   // same as the edge of the night picture
    public const float PrizeBonus = 1.2f;

    // The tutorial is always by day
    public static bool On { get { return GameSettings.Night && !Tutorial.Active; } }

    public static void Apply(Car[] cars)
    {
        GameObject ground = GameObject.Find("Ground");
        Texture2D picture = Resources.Load<Texture2D>("NightTrack");
        if (ground != null && picture != null) ground.GetComponent<Renderer>().material.mainTexture = picture;
        foreach (Car c in cars) c.gameObject.AddComponent<CarLights>();
        Fireflies();
    }

    static void Fireflies()
    {
        GameObject go = new GameObject("Fireflies");
        go.transform.position = new Vector3(0f, 0.6f, 0f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.duration = 6f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        main.startColor = new Color(0.82f, 1f, 0.35f, 0.85f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 90;
        var emission = ps.emission;
        emission.rateOverTime = 14f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(156f, 0.1f, 86f);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.9f;
        noise.frequency = 0.25f;
        var color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient g = new Gradient();   // blinks twice
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.25f, 0.5f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        color.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = CarSmoke.ParticleMaterial(null);
        r.sortingOrder = -5;
        ps.Play();
    }
}

// Headlights, tail lights and a coloured glow under rare cars. Separate objects that follow the car.
public class CarLights : MonoBehaviour
{
    private SpriteRenderer beam, under;
    private readonly SpriteRenderer[] tail = new SpriteRenderer[2];

    void Start()
    {
        beam = Make("Headlights", "NightBeam", new Color(1f, 1f, 1f, 0.9f), -3);
        for (int i = 0; i < 2; i++) tail[i] = Make("Tail", "ShopGlow", new Color(1f, 0.12f, 0.1f, 0.95f), 1);
        if (GetComponent<PlayerCar>() != null && Garage.Selected.tier >= Garage.Tier.Rare)
        {
            Color c = ShopMenu.TierColor(Garage.Selected.tier);
            c.a = 0.6f;
            under = Make("Underglow", "ShopGlow", c, -4);
        }
    }

    SpriteRenderer Make(string label, string picture, Color color, int order)
    {
        SpriteRenderer sr = new GameObject(name + " " + label).AddComponent<SpriteRenderer>();
        sr.sprite = RaceManager.LoadPicture(picture);
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    void LateUpdate()
    {
        float size = transform.lossyScale.z;   // car length
        Vector3 p = transform.position, f = transform.forward, r = transform.right;
        float yaw = transform.eulerAngles.y;
        float length = size * 2.7f;
        Place(beam, p + f * (size * 0.4f + length * 0.5f), yaw, length * 0.667f, length, 0.08f);
        for (int i = 0; i < 2; i++)
            Place(tail[i], p - f * (size * 0.52f) + r * (size * (i == 0 ? -0.17f : 0.17f)), yaw, size * 0.26f, size * 0.55f, 1.3f);
        if (under != null) Place(under, p, yaw, size * 1.9f, size * 2.2f, 0.07f);
    }

    static void Place(SpriteRenderer sr, Vector3 pos, float yaw, float width, float length, float height)
    {
        Transform t = sr.transform;
        t.SetPositionAndRotation(new Vector3(pos.x, height, pos.z), Quaternion.Euler(90f, yaw, 0f));
        Vector3 b = sr.sprite.bounds.size;
        t.localScale = new Vector3(width / b.x, length / b.y, 1f);
    }

    void OnDestroy()
    {
        foreach (SpriteRenderer s in new[] { beam, under, tail[0], tail[1] }) if (s != null) Destroy(s.gameObject);
    }
}
