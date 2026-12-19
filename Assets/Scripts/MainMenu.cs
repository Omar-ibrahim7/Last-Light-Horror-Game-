using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Last Light - MainMenu
/// Title screen (START / SETTINGS / QUIT) and the pause menu (Esc during the game).
/// Settings: master volume, mouse sensitivity, brightness, graphics quality, fullscreen.
/// Settings are saved with PlayerPrefs so they are remembered next time.
/// </summary>
public class MainMenu : MonoBehaviour
{
    private enum Page { None, Main, Settings, Pause }

    private Page page = Page.None;
    private Page settingsReturn = Page.Main;

    private float volume = 1f;
    private float sensitivity = 2f;
    private float brightness = 0.5f;
    private int quality;
    private bool fullscreen;

    private FirstPersonController fpc;
    private PostProcessController post;
    private GUIStyle titleStyle, subStyle, buttonStyle, labelStyle;

    void Start()
    {
        volume = PlayerPrefs.GetFloat("ll_volume", 1f);
        sensitivity = PlayerPrefs.GetFloat("ll_sens", 2f);
        brightness = PlayerPrefs.GetFloat("ll_bright", 0.5f);
        quality = PlayerPrefs.GetInt("ll_quality", QualitySettings.GetQualityLevel());
        fullscreen = Screen.fullScreen;

        quality = Mathf.Clamp(quality, 0, QualitySettings.names.Length - 1);
        QualitySettings.SetQualityLevel(quality, true);
        AudioListener.volume = volume;
    }

    void Update()
    {
        if (fpc == null) fpc = FindFirstObjectByType<FirstPersonController>();
        if (post == null) post = FindFirstObjectByType<PostProcessController>();
        if (fpc != null) fpc.mouseSensitivity = sensitivity;
        if (post != null) post.brightness = brightness;

        if (GameFlow.Phase == GamePhase.Menu && page == Page.None) page = Page.Main;

        if (Input.GetKeyDown(KeyCode.Escape)) OnEscape();
    }

    // ---------------------------------------------------------------------
    void OnEscape()
    {
        if (page == Page.Settings) { SaveSettings(); page = settingsReturn; return; }
        if (page == Page.Pause) { Resume(); return; }
        if (page == Page.None && CanPause()) OpenPause();
    }

    bool CanPause()
    {
        GameManager gm = GameManager.Instance;
        return gm != null && gm.State == GameState.Playing &&
               (GameFlow.Phase == GamePhase.Morning || GameFlow.Phase == GamePhase.Night);
    }

    void OpenPause()
    {
        page = Page.Pause;
        Time.timeScale = 0f;
        GameFlow.SetUIOpen(true);
    }

    void Resume()
    {
        page = Page.None;
        Time.timeScale = 1f;
        GameFlow.SetUIOpen(false);
    }

    void SaveSettings()
    {
        PlayerPrefs.SetFloat("ll_volume", volume);
        PlayerPrefs.SetFloat("ll_sens", sensitivity);
        PlayerPrefs.SetFloat("ll_bright", brightness);
        PlayerPrefs.SetInt("ll_quality", quality);
        PlayerPrefs.Save();
    }

    void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ---------------------------------------------------------------------
    // DRAWING
    // ---------------------------------------------------------------------
    void OnGUI()
    {
        if (page == Page.None) return;
        GUI.depth = -30;

        float w = Screen.width;
        float h = Screen.height;
        EnsureStyles(h);

        if (page == Page.Main) DrawMain(w, h);
        else if (page == Page.Settings) DrawSettings(w, h);
        else if (page == Page.Pause) DrawPause(w, h);
    }

    void DrawMain(float w, float h)
    {
        Fill(new Rect(0f, 0f, w * 0.46f, h), new Color(0f, 0f, 0f, 0.6f));

        Text(new Rect(w * 0.05f, h * 0.14f, w * 0.4f, h * 0.15f), "LAST LIGHT", titleStyle);
        Text(new Rect(w * 0.055f, h * 0.29f, w * 0.4f, h * 0.06f), "A survival horror game", subStyle);

        float x = w * 0.06f, bw = w * 0.32f, bh = h * 0.075f, y = h * 0.45f, gap = h * 0.095f;
        if (Button(new Rect(x, y, bw, bh), "START")) { page = Page.None; if (GameFlow.Instance != null) GameFlow.Instance.BeginGame(); }
        if (Button(new Rect(x, y + gap, bw, bh), "SETTINGS")) { settingsReturn = Page.Main; page = Page.Settings; }
        if (Button(new Rect(x, y + gap * 2f, bw, bh), "QUIT")) QuitGame();

        Text(new Rect(w * 0.055f, h * 0.92f, w * 0.4f, h * 0.05f), "WASD move  |  Shift sprint  |  C creep  |  E interact  |  F flashlight", subStyle);
    }

    void DrawPause(float w, float h)
    {
        Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.7f));
        Text(new Rect(0f, h * 0.15f, w, h * 0.12f), "PAUSED", titleStyle, TextAnchor.MiddleCenter);

        float bw = w * 0.3f, bh = h * 0.075f, x = (w - bw) / 2f, y = h * 0.34f, gap = h * 0.095f;
        if (Button(new Rect(x, y, bw, bh), "RESUME")) Resume();
        if (Button(new Rect(x, y + gap, bw, bh), "SETTINGS")) { settingsReturn = Page.Pause; page = Page.Settings; }
        if (Button(new Rect(x, y + gap * 2f, bw, bh), "MAIN MENU"))
        {
            Time.timeScale = 1f;
            GameFlow.skipToNight = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
        }
        if (Button(new Rect(x, y + gap * 3f, bw, bh), "QUIT")) QuitGame();
    }

    void DrawSettings(float w, float h)
    {
        Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.75f));

        float pw = w * 0.5f, px = (w - pw) / 2f;
        Text(new Rect(0f, h * 0.08f, w, h * 0.1f), "SETTINGS", titleStyle, TextAnchor.MiddleCenter);

        float rowH = h * 0.085f, y = h * 0.24f;
        float labelW = pw * 0.38f, sliderW = pw * 0.45f;

        volume = SliderRow(px, y, labelW, sliderW, rowH, "Volume", volume, 0f, 1f, Mathf.RoundToInt(volume * 100f) + "%");
        AudioListener.volume = volume;
        y += rowH;

        sensitivity = SliderRow(px, y, labelW, sliderW, rowH, "Mouse sensitivity", sensitivity, 0.5f, 5f, sensitivity.ToString("0.0"));
        y += rowH;

        brightness = SliderRow(px, y, labelW, sliderW, rowH, "Brightness", brightness, 0f, 1f, Mathf.RoundToInt(brightness * 100f) + "%");
        y += rowH;

        // Graphics quality: cycles through the project's quality levels
        Text(new Rect(px, y, labelW, rowH), "Graphics quality", labelStyle);
        string qName = QualitySettings.names.Length > 0 ? QualitySettings.names[quality] : "Default";
        if (Button(new Rect(px + labelW, y + rowH * 0.1f, pw - labelW, rowH * 0.8f), qName))
        {
            quality = (quality + 1) % QualitySettings.names.Length;
            QualitySettings.SetQualityLevel(quality, true);
        }
        y += rowH;

        Text(new Rect(px, y, labelW, rowH), "Fullscreen", labelStyle);
        if (Button(new Rect(px + labelW, y + rowH * 0.1f, pw - labelW, rowH * 0.8f), fullscreen ? "ON" : "OFF"))
        {
            fullscreen = !fullscreen;
            Screen.fullScreen = fullscreen;
        }
        y += rowH * 1.4f;

        float bw = pw * 0.5f;
        if (Button(new Rect((w - bw) / 2f, y, bw, rowH * 0.9f), "BACK")) { SaveSettings(); page = settingsReturn; }
    }

    float SliderRow(float x, float y, float labelW, float sliderW, float rowH, string label, float value, float min, float max, string valueText)
    {
        Text(new Rect(x, y, labelW, rowH), label, labelStyle);
        float v = GUI.HorizontalSlider(new Rect(x + labelW, y + rowH * 0.35f, sliderW, rowH * 0.4f), value, min, max);
        Text(new Rect(x + labelW + sliderW + 10f, y, 100f, rowH), valueText, labelStyle);
        return v;
    }

    // ---------- helpers ----------
    void EnsureStyles(float h)
    {
        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            subStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Italic };
            labelStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
        }
        titleStyle.fontSize = Mathf.RoundToInt(h * 0.09f);
        subStyle.fontSize = Mathf.RoundToInt(h * 0.026f);
        labelStyle.fontSize = Mathf.RoundToInt(h * 0.032f);
        buttonStyle.fontSize = Mathf.RoundToInt(h * 0.035f);
    }

    bool Button(Rect r, string text)
    {
        return GUI.Button(r, text, buttonStyle);
    }

    void Text(Rect r, string text, GUIStyle style, TextAnchor anchor = TextAnchor.UpperLeft)
    {
        TextAnchor old = style.alignment;
        Color oldCol = style.normal.textColor;
        if (style != labelStyle) style.alignment = anchor;

        style.normal.textColor = Color.black;
        GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
        style.normal.textColor = style == titleStyle ? new Color(0.95f, 0.9f, 0.75f) : Color.white;
        GUI.Label(r, text, style);

        style.alignment = old;
        style.normal.textColor = oldCol;
    }

    void Fill(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
