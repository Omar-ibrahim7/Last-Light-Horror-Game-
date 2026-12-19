using UnityEngine;

/// <summary>
/// Last Light - PlayerHands
/// Moves the first-person hands (built by "Last Light > 2 - Visual Polish"):
///   - sways with the walking head bob, more when sprinting, less when creeping (C)
///   - lags a little behind the mouse, so the hands feel heavy
///   - dips when you press F (flashlight click)
///   - hidden in the morning, because the player has no flashlight until the wake-up cutscene
/// </summary>
public class PlayerHands : MonoBehaviour
{
    public Transform visuals;     // parent of every hand/arm/torch mesh
    public Renderer lens;         // glowing front of the torch, hidden while the torch is off

    private Vector3 basePos;
    private Quaternion baseRot;
    private CharacterController cc;
    private Flashlight fl;
    private float findTimer;
    private float bobT, kick, sneak;
    private Vector2 lag;

    void Start()
    {
        basePos = transform.localPosition;
        baseRot = transform.localRotation;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        findTimer -= dt;
        if (findTimer <= 0f)
        {
            findTimer = 0.5f;
            if (cc == null) cc = GetComponentInParent<CharacterController>();
            fl = FindFirstObjectByType<Flashlight>();
        }

        // no flashlight yet (morning) = no hands
        bool show = fl == null || fl.available;
        if (visuals != null && visuals.gameObject.activeSelf != show) visuals.gameObject.SetActive(show);
        if (!show) return;

        if (lens != null && fl != null) lens.enabled = fl.IsOn;

        // walking sway (same rhythm as the camera head bob)
        Vector3 v = cc != null ? cc.velocity : Vector3.zero;
        v.y = 0f;
        float speed = v.magnitude;
        bool sprint = speed > 4.5f;
        bool creep = Input.GetKey(KeyCode.C);
        bool grounded = cc == null || cc.isGrounded;

        if (speed > 0.2f && grounded) bobT += dt * (sprint ? 12f : 8f);
        float amount = Mathf.Clamp01(speed / 3.2f) * (sprint ? 1.6f : 1f) * (creep ? 0.4f : 1f);

        Vector3 off = new Vector3(Mathf.Cos(bobT * 0.5f) * 0.012f, -Mathf.Sin(bobT) * 0.012f, Mathf.Sin(bobT * 2f) * 0.006f) * amount;

        // mouse lag
        Vector2 target = Vector2.zero;
        if (Cursor.lockState == CursorLockMode.Locked && !GameFlow.UIOpen)
            target = new Vector2(-Input.GetAxis("Mouse X"), -Input.GetAxis("Mouse Y")) * 0.012f;
        target = Vector2.ClampMagnitude(target, 0.05f);
        lag = Vector2.Lerp(lag, target, 12f * dt);
        off += new Vector3(lag.x, lag.y, 0f);

        // lower the hands a bit while creeping
        sneak = Mathf.Lerp(sneak, creep ? 1f : 0f, 8f * dt);
        off.y -= sneak * 0.03f;

        // flashlight click
        if (Input.GetKeyDown(KeyCode.F)) kick = 1f;
        kick = Mathf.MoveTowards(kick, 0f, dt * 5f);
        off.y -= Mathf.Sin(kick * Mathf.PI) * 0.03f;

        transform.localPosition = basePos + off;
        transform.localRotation = baseRot * Quaternion.Euler(-lag.y * 200f - Mathf.Sin(kick * Mathf.PI) * 6f, lag.x * 200f, 0f);
    }
}
