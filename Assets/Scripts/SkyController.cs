using UnityEngine;

/// <summary>
/// Last Light - SkyController
/// Shows a painted sky (sun and clouds) in the morning and plain black at night.
/// It reads the camera background colour that DayNightController already sets, so
/// DayNightController, GameFlow and the sunrise ending do not need any change.
/// Added to the GameManager object by "Last Light > 2 - Visual Polish".
/// </summary>
public class SkyController : MonoBehaviour
{
    public Material skyAsset;          // Skybox/Panoramic material made by the polish menu

    private Material sky;              // runtime copy, so the asset on disk is never changed
    private Camera cam;
    private Light sun;
    private float sunSearch;

    void Start()
    {
        if (skyAsset != null)
        {
            sky = new Material(skyAsset);
            RenderSettings.skybox = sky;
        }
    }

    void LateUpdate()
    {
        if (sky == null) return;

        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        // DayNightController sets the background to lerp(black, DaySky, day); DaySky.g = 0.74
        float day = Mathf.Clamp01(cam.backgroundColor.g / 0.74f);
        bool show = day > 0.02f;

        cam.clearFlags = show ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        if (!show) return;

        if (sun == null && Time.time > sunSearch)
        {
            sunSearch = Time.time + 1f;
            DayNightController dn = DayNightController.Instance;
            if (dn != null) sun = dn.sun;
        }

        // Warm the sky at dawn by borrowing the sun's colour
        Color warm = sun != null ? sun.color : Color.white;
        Color tint = Color.Lerp(Color.white, warm, 0.6f) * 0.5f;   // 0.5 grey = neutral for this shader
        tint.a = 0.5f;
        sky.SetColor("_Tint", tint);
        sky.SetFloat("_Exposure", Mathf.Lerp(0.05f, 1.05f, day));
    }
}
