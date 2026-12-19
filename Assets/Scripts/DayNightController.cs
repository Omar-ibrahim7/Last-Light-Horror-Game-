using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Last Light - DayNightController
/// Switches the whole scene between a bright MORNING and a dark NIGHT by changing:
///   the sun (directional light), the ambient light, the fog colour/density, the sky colour,
///   the lamp posts / moonlight, the reflections and the post-processing look.
/// PlayEnding() runs the sunrise cutscene when the player escapes.
/// </summary>
public class DayNightController : MonoBehaviour
{
    public static DayNightController Instance { get; private set; }

    public Light sun;
    public Light[] nightLights;

    private static readonly Color NightAmbient = new Color(0.02f, 0.02f, 0.03f);
    private static readonly Color DayAmbient = new Color(0.55f, 0.60f, 0.70f);
    private static readonly Color DaySky = new Color(0.55f, 0.74f, 0.95f);
    private static readonly Color Noon = new Color(1f, 0.96f, 0.85f);
    private static readonly Color Dawn = new Color(1f, 0.55f, 0.28f);

    private Camera cam;
    private PostProcessController post;
    private float endTextAlpha;
    private GUIStyle style;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        cam = Camera.main;
        post = FindFirstObjectByType<PostProcessController>();
    }

    public void SetDay()
    {
        Apply(1f, Noon, 48f);
    }

    public void SetNight()
    {
        Apply(0f, Noon, 48f);
    }

    // day: 0 = night, 1 = full day
    void Apply(float day, Color sunColor, float sunAngle)
    {
        if (cam == null) cam = Camera.main;
        if (post == null) post = FindFirstObjectByType<PostProcessController>();

        if (sun != null)
        {
            sun.enabled = day > 0.01f;
            sun.intensity = day * 1.3f;
            sun.color = sunColor;
            sun.shadows = LightShadows.Hard;
            sun.transform.rotation = Quaternion.Euler(sunAngle, -30f, 0f);
        }

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(NightAmbient, DayAmbient, day);
        RenderSettings.reflectionIntensity = Mathf.Lerp(0.1f, 0.6f, day);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = Color.Lerp(NightAmbient, new Color(0.68f, 0.8f, 0.92f), day);
        RenderSettings.fogDensity = Mathf.Lerp(0.04f, 0.006f, day);

        if (cam != null) cam.backgroundColor = Color.Lerp(Color.black, DaySky, day);

        if (nightLights != null)
            foreach (Light l in nightLights)
                if (l != null) l.enabled = day < 0.5f;

        if (post != null) post.night = 1f - day;
    }

    // ---------------------------------------------------------------------
    // ENDING: the sun rises over the courtyard, then the win screen appears
    // ---------------------------------------------------------------------
    public void PlayEnding()
    {
        StartCoroutine(Sunrise());
    }

    IEnumerator Sunrise()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            gm.EndingPlaying = true;
            if (gm.player != null) gm.player.CanMove = false;
        }

        float t = 0f;
        const float duration = 7f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            k = k * k * (3f - 2f * k);

            Apply(k * 0.85f, Color.Lerp(Dawn, Color.Lerp(Dawn, Noon, 0.5f), k), Mathf.Lerp(3f, 28f, k));
            endTextAlpha = Mathf.Clamp01((t - 1.5f) / 1.5f) * (t > duration - 1f ? Mathf.Clamp01(duration - t) : 1f);
            yield return null;
        }

        endTextAlpha = 0f;
        if (gm != null)
        {
            gm.EndingPlaying = false;
            gm.TriggerWin();
        }
    }

    void OnGUI()
    {
        if (endTextAlpha <= 0.001f) return;
        GUI.depth = -15;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.fontStyle = FontStyle.Bold;
            style.alignment = TextAnchor.MiddleCenter;
        }

        style.fontSize = Mathf.RoundToInt(Screen.height * 0.09f);
        style.normal.textColor = new Color(0f, 0f, 0f, endTextAlpha);
        GUI.Label(new Rect(3f, Screen.height * 0.35f + 3f, Screen.width, Screen.height * 0.2f), "FIRST LIGHT", style);
        style.normal.textColor = new Color(1f, 0.93f, 0.75f, endTextAlpha);
        GUI.Label(new Rect(0f, Screen.height * 0.35f, Screen.width, Screen.height * 0.2f), "FIRST LIGHT", style);
    }
}
