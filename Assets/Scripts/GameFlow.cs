using System.Collections;
using UnityEngine;

public enum GamePhase { Menu, Morning, Knockout, Night }

/// <summary>
/// Last Light - GameFlow
/// Runs the story of the game:
///   Menu      : title screen over the sunny courtyard (the camera sways gently)
///   Morning   : the player walks from the gate to the school entrance in daylight
///   Knockout  : green mist at the entrance, the player staggers, collapses and blacks out;
///               in the dark the world switches to NIGHT and the front door slams shut
///   Night     : the player wakes up on the floor with only a flashlight (the main game)
/// After a death the game restarts directly at night (skipToNight) so the opening is not repeated.
/// </summary>
public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance { get; private set; }
    public static GamePhase Phase { get; private set; } = GamePhase.Night;
    public static bool UIOpen { get; private set; }
    public static float KnockoutAmount { get; private set; }
    public static bool skipToNight;

    [Header("Flow")]
    public bool enableOpening = true;
    public Vector3 startPosition = new Vector3(0f, 0.05f, 80f);    // at the courtyard gate
    public float startYaw = 180f;                                   // facing the school
    public Vector3 wakePosition = new Vector3(0f, 0.05f, 37.8f);   // just inside the front door
    public float wakeYaw = 180f;
    public float knockoutZ = 38.6f;                                 // crossing this line inside the door triggers the mist

    private GameManager gm;
    private FirstPersonController fpc;
    private Flashlight flashlight;
    private ExitDoor door;
    private DayNightController day;
    private PostProcessController post;
    private IntroCutscene intro;

    private Vector3 holderRest;
    private float overlayAlpha;
    private float menuTime;
    private GameObject ventMist;

    void Awake()
    {
        Instance = this;
        KnockoutAmount = 0f;
        overlayAlpha = 0f;

        if (!enableOpening || skipToNight)
        {
            Phase = GamePhase.Night;
            UIOpen = false;
        }
        else
        {
            Phase = GamePhase.Menu;
            UIOpen = true;
        }
    }

    IEnumerator Start()
    {
        yield return null;      // let every other script finish its Start() first

        gm = GameManager.Instance;
        fpc = FindFirstObjectByType<FirstPersonController>();
        flashlight = FindFirstObjectByType<Flashlight>();
        door = FindFirstObjectByType<ExitDoor>();
        day = DayNightController.Instance;
        post = FindFirstObjectByType<PostProcessController>();
        intro = FindFirstObjectByType<IntroCutscene>();
        if (fpc == null) yield break;

        holderRest = fpc.cameraHolder != null ? fpc.cameraHolder.localPosition : new Vector3(0f, 1.6f, 0f);

        if (Phase == GamePhase.Menu)
        {
            if (day != null) day.SetDay();
            if (door != null) door.SetOpenInstant();
            if (flashlight != null) flashlight.available = false;
            PlacePlayer(startPosition, startYaw);
            fpc.CanMove = false;
            SetUIOpen(true);
        }
        else
        {
            BeginNight();       // restart after death, or opening disabled
        }
    }

    void Update()
    {
        if (fpc == null) return;
        if (post != null) post.knockout = KnockoutAmount;

        if (Phase == GamePhase.Menu && fpc.cameraHolder != null)
        {
            menuTime += Time.unscaledDeltaTime;
            fpc.cameraHolder.localRotation = Quaternion.Euler(Mathf.Sin(menuTime * 0.3f) * 2f, Mathf.Sin(menuTime * 0.2f) * 10f, 0f);
        }

        if (Phase == GamePhase.Morning && fpc.CanMove)
        {
            Vector3 p = fpc.transform.position;
            if (p.z < knockoutZ && Mathf.Abs(p.x) < 2.3f) StartCoroutine(Knockout());
        }
    }

    // ---------------------------------------------------------------------
    // Called by the START button
    // ---------------------------------------------------------------------
    public void BeginGame()
    {
        if (Phase != GamePhase.Menu || fpc == null) return;

        Phase = GamePhase.Morning;
        fpc.cameraHolder.localRotation = Quaternion.identity;
        fpc.CanMove = true;
        SetUIOpen(false);

        if (gm != null) gm.ShowMessage("Open day at Last Light High School. Head inside.", 6f);

        // A faint, sickly mist already leaks from the vents just inside the door
        if (FxManager.Instance != null)
            ventMist = FxManager.Instance.CreateMist(null, new Vector3(0f, 2.6f, 38f), new Vector3(3f, 0.5f, 3f), 6f, new Color(0.6f, 0.85f, 0.3f, 0.07f), 4f);
    }

    // ---------------------------------------------------------------------
    // KNOCKOUT CUTSCENE: stagger -> fall -> black -> night + slam -> wake up
    // ---------------------------------------------------------------------
    IEnumerator Knockout()
    {
        Phase = GamePhase.Knockout;
        fpc.CanMove = false;

        CharacterController cc = fpc.GetComponent<CharacterController>();
        Transform holder = fpc.cameraHolder;
        Camera cam = Camera.main;
        AudioManager am = AudioManager.Instance;

        if (ventMist != null) Destroy(ventMist);
        GameObject mist = null;
        if (FxManager.Instance != null && cam != null)
            mist = FxManager.Instance.CreateMist(cam.transform, new Vector3(0f, -0.2f, 2f), new Vector3(3f, 1.6f, 3f), 60f, new Color(0.55f, 0.8f, 0.25f, 0.16f), 3f);

        if (gm != null) gm.ShowMessage("What is that smell...?", 3f);

        // A: stumbling forward, the room starts to spin
        float t = 0f;
        const float stumble = 3.2f;
        while (t < stumble)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / stumble);
            KnockoutAmount = k * 0.8f;
            overlayAlpha = k * 0.55f;
            if (am != null) am.SetRinging(k * 0.5f);

            float roll = Mathf.Sin(t * 2.2f) * 18f * k;
            float pitch = Mathf.Sin(t * 1.4f) * 8f * k + 12f * k;
            holder.localRotation = Quaternion.Euler(pitch, 0f, roll);
            holder.localPosition = holderRest + new Vector3(Mathf.Sin(t * 1.9f) * 0.06f * k, -0.25f * k, 0f);
            cc.Move(fpc.transform.forward * (1.2f * (1f - k * 0.5f)) * Time.deltaTime + Vector3.down * 0.01f);
            yield return null;
        }

        // B: collapsing to the floor
        if (am != null) am.PlayThud();
        t = 0f;
        const float fall = 1.2f;
        Quaternion fromRot = holder.localRotation;
        Vector3 fromPos = holder.localPosition;
        Quaternion toRot = Quaternion.Euler(-15f, 0f, 78f);
        Vector3 toPos = new Vector3(holderRest.x, 0.25f, holderRest.z);
        while (t < fall)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / fall);
            k = k * k * (3f - 2f * k);
            holder.localRotation = Quaternion.Slerp(fromRot, toRot, k);
            holder.localPosition = Vector3.Lerp(fromPos, toPos, k);
            overlayAlpha = Mathf.Lerp(0.55f, 1f, k);
            KnockoutAmount = Mathf.Lerp(0.8f, 1f, k);
            yield return null;
        }
        overlayAlpha = 1f;
        KnockoutAmount = 1f;

        // C: black. Time passes. The world changes while the screen is dark.
        yield return new WaitForSeconds(1.2f);
        if (mist != null) Destroy(mist);
        if (day != null) day.SetNight();
        if (door != null) door.CloseWithSlam();
        if (am != null) am.PlayDoorSlam();
        yield return new WaitForSeconds(1.8f);
        if (am != null) am.SetRinging(0f);

        // D: wake up (the intro cutscene fades in from black)
        BeginNight();
    }

    // Starts the night part of the game: wake-up cutscene, then the player has only the flashlight
    void BeginNight()
    {
        Phase = GamePhase.Night;
        KnockoutAmount = 0f;
        overlayAlpha = 0f;
        SetUIOpen(false);

        if (day != null) day.SetNight();
        if (door != null) door.CloseWithSlam();     // silent when it is already closed
        if (flashlight != null) flashlight.available = true;

        PlacePlayer(wakePosition, wakeYaw);
        Transform holder = fpc.cameraHolder;
        holder.localRotation = Quaternion.identity;
        holder.localPosition = holderRest;
        fpc.CanMove = false;

        if (intro != null) intro.Play();
        else fpc.CanMove = true;

        StartCoroutine(MessageAfterIntro());
    }

    IEnumerator MessageAfterIntro()
    {
        yield return null;
        while (IntroCutscene.Playing) yield return null;
        if (gm != null) gm.ShowMessage("The door is sealed. Find the " + gm.fusesRequired + " fuses. Stay quiet: it hunts by sound.", 8f);
    }

    // ---------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------
    void PlacePlayer(Vector3 pos, float yaw)
    {
        CharacterController cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        fpc.transform.position = pos;
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        cc.enabled = true;
    }

    // Menus and pause: unlock the cursor and ignore game input
    public static void SetUIOpen(bool open)
    {
        UIOpen = open;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
    }

    // Green fog that turns to black during the knockout
    void OnGUI()
    {
        if (overlayAlpha <= 0.001f) return;
        GUI.depth = -20;

        Color c = Color.Lerp(new Color(0.4f, 0.55f, 0.15f), Color.black, Mathf.Clamp01((overlayAlpha - 0.5f) * 2f));
        c.a = overlayAlpha;
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = old;
    }
}
