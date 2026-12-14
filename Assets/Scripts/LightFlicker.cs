using UnityEngine;

/// <summary>
/// Last Light - LightFlicker
/// Makes a light flicker like a failing ceiling lamp, using Perlin noise plus random dropouts.
/// </summary>
[RequireComponent(typeof(Light))]
public class LightFlicker : MonoBehaviour
{
    public float minFactor = 0.1f;        // darkest brightness (fraction of the original)
    public float maxFactor = 1f;
    public float speed = 8f;
    [Range(0f, 0.2f)] public float dropoutChance = 0.02f;

    private Light lamp;
    private float baseIntensity;
    private float seed;

    void Start()
    {
        lamp = GetComponent<Light>();
        baseIntensity = lamp.intensity;
        seed = Random.value * 100f;       // each lamp flickers differently
    }

    void Update()
    {
        float noise = Mathf.PerlinNoise(Time.time * speed, seed);
        float factor = Mathf.Lerp(minFactor, maxFactor, noise);
        if (Random.value < dropoutChance) factor = 0f;
        lamp.intensity = baseIntensity * factor;
    }
}
