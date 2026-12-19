using UnityEngine;

/// <summary>
/// Last Light - HidingSpot (locker)
/// Press E to climb inside: the player is moved into the locker, frozen, and the stalker
/// can no longer see or hear them. Press E again to climb out.
/// Needs a solid collider on this object. "facing" is the direction the locker door faces.
/// </summary>
public class HidingSpot : MonoBehaviour, IInteractable
{
    public Vector3 facing = Vector3.right;     // set by the scene builder
    public float exitDistance = 1.1f;

    private bool hidden;
    private float enterTime;

    public string GetPrompt()
    {
        return hidden ? "" : "Press E to hide";
    }

    public void Interact()
    {
        if (!hidden) Enter();
    }

    void Update()
    {
        if (!hidden) return;

        GameManager gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing)
        {
            hidden = false;
            return;
        }

        // Small delay so the same key press that entered does not also exit
        if (Time.time > enterTime + 0.4f && !gm.ReadingNote && Input.GetKeyDown(KeyCode.E)) Exit();
    }

    void Enter()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.player == null) return;

        hidden = true;
        enterTime = Time.time;
        gm.PlayerHidden = true;
        gm.player.CanMove = false;

        Teleport(gm.player, new Vector3(transform.position.x, FloorY, transform.position.z));
        gm.player.transform.rotation = Quaternion.LookRotation(facing);
        gm.ShowMessage("Stay still. Listen. Press E to come out.", 4f);
    }

    void Exit()
    {
        GameManager gm = GameManager.Instance;
        hidden = false;
        gm.PlayerHidden = false;

        Vector3 outPos = transform.position + facing.normalized * exitDistance;
        Teleport(gm.player, new Vector3(outPos.x, FloorY, outPos.z));
        gm.player.CanMove = true;
    }

    // Height of the floor this locker stands on (works on the ground floor AND upstairs)
    float FloorY { get { return transform.position.y - transform.localScale.y * 0.5f + 0.05f; } }

    // CharacterController must be switched off to teleport it
    void Teleport(FirstPersonController p, Vector3 pos)
    {
        CharacterController cc = p.GetComponent<CharacterController>();
        cc.enabled = false;
        p.transform.position = pos;
        cc.enabled = true;
    }
}
