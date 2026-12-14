using UnityEngine;

/// <summary>
/// Last Light - FirstPersonController
/// WASD movement, mouse look, sprint (Left Shift), gravity and head bob.
/// Attach to the Player object (which needs a CharacterController).
/// "cameraHolder" is an empty child object that holds the camera at eye height.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("References")]
    public Transform cameraHolder;

    [Header("Movement")]
    public float walkSpeed = 3.2f;
    public float sprintSpeed = 5.5f;
    public float gravity = -20f;

    [Header("Mouse look")]
    public float mouseSensitivity = 2f;
    public float maxLookAngle = 80f;

    [Header("Head bob")]
    public float bobAmount = 0.05f;
    public float bobSpeedWalk = 8f;
    public float bobSpeedSprint = 12f;

    /// <summary>Other scripts (hiding in a locker, game over) can freeze the player.</summary>
    public bool CanMove = true;

    /// <summary>0 = silent, 1 = walking, 2 = sprinting. The stalker AI will "hear" this later.</summary>
    public float NoiseLevel { get; private set; }

    private CharacterController controller;
    private float pitch;          // up/down camera angle
    private float velocityY;      // vertical speed (gravity)
    private float bobTimer;
    private float camStartY;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        if (cameraHolder != null) camStartY = cameraHolder.localPosition.y;
        SetCursorLocked(true);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) SetCursorLocked(false);
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked) SetCursorLocked(true);

        if (!CanMove) { NoiseLevel = 0f; return; }

        Look();
        Move();
    }

    // ---------- MOUSE LOOK ----------
    void Look()
    {
        if (Cursor.lockState != CursorLockMode.Locked) return;

        float mx = Input.GetAxis("Mouse X") * mouseSensitivity;
        float my = Input.GetAxis("Mouse Y") * mouseSensitivity;

        transform.Rotate(Vector3.up, mx);                       // yaw: rotate the whole body
        pitch = Mathf.Clamp(pitch - my, -maxLookAngle, maxLookAngle);
        if (cameraHolder != null)
            cameraHolder.localRotation = Quaternion.Euler(pitch, 0f, 0f);   // pitch: rotate only the camera
    }

    // ---------- MOVEMENT ----------
    void Move()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");

        // Direction in world space from the player's own axes
        Vector3 dir = transform.right * x + transform.forward * z;
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        bool moving = dir.sqrMagnitude > 0.01f;
        bool sprinting = moving && z > 0f && Input.GetKey(KeyCode.LeftShift);
        float speed = sprinting ? sprintSpeed : walkSpeed;

        // Gravity: v = v0 + g * t
        if (controller.isGrounded && velocityY < 0f) velocityY = -2f;
        velocityY += gravity * Time.deltaTime;

        Vector3 velocity = dir * speed + Vector3.up * velocityY;
        controller.Move(velocity * Time.deltaTime);

        NoiseLevel = !moving ? 0f : (sprinting ? 2f : 1f);
        HeadBob(moving, sprinting);
    }

    // ---------- HEAD BOB ----------
    void HeadBob(bool moving, bool sprinting)
    {
        if (cameraHolder == null) return;

        Vector3 p = cameraHolder.localPosition;
        if (moving && controller.isGrounded)
        {
            bobTimer += Time.deltaTime * (sprinting ? bobSpeedSprint : bobSpeedWalk);
            p.y = camStartY + Mathf.Sin(bobTimer) * bobAmount;   // sine wave moves the camera up and down
        }
        else
        {
            p.y = Mathf.Lerp(p.y, camStartY, 8f * Time.deltaTime);
        }
        cameraHolder.localPosition = p;
    }

    void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
