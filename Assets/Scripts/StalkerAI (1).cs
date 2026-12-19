using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Last Light - StalkerAI ("The Listener": a blind, fungus-headed creature that hunts by SOUND)
///
/// States:  Waiting -> Patrol -> Search -> Hunt -> Search -> Patrol ...
///  - Patrol: walks between random waypoints, clicking.
///  - Search: walks to the last place it heard the player, looks around, then gives up.
///  - Hunt:   charges at the player while it can hear them.
///
/// It cannot see. It hears the player's noise: sneaking (C) is almost silent, walking is quiet and
/// sprinting is LOUD. Walls muffle the sound. A hidden player (locker) makes no sound at all, but if
/// the creature stands next to the locker for too long it finds the player. Touching the player kills.
///
/// Navigation: no NavMesh needed. The waypoints are linked automatically (two waypoints are
/// connected when nothing blocks the straight line between them) and Dijkstra's shortest-path
/// algorithm finds the route.
/// </summary>
public class StalkerAI : MonoBehaviour
{
    public enum State { Waiting, Patrol, Search, Hunt, Roar }

    [Header("Waypoints (assigned by the scene builder)")]
    public Transform[] waypoints;

    [Header("Body parts used for animation (assigned by the scene builder)")]
    public Transform body;
    public Transform head;
    public Transform armLeft;
    public Transform armRight;

    [Header("Animated model (assigned by the scene builder when Mixamo files are present)")]
    public Animator animator;

    [Header("Speeds (metres/second)")]
    public float patrolSpeed = 1.5f;
    public float searchSpeed = 2.4f;
    public float huntSpeed = 4.4f;       // faster than walking (3.2), slower than sprinting (5.5)
    public float turnSpeed = 8f;

    [Header("Hearing (the creature is blind)")]
    public float hearingPerNoise = 5f;       // radius = noise level x this: sneak 2.5 m, walk 5 m, sprint 10 m
    public float throughWallsFactor = 0.55f; // walls muffle the sound
    public float huntDistance = 6f;          // heard from closer than this -> it charges
    public float catchDistance = 1.2f;

    [Header("Timing")]
    public float startDelay = 15f;       // grace period at the start of the game
    public float waitAtWaypoint = 1.5f;
    public float searchDuration = 5f;
    public float loseTrackTime = 2f;     // seconds of silence before a hunt turns into a search
    public float hiddenFindTime = 3f;    // seconds next to the player's locker before it opens it
    public float roarDuration = 1.2f;    // it stands still and roars when it first spots you (gives you a head start)
    public float roarCooldown = 10f;     // no second roar for this many seconds, so repeated chases are not slowed down

    [Header("Testing")]
    public bool stalkerActive = true;    // press F9 during Play to pause / resume the creature
    public KeyCode toggleKey = KeyCode.F9;

    public State CurrentState { get; private set; } = State.Waiting;
    private float roarTimer;
    private float lastRoarTime = -999f;

    private FirstPersonController player;

    private Vector3[] nodePos;
    private List<int>[] links;
    private List<int> path = new List<int>();
    private int pathIndex;
    private Vector3 pathGoal;

    private Vector3 lastKnown;
    private float stateTimer;
    private float waitTimer;
    private float searchTimer;
    private bool searchWaiting;
    private int patrolTarget = -1;
    private float hiddenTimer;
    private float loseTimer;
    private bool caught;

    // stuck detection
    private Vector3 stuckCheckPos;
    private float stuckCheckTimer;

    // sound
    private AudioSource audioSrc;
    private float stepAccum;
    private float clickTimer = 2f;
    private float growlTimer;

    // animation
    private float frameMoved;
    private float walkPhase;
    private Vector3 bodyBase;
    private Quaternion headTarget = Quaternion.identity;

    void Start()
    {
        player = FindFirstObjectByType<FirstPersonController>();
        BuildGraph();
        stateTimer = startDelay;
        if (body != null) bodyBase = body.localPosition;

        // 3D audio source: sounds get quieter with distance (linear roll-off, audible up to 30 m)
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.spatialBlend = 1f;
        audioSrc.rolloffMode = AudioRolloffMode.Linear;
        audioSrc.minDistance = 2f;
        audioSrc.maxDistance = 30f;
        audioSrc.playOnAwake = false;
    }

    // =====================================================================
    // MAIN LOOP
    // =====================================================================
    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || player == null || nodePos == null || caught) return;

        frameMoved = 0f;

        if (Input.GetKeyDown(toggleKey))
        {
            stalkerActive = !stalkerActive;
            gm.ShowMessage(stalkerActive ? "Creature resumed (F9)" : "Creature paused (F9)", 2f);
        }
        if (!stalkerActive || gm.State != GameState.Playing || GameFlow.Phase != GamePhase.Night || gm.EndingPlaying)
        {
            gm.Danger = 0f;
            return;
        }

        float dt = Time.deltaTime;
        Vector3 playerPos = player.transform.position;

        if (CurrentState == State.Waiting)
        {
            if (!IntroCutscene.Playing)
            {
                stateTimer -= dt;
                TickClick(dt);
            }
            if (stateTimer <= 0f) EnterPatrol();
            Animate(dt);
            UpdateDanger(gm, dt);
            return;
        }

        // ---- hearing ----
        float hearDist;
        bool hears = CanHearPlayer(gm, out hearDist);

        if (hears)
        {
            lastKnown = playerPos;
            loseTimer = 0f;
            if (CurrentState != State.Hunt && CurrentState != State.Roar && hearDist <= huntDistance) EnterHunt();
            else if (CurrentState == State.Patrol) EnterSearch();
        }
        else if (CurrentState == State.Hunt)
        {
            loseTimer += dt;
            if (loseTimer >= loseTrackTime) EnterSearch();
        }

        // ---- touching the player ----
        float flatDist = FlatDistance(playerPos);
        if (!gm.PlayerHidden && flatDist < catchDistance) { Catch(gm); return; }

        if (gm.PlayerHidden && CurrentState == State.Search && flatDist < 1.8f)
        {
            hiddenTimer += dt;                       // standing next to the locker...
            if (hiddenTimer >= hiddenFindTime) { Catch(gm); return; }
        }
        else
        {
            hiddenTimer = 0f;
        }

        switch (CurrentState)
        {
            case State.Patrol: DoPatrol(dt); break;
            case State.Search: DoSearch(dt); break;
            case State.Hunt: DoHunt(dt); break;
            case State.Roar: DoRoar(dt); break;
        }

        TickClick(dt);
        CheckStuck(dt);
        Animate(dt);
        UpdateDanger(gm, dt);
    }

    // If the creature has hardly moved for 2 seconds while it should be walking, pick something else to do
    void CheckStuck(float dt)
    {
        stuckCheckTimer += dt;
        if (stuckCheckTimer < 2f) return;

        bool legitimatelyStill = CurrentState == State.Roar || (CurrentState == State.Patrol && waitTimer > 0f) ||
                                 (CurrentState == State.Search && searchWaiting);
        if (!legitimatelyStill && (transform.position - stuckCheckPos).magnitude < 0.3f)
        {
            path.Clear();
            if (CurrentState == State.Patrol) PickPatrolTarget();
            else if (CurrentState == State.Search) EnterPatrol();
        }

        stuckCheckPos = transform.position;
        stuckCheckTimer = 0f;
    }

    // =====================================================================
    // STATES
    // =====================================================================
    void EnterPatrol()
    {
        CurrentState = State.Patrol;
        path.Clear();
        waitTimer = 0f;
        PickPatrolTarget();
    }

    void EnterSearch()
    {
        CurrentState = State.Search;
        searchWaiting = false;
        path.Clear();
    }

    void EnterHunt()
    {
        // First time it spots you (or after a long pause): it stops and ROARS, then charges.
        bool roar = Time.time - lastRoarTime > roarCooldown;
        if (roar)
        {
            lastRoarTime = Time.time;
            roarTimer = roarDuration;
            CurrentState = State.Roar;
        }
        else
        {
            CurrentState = State.Hunt;
        }
        path.Clear();
        loseTimer = 0f;
        growlTimer = 1.2f;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayChaseStinger();   // shriek
        if (animator != null) animator.SetTrigger("Scream");                          // scream animation (if available)
    }

    // The creature stands still, turns to face the player and roars; then the hunt starts
    void DoRoar(float dt)
    {
        Vector3 to = player.transform.position - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), turnSpeed * dt);

        roarTimer -= dt;
        if (roarTimer <= 0f) CurrentState = State.Hunt;
    }

    void PickPatrolTarget()
    {
        int next;
        do { next = Random.Range(0, nodePos.Length); } while (next == patrolTarget && nodePos.Length > 1);
        patrolTarget = next;
    }

    void DoPatrol(float dt)
    {
        if (waitTimer > 0f) { waitTimer -= dt; return; }

        if (MoveTo(nodePos[patrolTarget], patrolSpeed))
        {
            waitTimer = waitAtWaypoint;
            PickPatrolTarget();
        }
    }

    void DoSearch(float dt)
    {
        if (searchWaiting)
        {
            transform.Rotate(0f, 70f * dt, 0f);      // turns its head toward every little noise
            searchTimer -= dt;
            if (searchTimer <= 0f) EnterPatrol();
        }
        else if (MoveTo(lastKnown, searchSpeed))
        {
            searchWaiting = true;
            searchTimer = searchDuration;
        }
    }

    void DoHunt(float dt)
    {
        MoveTo(lastKnown, huntSpeed);

        growlTimer -= dt;
        if (growlTimer <= 0f && audioSrc != null && AudioManager.Instance != null && AudioManager.Instance.monsterGrowl != null)
        {
            audioSrc.pitch = 1f;
            audioSrc.PlayOneShot(AudioManager.Instance.monsterGrowl, 0.9f);
            growlTimer = 2.2f;
        }
    }

    // =====================================================================
    // HEARING, SOUND, ANIMATION
    // =====================================================================
    bool CanHearPlayer(GameManager gm, out float distance)
    {
        distance = Vector3.Distance(transform.position, player.transform.position);
        if (gm.PlayerHidden) return false;

        float noise = player.NoiseLevel;          // 0 still, 0.5 creeping, 1 walking, 2 sprinting
        if (noise <= 0f) return false;

        float range = noise * hearingPerNoise;

        Vector3 ear = transform.position + Vector3.up * 1.4f;
        Vector3 playerHead = player.cameraHolder != null ? player.cameraHolder.position : player.transform.position + Vector3.up * 1.5f;
        if (!Clear(ear, playerHead)) range *= throughWallsFactor;      // walls muffle the sound

        return distance <= range;
    }

    // The creature clicks constantly (like echolocation): slow when calm, very fast when hunting
    void TickClick(float dt)
    {
        clickTimer -= dt;
        if (clickTimer > 0f) return;

        switch (CurrentState)
        {
            case State.Hunt: clickTimer = 0.35f; break;
            case State.Search: clickTimer = Random.Range(0.8f, 1.3f); break;
            case State.Patrol: clickTimer = Random.Range(1.2f, 2.0f); break;
            default: clickTimer = Random.Range(2.5f, 3.5f); break;
        }

        if (audioSrc != null && AudioManager.Instance != null && AudioManager.Instance.monsterClick != null)
        {
            audioSrc.pitch = Random.Range(0.9f, 1.15f);
            audioSrc.PlayOneShot(AudioManager.Instance.monsterClick, CurrentState == State.Hunt ? 1f : 0.8f);
        }

        // The head twitches toward the sound it just made
        headTarget = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(-40f, 40f), Random.Range(-12f, 12f));
    }

    // Wet, skittering step: very different from the player's soft steps
    void PlayStep()
    {
        if (audioSrc == null || AudioManager.Instance == null || AudioManager.Instance.monsterStep == null) return;
        audioSrc.pitch = Random.Range(0.9f, 1.1f);
        audioSrc.PlayOneShot(AudioManager.Instance.monsterStep, 0.7f);
    }

    // Procedural animation: bobbing body, swinging arms, forward lean when hunting, twitching head
    void Animate(float dt)
    {
        // An imported animated model: feed the real walking speed to the Animator's blend tree
        // (idle -> walk -> run). The procedural animation below is only used by the built-in model.
        if (animator != null)
        {
            animator.SetFloat("Speed", frameMoved / Mathf.Max(dt, 0.0001f), 0.12f, dt);
            return;
        }

        bool hunting = CurrentState == State.Hunt;
        bool roaring = CurrentState == State.Roar;
        walkPhase += frameMoved * (hunting ? 5f : 3.5f);
        float swing = Mathf.Sin(walkPhase);

        if (body != null)
        {
            body.localPosition = bodyBase + Vector3.up * Mathf.Abs(swing) * 0.05f;
            Quaternion lean = Quaternion.Euler(roaring ? -14f : (hunting ? 28f : 14f), 0f, 0f);
            body.localRotation = Quaternion.Slerp(body.localRotation, lean, 4f * dt);
        }

        float armAmount = hunting ? 40f : 22f;
        if (roaring)
        {
            // arms flung wide, trembling
            float tremble = Mathf.Sin(Time.time * 35f) * 6f;
            if (armLeft != null) armLeft.localRotation = Quaternion.Slerp(armLeft.localRotation, Quaternion.Euler(-25f + tremble, 0f, -80f), 12f * dt);
            if (armRight != null) armRight.localRotation = Quaternion.Slerp(armRight.localRotation, Quaternion.Euler(-25f - tremble, 0f, 80f), 12f * dt);
            headTarget = Quaternion.Euler(-32f, Mathf.Sin(Time.time * 38f) * 6f, 0f);   // head thrown back
        }
        else
        {
            if (armLeft != null) armLeft.localRotation = Quaternion.Euler(swing * armAmount, 0f, -6f);
            if (armRight != null) armRight.localRotation = Quaternion.Euler(-swing * armAmount, 0f, 6f);
        }

        if (head != null)
        {
            head.localRotation = Quaternion.Slerp(head.localRotation, headTarget, 14f * dt);
            headTarget = Quaternion.Slerp(headTarget, Quaternion.identity, 2f * dt);
        }
    }

    // =====================================================================
    // CATCH AND DANGER
    // =====================================================================
    void Catch(GameManager gm)
    {
        caught = true;
        StartCoroutine(DeathSequence(gm));
    }

    // Death cutscene: the camera is forced to look at the creature, shakes violently, the screen goes red
    // and a scare sound plays, then the YOU DIED screen appears.
    IEnumerator DeathSequence(GameManager gm)
    {
        player.CanMove = false;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayScare();

        Transform holder = player.cameraHolder;
        Camera cam = Camera.main;
        Vector3 basePos = holder != null ? holder.localPosition : Vector3.zero;
        Vector3 lookPoint = (head != null ? head.position : transform.position + Vector3.up * 1.7f);

        float t = 0f;
        while (t < 1.4f)
        {
            t += Time.deltaTime;
            gm.Danger = 1f;
            if (cam != null) cam.transform.LookAt(lookPoint);
            if (holder != null) holder.localPosition = basePos + Random.insideUnitSphere * 0.05f;     // camera shake
            yield return null;
        }

        if (holder != null) holder.localPosition = basePos;
        gm.TriggerLose("The Listener found you.");
    }

    void UpdateDanger(GameManager gm, float dt)
    {
        float dist = FlatDistance(player.transform.position);
        float target = 0f;
        if (CurrentState == State.Roar) target = 1f;
        else if (CurrentState == State.Hunt) target = Mathf.Lerp(0.4f, 1f, 1f - Mathf.Clamp01(dist / 12f));
        else if (dist < 8f) target = 0.25f * (1f - dist / 8f);

        gm.Danger = Mathf.MoveTowards(gm.Danger, target, 1.5f * dt);
    }

    float FlatDistance(Vector3 p)
    {
        Vector3 d = p - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    // =====================================================================
    // MOVEMENT AND PATHFINDING
    // =====================================================================
    // Moves toward a target. Straight line when the way is clear, otherwise along the waypoint graph.
    // Returns true when the target has been reached.
    bool MoveTo(Vector3 target, float speed)
    {
        Vector3 pos = transform.position;
        Vector3 flatTarget = new Vector3(target.x, pos.y, target.z);

        if (Clear(pos + Vector3.up * 0.5f, flatTarget + Vector3.up * 0.5f))
        {
            path.Clear();
            return StepToward(flatTarget, speed);
        }

        // Only plan a new route when there is none or the target moved far
        if (path.Count == 0 || (pathGoal - flatTarget).sqrMagnitude > 2.25f)
            Repath(flatTarget);

        if (path.Count == 0) return false;

        Vector3 wp = nodePos[path[pathIndex]];
        wp.y = pos.y;
        if (StepToward(wp, speed))
        {
            pathIndex++;
            if (pathIndex >= path.Count) path.Clear();
        }
        return false;
    }

    bool StepToward(Vector3 target, float speed)
    {
        Vector3 to = target - transform.position;
        to.y = 0f;
        float dist = to.magnitude;
        if (dist < 0.05f) return true;

        Vector3 dir = to / dist;
        float step = speed * Time.deltaTime;
        float moved = Mathf.Min(step, dist);
        transform.position += dir * moved;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);

        frameMoved += moved;
        stepAccum += moved;
        float stride = CurrentState == State.Hunt ? 0.7f : 0.95f;
        if (stepAccum >= stride) { stepAccum = 0f; PlayStep(); }

        return dist <= step + 0.02f;
    }

    void Repath(Vector3 target)
    {
        int start = NearestNode(transform.position, true);
        int goal = NearestNode(target, true);
        path = FindPath(start, goal);
        pathIndex = 0;
        pathGoal = target;

        // If we are already closer to the second node than the first node is, we are past the first one
        if (path.Count > 1)
        {
            Vector3 me = transform.position;
            Vector3 p0 = nodePos[path[0]];
            Vector3 p1 = nodePos[path[1]];
            me.y = p0.y = p1.y = 0f;
            if ((me - p1).sqrMagnitude < (p0 - p1).sqrMagnitude) pathIndex = 1;
        }
    }

    int NearestNode(Vector3 p, bool requireClear)
    {
        int best = -1;
        float bestD = float.MaxValue;
        int bestAny = 0;
        float bestAnyD = float.MaxValue;

        for (int i = 0; i < nodePos.Length; i++)
        {
            Vector3 d = nodePos[i] - p;
            d.y = 0f;
            float sq = d.sqrMagnitude;
            if (sq < bestAnyD) { bestAnyD = sq; bestAny = i; }
            if (requireClear && sq < bestD && Clear(p + Vector3.up * 0.5f, nodePos[i] + Vector3.up * 0.5f))
            {
                bestD = sq;
                best = i;
            }
        }
        return best >= 0 ? best : bestAny;
    }

    // Dijkstra shortest path over the waypoint graph
    List<int> FindPath(int start, int goal)
    {
        int n = nodePos.Length;
        float[] dist = new float[n];
        int[] prev = new int[n];
        bool[] done = new bool[n];
        for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
        dist[start] = 0f;

        for (int iter = 0; iter < n; iter++)
        {
            int u = -1;
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
                if (!done[i] && dist[i] < best) { best = dist[i]; u = i; }

            if (u == -1) break;
            done[u] = true;
            if (u == goal) break;

            foreach (int v in links[u])
            {
                float nd = dist[u] + Vector3.Distance(nodePos[u], nodePos[v]);
                if (nd < dist[v]) { dist[v] = nd; prev[v] = u; }
            }
        }

        List<int> result = new List<int>();
        if (dist[goal] == float.MaxValue) return result;
        for (int at = goal; at != -1; at = prev[at]) result.Insert(0, at);
        return result;
    }

    // Links two waypoints when nothing blocks the straight line between them
    void BuildGraph()
    {
        int n = waypoints.Length;
        nodePos = new Vector3[n];
        links = new List<int>[n];
        for (int i = 0; i < n; i++)
        {
            nodePos[i] = waypoints[i].position;
            links[i] = new List<int>();
        }

        for (int i = 0; i < n; i++)
        {
            for (int j = i + 1; j < n; j++)
            {
                if (Vector3.Distance(nodePos[i], nodePos[j]) > 12f) continue;
                if (Clear(nodePos[i] + Vector3.up * 0.5f, nodePos[j] + Vector3.up * 0.5f))
                {
                    links[i].Add(j);
                    links[j].Add(i);
                }
            }
        }
    }

    // True when no wall or solid object lies between a and b (the player and triggers are ignored)
    static bool Clear(Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        float len = d.magnitude;
        if (len < 0.01f) return true;

        RaycastHit[] hits = Physics.RaycastAll(a, d / len, len, ~0, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit h in hits)
        {
            if (h.collider.GetComponentInParent<CharacterController>() == null) return false;
        }
        return true;
    }
}
