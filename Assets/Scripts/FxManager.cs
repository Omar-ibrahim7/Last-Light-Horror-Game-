using UnityEngine;

/// <summary>
/// Last Light - FxManager (particle effects)
///  - Dust motes floating in the air in front of the player (visible in the flashlight beam)
///  - A sparkle burst when a fuse or battery is collected
///  - Mist: the sickly green fog at the school entrance and during the knockout
/// All use the custom "LastLight/SoftParticle" shader through the material assigned by the scene builder.
/// </summary>
public class FxManager : MonoBehaviour
{
    public static FxManager Instance { get; private set; }
    public Material particleMaterial;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        CreateDust();
    }

    void CreateDust()
    {
        Camera cam = Camera.main;
        if (cam == null || particleMaterial == null) return;

        GameObject go = new GameObject("DustMotes");
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, 4f);      // centred 4 m in front of the camera

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = 6f;
        main.startSpeed = 0.04f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.04f);
        main.startColor = new Color(1f, 0.95f, 0.8f, 0.35f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;     // dust stays in the world while you walk
        main.maxParticles = 300;

        var emission = ps.emission;
        emission.rateOverTime = 40f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(5f, 3f, 8f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.1f;
        noise.frequency = 0.3f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeGradient();

        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMaterial;
        ps.Play();
    }

    public void Burst(Vector3 position, Color color)
    {
        if (particleMaterial == null) return;

        GameObject go = new GameObject("PickupBurst");
        go.transform.position = position;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        main.startColor = color;
        main.gravityModifier = -0.1f;
        main.maxParticles = 60;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.05f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeGradient();

        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMaterial;
        ps.Play();
        Destroy(go, 2f);
    }

    /// <summary>Soft drifting mist. Pass a parent to attach it (e.g. the camera); the caller destroys it.</summary>
    public GameObject CreateMist(Transform parent, Vector3 position, Vector3 boxSize, float rate, Color color, float size)
    {
        if (particleMaterial == null) return null;

        GameObject go = new GameObject("Mist");
        if (parent != null)
        {
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
        }
        else
        {
            go.transform.position = position;
        }

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.startLifetime = 3f;
        main.startSpeed = 0.15f;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.3f);
        main.startColor = color;
        main.simulationSpace = parent != null ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxSize;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeGradient();

        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMaterial;
        ps.Play();
        return go;
    }

    static Gradient FadeGradient()
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        return g;
    }
}
