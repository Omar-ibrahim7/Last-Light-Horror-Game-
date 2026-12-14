using UnityEngine;

/// <summary>
/// Last Light - Flashlight
/// Toggle with F. The battery drains while on; when it runs low the beam flickers
/// and finally dies. Other scripts can call AddBattery() for battery pickups.
/// Attach to the Flashlight object (a child of the camera) and assign the spot Light as "beam".
/// </summary>
public class Flashlight : MonoBehaviour
{
    public Light beam;
    public KeyCode toggleKey = KeyCode.F;

    [Header("Battery")]
    public float maxBattery = 100f;
    public float drainPerSecond = 1.2f;
    public float lowBatteryThreshold = 25f;     // percent: below this the light flickers

    public bool IsOn { get; private set; } = true;
    public float Battery { get; private set; }
    public float BatteryPercent => Battery / maxBattery * 100f;

    private float baseIntensity;

    void Start()
    {
        Battery = maxBattery;
        if (beam != null) baseIntensity = beam.intensity;
    }

    void Update()
    {
        if (beam == null) return;

        if (Input.GetKeyDown(toggleKey) && Battery > 0f) IsOn = !IsOn;

        if (IsOn)
        {
            Battery = Mathf.Max(0f, Battery - drainPerSecond * Time.deltaTime);
            if (Battery <= 0f) IsOn = false;
        }

        beam.enabled = IsOn;
        if (!IsOn) return;

        // Flicker when the battery is low
        float pct = BatteryPercent;
        if (pct < lowBatteryThreshold)
        {
            float weakness = 1f - pct / lowBatteryThreshold;               // 0 (just low) -> 1 (almost empty)
            float noise = Mathf.PerlinNoise(Time.time * 14f, 0f);          // smooth random 0..1
            float factor = Mathf.Lerp(1f, noise, weakness);
            if (Random.value < 0.03f * weakness) factor = 0f;              // sudden dropouts
            beam.intensity = baseIntensity * factor;
        }
        else
        {
            beam.intensity = baseIntensity;
        }
    }

    public void AddBattery(float amount)
    {
        Battery = Mathf.Min(maxBattery, Battery + amount);
    }
}
