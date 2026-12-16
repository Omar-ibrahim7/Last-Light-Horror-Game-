using UnityEngine;

/// <summary>
/// Last Light - PlayerInteractor
/// Every frame, casts a ray from the centre of the camera. If it hits an IInteractable
/// within range, the HUD shows its prompt and pressing E calls Interact().
/// Attach to the Player and assign the camera.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    public Camera cam;
    public float range = 2.5f;
    public KeyCode interactKey = KeyCode.E;

    public string Prompt { get; private set; } = "";
    public bool HasTarget => !string.IsNullOrEmpty(Prompt);

    private IInteractable current;

    void Update()
    {
        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null) return;
        }

        current = null;
        Prompt = "";

        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Collide))
        {
            current = hit.collider.GetComponentInParent<IInteractable>();
            if (current != null) Prompt = current.GetPrompt();
        }

        if (current != null && Input.GetKeyDown(interactKey)) current.Interact();
    }
}
