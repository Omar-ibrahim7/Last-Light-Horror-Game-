using UnityEngine;

/// <summary>
/// Last Light - FuseCollectible
/// A glowing fuse that spins and floats (animation). Press E to collect it.
/// Needs a trigger collider on this object; the visible mesh is the "model" child.
/// </summary>
public class FuseCollectible : MonoBehaviour, IInteractable
{
    public Transform model;
    public float spinSpeed = 90f;      // degrees per second
    public float bobAmount = 0.05f;    // metres
    public float bobSpeed = 2f;

    private Vector3 startLocalPos;

    void Start()
    {
        if (model == null) model = transform;
        startLocalPos = model.localPosition;
    }

    void Update()
    {
        // Rotation about the Y axis + a sine wave on Y (translation) = spinning, floating fuse
        model.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        model.localPosition = startLocalPos + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobAmount;
    }

    public string GetPrompt()
    {
        return "Press E to take the fuse";
    }

    public void Interact()
    {
        if (GameManager.Instance != null) GameManager.Instance.CollectFuse();
        Destroy(gameObject);
    }
}
