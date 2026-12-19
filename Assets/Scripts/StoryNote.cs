using UnityEngine;

/// <summary>
/// Last Light - StoryNote
/// A paper note lying on a desk. Press E to read it; the story text appears on screen.
/// Notes stay in the world so they can be read again.
/// </summary>
public class StoryNote : MonoBehaviour, IInteractable
{
    public string title = "Note";
    [TextArea(3, 8)] public string body = "";

    /// <summary>False for decorations such as the poster outside, which should not count as a collected note.</summary>
    public bool countsAsCollectible = true;

    private bool counted;

    public string GetPrompt()
    {
        return "Press E to read the note";
    }

    public void Interact()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        gm.OpenNote(title, body, !counted && countsAsCollectible);
        counted = true;
    }
}
