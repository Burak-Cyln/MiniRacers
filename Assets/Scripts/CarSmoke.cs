using UnityEngine;

// Light exhaust smoke behind a car. Car adds it by itself, nothing to set up in the scene.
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
    private static Material material;   // shared by all cars

    void Start()
    {
        // The emitter is NOT a child of the car: the car is scaled unevenly,
        // which would squash the puffs. It just follows the car's rear.
        GameObject go = new GameObject(name + " Smoke");
        emitter = go.transform;
        FollowCar();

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
        r.sharedMaterial = SmokeMaterial();
        r.sortingOrder = -1;   // under the car picture

        ps.Play();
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

    // Soft round puff made in code (no image needed). Sprites/Default is always in the build.
    static Material SmokeMaterial()
    {
        if (material != null) return material;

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

        material = new Material(Shader.Find("Sprites/Default"));
        material.mainTexture = tex;
        return material;
    }
}
