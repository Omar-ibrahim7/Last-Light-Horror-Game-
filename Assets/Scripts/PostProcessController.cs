using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Last Light - PostProcessController
/// Builds the "look" of the game with URP post-processing (a Volume profile created in code):
/// vignette, film grain, colour grading, bloom and chromatic aberration.
///  - night: 0 = bright morning look, 1 = dark desaturated night look (set by DayNightController)
///  - knockout: 0..1 sickly green, blurred-feeling vignette while the player passes out (set by GameFlow)
///  - brightness: the player's brightness setting (0..1, 0.5 = default)
/// When the creature is close (GameManager.Danger) vignette, grain and colour fringing get stronger.
/// </summary>
public class PostProcessController : MonoBehaviour
{
    public float night = 1f;
    public float knockout = 0f;
    public float brightness = 0.5f;

    private VolumeProfile profile;
    private Vignette vignette;
    private FilmGrain grain;
    private ChromaticAberration chroma;
    private ColorAdjustments color;

    private static readonly Color NightFilter = new Color(0.82f, 0.92f, 1f);
    private static readonly Color SickFilter = new Color(0.75f, 0.95f, 0.45f);

    void Start()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
        }

        profile = ScriptableObject.CreateInstance<VolumeProfile>();

        vignette = profile.Add<Vignette>(false);
        vignette.intensity.Override(0.42f);
        vignette.smoothness.Override(0.45f);

        grain = profile.Add<FilmGrain>(false);
        grain.type.Override(FilmGrainLookup.Thin1);
        grain.intensity.Override(0.45f);
        grain.response.Override(0.8f);

        color = profile.Add<ColorAdjustments>(false);
        color.postExposure.Override(-0.15f);
        color.contrast.Override(18f);
        color.saturation.Override(-28f);
        color.colorFilter.Override(NightFilter);

        Bloom bloom = profile.Add<Bloom>(false);
        bloom.threshold.Override(0.9f);
        bloom.intensity.Override(0.6f);
        bloom.scatter.Override(0.7f);

        chroma = profile.Add<ChromaticAberration>(false);
        chroma.intensity.Override(0.05f);

        GameObject go = new GameObject("LL_PostProcessVolume");
        go.transform.SetParent(transform, false);
        Volume volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 50f;
        volume.weight = 1f;
        volume.sharedProfile = profile;
    }

    void Update()
    {
        if (vignette == null) return;
        float danger = GameManager.Instance != null ? GameManager.Instance.Danger : 0f;

        float baseVignette = Mathf.Lerp(0.15f, 0.42f, night);
        vignette.intensity.value = Mathf.Clamp01(Mathf.Lerp(baseVignette, 0.7f, danger) + knockout * 0.35f);

        float baseGrain = Mathf.Lerp(0.08f, 0.45f, night);
        grain.intensity.value = Mathf.Lerp(baseGrain, 0.9f, danger);

        float baseChroma = Mathf.Lerp(0f, 0.05f, night);
        chroma.intensity.value = Mathf.Clamp01(Mathf.Lerp(baseChroma, 0.6f, danger) + knockout * 0.8f);

        color.postExposure.value = Mathf.Lerp(0.15f, -0.15f, night) + (brightness - 0.5f) * 2f;
        color.saturation.value = Mathf.Lerp(0f, -28f, night) - knockout * 25f;
        color.colorFilter.value = Color.Lerp(Color.Lerp(Color.white, NightFilter, night), SickFilter, knockout);
    }
}
