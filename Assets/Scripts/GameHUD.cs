using UnityEngine;

/// <summary>
/// Last Light - GameHUD
/// Draws everything on screen with Unity's immediate-mode GUI (no Canvas needed):
/// crosshair, interaction prompt, fuse counter, battery bar, messages and the win / lose screen.
/// </summary>
public class GameHUD : MonoBehaviour
{
    private PlayerInteractor interactor;
    private Flashlight flashlight;
    private GUIStyle style;

    void Start()
    {
        interactor = FindFirstObjectByType<PlayerInteractor>();
        flashlight = FindFirstObjectByType<Flashlight>();
    }

    void OnGUI()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.fontStyle = FontStyle.Bold;
            style.wordWrap = true;
        }

        float w = Screen.width;
        float h = Screen.height;

        if (gm.State == GameState.Playing) DrawPlaying(gm, w, h);
        else DrawEndScreen(gm, w, h);
    }

    void DrawPlaying(GameManager gm, float w, float h)
    {
        int small = Mathf.RoundToInt(h * 0.025f);
        int mid = Mathf.RoundToInt(h * 0.032f);

        // Crosshair: bigger and yellow when looking at something interactable
        bool target = interactor != null && interactor.HasTarget;
        float s = target ? 9f : 4f;
        Fill(new Rect(w / 2f - s / 2f, h / 2f - s / 2f, s, s), target ? Color.yellow : new Color(1f, 1f, 1f, 0.7f));

        if (target)
            DrawText(new Rect(0f, h * 0.58f, w, h * 0.07f), interactor.Prompt, mid, Color.white, TextAnchor.MiddleCenter);

        // Fuse counter (top-left) and timer (top-right)
        DrawText(new Rect(20f, 15f, 400f, h * 0.06f), "FUSES  " + gm.FusesCollected + " / " + gm.fusesRequired, mid, Color.white, TextAnchor.UpperLeft);
        int t = Mathf.FloorToInt(gm.ElapsedTime);
        DrawText(new Rect(w - 220f, 15f, 200f, h * 0.06f), (t / 60).ToString("00") + ":" + (t % 60).ToString("00"), mid, Color.white, TextAnchor.UpperRight);

        // Message in the upper middle
        if (!string.IsNullOrEmpty(gm.Message))
            DrawText(new Rect(w * 0.1f, h * 0.12f, w * 0.8f, h * 0.08f), gm.Message, mid, new Color(1f, 0.9f, 0.4f), TextAnchor.UpperCenter);

        // Battery bar (bottom-left)
        if (flashlight != null)
        {
            float pct = Mathf.Clamp01(flashlight.BatteryPercent / 100f);
            float barW = 220f;
            DrawText(new Rect(20f, h - 80f, 300f, 30f), flashlight.Battery <= 0f ? "BATTERY EMPTY" : "BATTERY", small, Color.white, TextAnchor.LowerLeft);
            Fill(new Rect(20f, h - 45f, barW, 14f), new Color(0f, 0f, 0f, 0.6f));
            Fill(new Rect(22f, h - 43f, (barW - 4f) * pct, 10f), Color.Lerp(Color.red, Color.green, pct));
        }

        // Controls hint at the start
        if (Time.timeSinceLevelLoad < 12f)
            DrawText(new Rect(0f, h - 50f, w, 40f), "WASD move   |   Shift sprint   |   F flashlight   |   E interact", small, new Color(1f, 1f, 1f, 0.8f), TextAnchor.LowerCenter);
    }

    void DrawEndScreen(GameManager gm, float w, float h)
    {
        Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.8f));

        bool won = gm.State == GameState.Won;
        int big = Mathf.RoundToInt(h * 0.09f);
        int mid = Mathf.RoundToInt(h * 0.035f);

        DrawText(new Rect(0f, h * 0.25f, w, h * 0.15f), won ? "YOU ESCAPED" : "YOU DIED", big, won ? new Color(0.5f, 1f, 0.6f) : new Color(0.9f, 0.1f, 0.1f), TextAnchor.MiddleCenter);
        DrawText(new Rect(w * 0.1f, h * 0.42f, w * 0.8f, h * 0.08f), gm.EndReason, mid, Color.white, TextAnchor.MiddleCenter);

        int t = Mathf.FloorToInt(gm.ElapsedTime);
        DrawText(new Rect(0f, h * 0.52f, w, h * 0.06f), "Time: " + (t / 60).ToString("00") + ":" + (t % 60).ToString("00") + "   Fuses: " + gm.FusesCollected + "/" + gm.fusesRequired, mid, Color.white, TextAnchor.MiddleCenter);
        DrawText(new Rect(0f, h * 0.68f, w, h * 0.06f), "Press R to restart", mid, new Color(1f, 0.9f, 0.4f), TextAnchor.MiddleCenter);
    }

    // ---------- helpers ----------
    void Fill(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    void DrawText(Rect r, string text, int size, Color color, TextAnchor anchor)
    {
        style.fontSize = size;
        style.alignment = anchor;
        style.normal.textColor = Color.black;                                   // shadow
        GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
        style.normal.textColor = color;
        GUI.Label(r, text, style);
    }
}
