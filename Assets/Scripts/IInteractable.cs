/// <summary>
/// Last Light - anything the player can look at and press E on (fuses, doors, lockers...).
/// </summary>
public interface IInteractable
{
    /// <summary>Text shown on screen while the player looks at this object. Empty = nothing shown.</summary>
    string GetPrompt();

    /// <summary>Called when the player presses E while looking at this object.</summary>
    void Interact();
}
