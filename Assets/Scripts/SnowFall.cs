using UnityEngine;

// Falling snow over the whole track (snow track, day and night)
public static class SnowFall
{
    public static void Create()
    {
        Flakes("Snow", null, 60f, 420, 0.22f, 0.5f, 5f);
        Flakes("SnowBig", "PartSnow", 7f, 60, 0.9f, 1.5f, 3.6f);
    }

    // The camera looks straight down: "falling" is a slow drift to the bottom left of the screen
    static void Flakes(string label, string picture, float rate, int most, float small, float big, float speed)
    {
        GameObject go = new GameObject(label);
        go.transform.position = new Vector3(6f, 4f, 6f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.duration = 7f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(small, big);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startColor = new Color(1f, 1f, 1f, 0.92f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = most;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(184f, 0.1f, 112f);
        var way = ps.velocityOverLifetime;
        way.enabled = true;
        way.space = ParticleSystemSimulationSpace.World;
        way.x = new ParticleSystem.MinMaxCurve(-speed * 0.55f, -speed * 0.15f);
        way.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        way.z = new ParticleSystem.MinMaxCurve(-speed, -speed * 0.6f);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.5f;
        noise.frequency = 0.2f;
        var spin = ps.rotationOverLifetime;
        spin.enabled = true;
        spin.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
        var color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        color.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = CarSmoke.ParticleMaterial(picture);
        r.sortingOrder = 30;     // over the cars
        ps.Play();
    }
}
