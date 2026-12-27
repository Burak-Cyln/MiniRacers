using UnityEngine;

// What comes out of the exhaust. Rivals have light smoke; the player has the exhaust chosen in the shop.
// Car adds it by itself, nothing to set up in the scene.
// Puffs are made per meter driven, so a standing car does not smoke.
public class CarSmoke : MonoBehaviour
{
    [Tooltip("Puffs per meter driven")]
    public float perMeter = 1.2f;
    [Tooltip("How visible the smoke is (0 = invisible, 1 = solid)")]
    [Range(0f, 1f)] public float alpha = 0.22f;
    public float life = 0.6f;
    public float startSize = 0.35f;
    public float endSize = 1.1f;

    private Transform emitter;
    private ParticleSystem puffs;
    private TrailRenderer ribbon;        // neon and rainbow are bands, not puffs
    private static readonly System.Collections.Generic.Dictionary<string, Material> materials = new System.Collections.Generic.Dictionary<string, Material>();

    void Start()
    {
        // The emitter is NOT a child of the car: the car is scaled unevenly,
        // which would squash the puffs. It just follows the car's rear.
        GameObject go = new GameObject(name + " Smoke");
        emitter = go.transform;
        FollowCar();

        string style = GetComponent<PlayerCar>() != null ? Garage.SelectedExhaust.id : "Smoke";
        if (style == "Neon" || style == "Rainbow") { BuildRibbon(go, style); return; }

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.startLifetime = life;
        main.startSpeed = 0.4f;                       // slow drift outwards
        main.startSize = endSize;                     // grows up to this (see sizeOverLifetime)
        main.startColor = new Color(0.85f, 0.85f, 0.85f, alpha);
        main.simulationSpace = ParticleSystemSimulationSpace.World;  // puffs stay where they were made
        main.maxParticles = 150;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = perMeter;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;

        // Small at birth, bigger later
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, startSize / endSize), new Keyframe(1f, 1f)));

        // Fades out
        var color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = g;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = ParticleMaterial(null);
        r.sortingOrder = -1;   // under the car picture

        if (style != "Smoke") Restyle(ps, r, style);
        ps.Play();
        puffs = ps;
    }

    // The bought exhausts: other pictures, colours and sizes
    void Restyle(ParticleSystem ps, ParticleSystemRenderer r, string style)
    {
        var main = ps.main;
        var emission = ps.emission;
        var size = ps.sizeOverLifetime;
        var color = ps.colorOverLifetime;
        var spin = ps.rotationOverLifetime;
        main.startColor = Color.white;
        main.maxParticles = 250;
        Gradient g = new Gradient();
        GradientAlphaKey[] fade = { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) };
        GradientColorKey[] white = { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) };
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0.9f)));
        float tilt = 0.4f;

        if (style == "Fire")
        {
            r.sharedMaterial = ParticleMaterial("PartSoft");
            emission.rateOverDistance = 4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.1f, 1.6f);
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.25f)));
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.97f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.6f, 0.12f), 0.35f), new GradientColorKey(new Color(0.9f, 0.18f, 0.05f), 1f) }, fade);
            color.color = g;
            return;
        }

        string picture = style == "Bubble" ? "PartBubble" : style == "Heart" ? "PartHeart" : style == "Gold" ? "PartSpark" : "PartStar";
        r.sharedMaterial = ParticleMaterial(picture);
        emission.rateOverDistance = style == "Gold" ? 1.6f : 0.75f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
        main.startSize = style == "Gold" ? new ParticleSystem.MinMaxCurve(0.8f, 1.8f) : new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
        main.startSpeed = 1.1f;
        if (style == "Star" || style == "Gold")
        {
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
            tilt = 3f;
        }
        main.startRotation = new ParticleSystem.MinMaxCurve(-tilt, tilt);
        g.SetKeys(white, fade);
        color.color = g;
    }

    // A flat band on the road behind the car
    void BuildRibbon(GameObject go, string style)
    {
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        ribbon = go.AddComponent<TrailRenderer>();
        ribbon.alignment = LineAlignment.TransformZ;
        ribbon.sharedMaterial = ParticleMaterial("Ribbon" + style);
        ribbon.time = style == "Neon" ? 0.75f : 0.65f;
        ribbon.minVertexDistance = 0.2f;
        ribbon.numCornerVertices = 2;
        ribbon.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.75f));
        ribbon.widthMultiplier = transform.lossyScale.z * (style == "Neon" ? 0.55f : 0.42f);
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        ribbon.colorGradient = g;
        ribbon.sortingOrder = -2;
    }

    // Off while rewinding: jumping back must not leave a trail of puffs
    public void SetOn(bool on)
    {
        if (ribbon != null)
        {
            FollowCar();
            ribbon.Clear();
            ribbon.emitting = on;
        }
        if (puffs == null) return;
        FollowCar();
        if (on) puffs.Play();
        else puffs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void LateUpdate()
    {
        if (emitter != null) FollowCar();
    }

    void OnDestroy()
    {
        if (emitter != null) Destroy(emitter.gameObject);
    }

    // Rear of the car, a bit above the road and below the car picture
    void FollowCar()
    {
        float halfLength = transform.lossyScale.z * 0.5f;
        emitter.position = transform.position - transform.forward * halfLength + Vector3.up * 0.3f;
    }

    // Sprites/Default is always in the build. No picture: a soft round puff made in code;
    // otherwise a picture from Assets/Resources/Trails
    public static Material ParticleMaterial(string picture)
    {
        string key = picture ?? "";
        Material m;
        if (materials.TryGetValue(key, out m) && m != null) return m;
        m = new Material(Shader.Find("Sprites/Default"));
        Sprite s = picture != null ? Resources.Load<Sprite>("Trails/" + picture) : null;
        m.mainTexture = s != null ? s.texture : SoftPuff();
        materials[key] = m;
        return m;
    }

    static Texture2D SoftPuff()
    {
        const int n = 64;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));   // soft edge
            }
        tex.Apply();
        return tex;
    }
}
