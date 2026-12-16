using UnityEngine;

/// <summary>
/// Last Light - ExitDoor
/// Locked until all fuses are collected. Pressing E slides the door up (animation).
/// When the player walks past "winZ" the game is won.
/// </summary>
public class ExitDoor : MonoBehaviour, IInteractable
{
    public float openHeight = 2.7f;     // how far the door slides up
    public float openSpeed = 1.5f;      // metres per second
    public float winZ = 41f;            // crossing this Z position outside = escaped

    private Vector3 closedPos;
    private Vector3 openPos;
    private bool opening;
    private bool isOpen;

    void Start()
    {
        closedPos = transform.position;
        openPos = closedPos + Vector3.up * openHeight;
    }

    public string GetPrompt()
    {
        if (opening || isOpen) return "";
        GameManager gm = GameManager.Instance;
        if (gm == null) return "";
        if (gm.AllFusesCollected) return "Press E to open the exit";
        int left = gm.fusesRequired - gm.FusesCollected;
        return "Locked - the power is off (" + left + " fuse" + (left == 1 ? "" : "s") + " missing)";
    }

    public void Interact()
    {
        if (opening || isOpen) return;
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (!gm.AllFusesCollected)
        {
            gm.ShowMessage("The door won't budge. You need " + (gm.fusesRequired - gm.FusesCollected) + " more fuse(s).", 3f);
            return;
        }

        opening = true;
        gm.ShowMessage("The exit is open - run!", 4f);
    }

    void Update()
    {
        if (opening)
        {
            transform.position = Vector3.MoveTowards(transform.position, openPos, openSpeed * Time.deltaTime);
            if ((transform.position - openPos).sqrMagnitude < 0.0001f)
            {
                opening = false;
                isOpen = true;
                Collider c = GetComponent<Collider>();
                if (c != null) c.enabled = false;
            }
        }

        if (isOpen && GameManager.Instance != null && GameManager.Instance.player != null)
        {
            if (GameManager.Instance.player.transform.position.z > winZ)
                GameManager.Instance.TriggerWin();
        }
    }
}
