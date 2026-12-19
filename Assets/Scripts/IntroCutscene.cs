using System.Collections;
using UnityEngine;

/// <summary>
/// Last Light - IntroCutscene (the "waking up" cutscene)
/// Called by GameFlow after the knockout: the screen fades in from black, the camera rises from the
/// floor with a dizzy head tilt that settles (smoothstep easing) and story lines are typed on screen.
/// Press Space or click to skip. Gameplay (timer, creature, HUD) starts when it ends.
/// </summary>
public class IntroCutscene : MonoBehaviour
{
    public static bool Playing { get; private set; }

    public float duration = 9f;

    private readonly string[] lines =
    {
        "Everything went quiet...",
        "How long was I out?",
        "It is night. The door slammed shut behind me.",
        "All I have left is my flashlight."
    };

    private string typed = "";
    private float blackAlpha = 1f;
    private bool active;
    private GUIStyle style;
    private Coroutine typing;

    void Awake()
    {
        Playing = false;
    }

    public void Play()
    {
        if (Playing) return;
        Playing = true;
        active = true;
        blackAlpha = 1f;
        typed = "";
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        yield return null;      // let GameFlow finish placing the player

        GameManager gm = GameManager.Instance;
        FirstPersonController p = gm != null ? gm.player : null;
        if (p == null || p.cameraHolder == null) { Playing = false; active = false; yield break; }

        Transform holder = p.cameraHolder;
        Vector3 endPos = holder.localPosition;
        Vector3 startPos = new Vector3(endPos.x, 0.3f, endPos.z);     // lying on the floor
        p.CanMove = false;

        typing = StartCoroutine(TypeLines());

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) break;

            float k = Mathf.Clamp01(t / duration);
            float e = k * k * (3f - 2f * k);                           // smoothstep easing

            holder.localPosition = Vector3.Lerp(startPos, endPos, e);
            float pitch = Mathf.Lerp(-40f, 0f, e);                     // looking up at the ceiling -> forward
            float roll = Mathf.Lerp(14f, 0f, e) + Mathf.Sin(t * 1.7f) * 2.5f * (1f - e);   // dizzy head tilt
            holder.localRotation = Quaternion.Euler(pitch, 0f, roll);

            blackAlpha = 1f - Mathf.Clamp01(t / 3f);                   // fade in from black
            yield return null;
        }

        if (typing != null) StopCoroutine(typing);
        holder.localPosition = endPos;
        holder.localRotation = Quaternion.identity;
        blackAlpha = 0f;
        typed = "";
        active = false;
        Playing = false;
        if (gm.State == GameState.Playing) p.CanMove = true;
    }

    IEnumerator TypeLines()
    {
        yield return new WaitForSeconds(0.8f);
        foreach (string line in lines)
        {
            typed = "";
            foreach (char c in line)
            {
                typed += c;
                yield return new WaitForSeconds(0.035f);
            }
            yield return new WaitForSeconds(0.9f);
        }
        typed = "";
    }

    void OnGUI()
    {
        if (!active) return;
        GUI.depth = -10;       // draw on top of the game

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.fontStyle = FontStyle.Bold;
            style.alignment = TextAnchor.MiddleCenter;
            style.wordWrap = true;
        }

        float w = Screen.width;
        float h = Screen.height;

        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, blackAlpha);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
        GUI.color = old;

        style.fontSize = Mathf.RoundToInt(h * 0.045f);
        style.normal.textColor = Color.black;
        GUI.Label(new Rect(w * 0.1f + 2f, h * 0.72f + 2f, w * 0.8f, h * 0.1f), typed, style);
        style.normal.textColor = new Color(0.9f, 0.9f, 0.85f);
        GUI.Label(new Rect(w * 0.1f, h * 0.72f, w * 0.8f, h * 0.1f), typed, style);

        style.fontSize = Mathf.RoundToInt(h * 0.022f);
        style.normal.textColor = new Color(1f, 1f, 1f, 0.5f);
        GUI.Label(new Rect(0f, h - 50f, w, 40f), "Press SPACE to skip", style);
    }
}
