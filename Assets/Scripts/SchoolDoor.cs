using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Last Light - SchoolDoors
/// Adds real hinged doors to every classroom doorway, the library and the gym.
/// You do NOT need to rebuild the scene: the doors are created automatically when the game starts.
///
///  - The doors are closed. They swing open (rotate around a hinge) when the player walks up to them.
///  - The creature (StalkerAI) bursts them open when it comes close, with a thud you can hear.
///  - A door opens AWAY from whoever opens it, and closes by itself a moment after everyone has left.
///  - A closed door blocks the creature's SIGHT (it cannot see you through it) but not its movement.
///
/// Graphics link for the report: each door is a hierarchy (hinge pivot -> panel). Rotating the hinge
/// rotates the panel around the hinge edge, which is a rotation matrix applied to a child transform.
/// </summary>
public class SchoolDoor : MonoBehaviour
{
    [Header("Opening")]
    public float openAngle = 95f;
    public float playerOpenSpeed = 150f;       // degrees per second
    public float creatureOpenSpeed = 420f;     // it bursts the door open
    public float playerTriggerDistance = 1.7f;
    public float creatureTriggerDistance = 2.8f;
    public float holdOpenPlayer = 2.6f;        // the door stays open while someone is this close
    public float holdOpenCreature = 3.2f;
    public float closeDelay = 1.5f;

    [HideInInspector] public float floorY;     // height of the floor this door stands on (0 or 3.2)
    [HideInInspector] public Vector3 center;   // middle of the doorway
    [HideInInspector] public Transform player;
    [HideInInspector] public Transform creature;

    private float angle;
    private float target;
    private float speed;
    private float closeTimer;
    private bool open;

    void Update()
    {
        float pd = player != null ? Flat(player.position) : 999f;
        float cd = creature != null ? Flat(creature.position) : 999f;

        bool creatureNear = cd < (open ? holdOpenCreature : creatureTriggerDistance);
        bool playerNear = pd < (open ? holdOpenPlayer : playerTriggerDistance);

        if (creatureNear || playerNear)
        {
            closeTimer = closeDelay;

            if (!open)
            {
                open = true;
                Transform who = creatureNear ? creature : player;
                float side = Mathf.Sign(who.position.x - center.x);
                if (side == 0f) side = 1f;
                target = -side * openAngle;                     // swing away from whoever opens it
                speed = creatureNear ? creatureOpenSpeed : playerOpenSpeed;

                if (creatureNear && pd < 14f && AudioManager.Instance != null)
                    AudioManager.Instance.PlayThud();           // you hear the creature bang a door open
            }
        }
        else if (open)
        {
            closeTimer -= Time.deltaTime;
            if (closeTimer <= 0f)
            {
                open = false;
                target = 0f;
                speed = playerOpenSpeed;
            }
        }

        angle = Mathf.MoveTowards(angle, target, speed * Time.deltaTime);
        transform.localRotation = Quaternion.Euler(0f, angle, 0f);
    }

    float Flat(Vector3 p)
    {
        if (Mathf.Abs(p.y - floorY) > 1.6f) return 999f;      // someone on another floor never triggers this door
        Vector3 d = p - center;
        d.y = 0f;
        return d.magnitude;
    }
}

/// <summary>Creates the doors whenever the game scene loads (also after a restart).</summary>
public static class SchoolDoorInstaller
{
    const float DoorWidth = 1.55f;       // the gaps in the walls are 1.6 m wide
    const float DoorHeight = 2.38f;      // the gaps are 2.4 m high

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += (scene, mode) => Install();
        Install();
    }

    static void Install()
    {
        // Only in the game scene (the one that has a GameManager)
        if (Object.FindFirstObjectByType<GameManager>() == null) return;
        if (GameObject.Find("SchoolDoors") != null) return;

        FirstPersonController fpc = Object.FindFirstObjectByType<FirstPersonController>();
        StalkerAI creature = Object.FindFirstObjectByType<StalkerAI>();

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material wood = new Material(shader) { name = "LL_SchoolDoor", color = new Color(0.27f, 0.15f, 0.09f) };
        if (wood.HasProperty("_Smoothness")) wood.SetFloat("_Smoothness", 0.25f);
        Material knobMat = new Material(shader) { name = "LL_DoorKnob", color = new Color(0.55f, 0.5f, 0.35f) };
        if (knobMat.HasProperty("_Smoothness")) knobMat.SetFloat("_Smoothness", 0.8f);

        GameObject root = new GameObject("SchoolDoors");

        // The second floor exists only if the scene was built with it (the builder adds this marker)
        bool hasUpper = GameObject.Find("UpperFloor_Marker") != null;

        // classroom doorways in the main corridor: walls at x = -2 and x = +2, centres at z = 5, 15, 25, 35
        // (floor 0 = ground floor, floor 3.2 = second floor)
        foreach (float fy in hasUpper ? new[] { 0f, 3.2f } : new[] { 0f })
        {
            foreach (float x in new[] { -2f, 2f })
            {
                foreach (float z in new[] { 5f, 15f, 25f, 35f })
                    MakeDoor(root.transform, x, z, fy, wood, knobMat, fpc, creature);

                // south wing: library (left) and gym (right) doorways at z = -12 (ground floor only)
                if (fy == 0f) MakeDoor(root.transform, x, -12f, fy, wood, knobMat, fpc, creature);
            }
        }
    }

    static void MakeDoor(Transform parent, float x, float zCenter, float floorY, Material wood, Material knobMat,
                         FirstPersonController fpc, StalkerAI creature)
    {
        // hinge pivot at the low-z edge of the doorway
        GameObject hinge = new GameObject("Door_Hinge");
        hinge.transform.SetParent(parent, false);
        hinge.transform.position = new Vector3(x, floorY, zCenter - DoorWidth / 2f);

        // the door panel (a flattened cube) hangs from the hinge
        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = "Door_Panel";
        panel.transform.SetParent(hinge.transform, false);
        panel.transform.localPosition = new Vector3(0f, DoorHeight / 2f, DoorWidth / 2f);
        panel.transform.localScale = new Vector3(0.07f, DoorHeight, DoorWidth);
        panel.GetComponent<Renderer>().sharedMaterial = wood;

        // a small door knob on both faces
        foreach (float face in new[] { -1f, 1f })
        {
            GameObject knob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            knob.name = "Door_Knob";
            Object.Destroy(knob.GetComponent<Collider>());
            knob.transform.SetParent(hinge.transform, false);
            knob.transform.localPosition = new Vector3(face * 0.07f, 1.05f, DoorWidth - 0.15f);
            knob.transform.localScale = Vector3.one * 0.08f;
            knob.GetComponent<Renderer>().sharedMaterial = knobMat;
        }

        SchoolDoor door = hinge.AddComponent<SchoolDoor>();
        door.center = new Vector3(x, floorY, zCenter);
        door.floorY = floorY;
        door.player = fpc != null ? fpc.transform : null;
        door.creature = creature != null ? creature.transform : null;
    }
}
