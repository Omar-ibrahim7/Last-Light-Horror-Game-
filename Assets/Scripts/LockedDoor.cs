using UnityEngine;

/// <summary>
/// Last Light - LockedDoor
/// The entrance of a building that cannot be entered (library, gym, science block seen from the courtyard).
/// </summary>
public class LockedDoor : MonoBehaviour, IInteractable
{
    public string message = "The door is locked from the inside.";

    public string GetPrompt()
    {
        return "Locked";
    }

    public void Interact()
    {
        if (GameManager.Instance != null) GameManager.Instance.ShowMessage(message, 2.5f);
    }
}
