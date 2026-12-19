using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Last Light - CreatureLimbs
/// Gives "The Listener" a fully animated body. It is added automatically when the game starts
/// (no scene rebuild needed) and replaces the stiff legs and straight arms with jointed limbs:
///
///   LEGS : hip -> thigh -> knee -> shin -> ankle -> foot. They swing in opposite directions, the knees bend
///          while a leg swings forward and the feet stay flat. The stride follows the distance the creature
///          really moves, so the feet never slide: stop = legs stop, run = long fast strides.
///   ARMS : shoulder (StalkerAI) -> upper arm -> elbow -> forearm -> wrist -> hand with 4 claws + thumb.
///          The elbows bend, the claws curl and twitch, and spread wide when it roars.
///   BODY : the chest breathes, the fungus petals open and close, the head bulb throbs and the red spore
///          glow pulses. Everything gets faster and wilder when it hunts and wildest when it roars.
///
/// Graphics link for the report: this is a hierarchical (forward kinematics) skeleton. Every joint is a
/// transform, and the rotation of a parent is applied to all of its children (matrix hierarchy).
/// If you installed the older CreatureUpgrade.cs, remove it, or you will have two bodies.
/// </summary>
public class CreatureLimbs : MonoBehaviour
{
    private StalkerAI ai;

    private readonly Transform[] hip = new Transform[2];
    private readonly Transform[] knee = new Transform[2];
    private readonly Transform[] foot = new Transform[2];
    private readonly Transform[] elbow = new Transform[2];
    private readonly Transform[] wrist = new Transform[2];
    private readonly Transform[][] fingers = new Transform[2][];

    private Transform torso, headBulb;
    private Light glow;
    private Vector3 torsoBase, bulbBase;
    private float glowBase = 0.6f;
    private readonly List<Transform> petals = new List<Transform>();
    private readonly List<Quaternion> petalBase = new List<Quaternion>();

    private Vector3 lastPos;
    private float phase;      // walk cycle angle (radians), driven by distance travelled
    private float amp;        // 0 = standing still, 1 = walking or running

    void Start()
    {
        ai = GetComponent<StalkerAI>();
        if (ai == null) { enabled = false; return; }

        lastPos = transform.position;

        // ---- reuse the creature's own skin material, add a bone-coloured one for claws and feet ----
        Material skin = null;
        List<Transform> oldLegs = new List<Transform>();
        foreach (Transform c in transform)
            if (c.name == "Leg") oldLegs.Add(c);
        if (oldLegs.Count > 0) skin = oldLegs[0].GetComponent<Renderer>().sharedMaterial;
        foreach (Transform l in oldLegs) Destroy(l.gameObject);

        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        if (skin == null) skin = new Material(sh) { color = new Color(0.35f, 0.38f, 0.33f) };
        Material bone = new Material(sh) { name = "LL_Claw", color = new Color(0.62f, 0.58f, 0.45f) };
        if (bone.HasProperty("_Smoothness")) bone.SetFloat("_Smoothness", 0.35f);

        BuildLegs(skin, bone);
        BuildArms(skin, bone);

        // ---- body parts that the scene builder already made ----
        if (ai.body != null) torso = ai.body.Find("Torso");
        if (torso != null) torsoBase = torso.localScale;
        if (ai.head != null)
        {
            headBulb = ai.head.Find("Head_Bulb");
            if (headBulb != null) bulbBase = headBulb.localScale;
            Transform g = ai.head.Find("SporeGlow");
            if (g != null) { glow = g.GetComponent<Light>(); if (glow != null) glowBase = glow.intensity; }
            foreach (Transform c in ai.head)
                if (c.name == "Petal") { petals.Add(c); petalBase.Add(c.localRotation); }
        }
    }

    // =====================================================================
    // BUILDING THE LIMBS
    // =====================================================================
    void BuildLegs(Material skin, Material bone)
    {
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;

            hip[i] = Pivot("Hip", transform, new Vector3(side * 0.15f, 0.93f, 0f));
            Part(PrimitiveType.Cylinder, "Thigh", hip[i], new Vector3(0f, -0.22f, 0f), new Vector3(0.17f, 0.22f, 0.17f), skin);

            knee[i] = Pivot("Knee", hip[i], new Vector3(0f, -0.44f, 0f));
            Part(PrimitiveType.Sphere, "KneeCap", knee[i], Vector3.zero, new Vector3(0.15f, 0.15f, 0.15f), skin);
            Part(PrimitiveType.Cylinder, "Shin", knee[i], new Vector3(0f, -0.22f, 0f), new Vector3(0.12f, 0.22f, 0.12f), skin);

            foot[i] = Pivot("Ankle", knee[i], new Vector3(0f, -0.44f, 0f));
            Part(PrimitiveType.Cube, "Foot", foot[i], new Vector3(0f, -0.03f, 0.08f), new Vector3(0.13f, 0.07f, 0.30f), skin);
            for (int t = -1; t <= 1; t++)        // three toe claws
                Part(PrimitiveType.Cube, "ToeClaw", foot[i], new Vector3(t * 0.04f, -0.03f, 0.25f), new Vector3(0.025f, 0.03f, 0.08f), bone);
        }
    }

    void BuildArms(Material skin, Material bone)
    {
        Transform[] shoulders = { ai.armLeft, ai.armRight };
        for (int i = 0; i < 2; i++)
        {
            Transform shoulder = shoulders[i];
            if (shoulder == null) continue;

            // remove the old single straight arm cylinder
            List<Transform> old = new List<Transform>();
            foreach (Transform c in shoulder) if (c.name == "Arm") old.Add(c);
            foreach (Transform c in old) Destroy(c.gameObject);

            Part(PrimitiveType.Cylinder, "UpperArm", shoulder, new Vector3(0f, -0.21f, 0f), new Vector3(0.09f, 0.22f, 0.09f), skin);

            elbow[i] = Pivot("Elbow", shoulder, new Vector3(0f, -0.43f, 0f));
            Part(PrimitiveType.Sphere, "ElbowJoint", elbow[i], Vector3.zero, new Vector3(0.1f, 0.1f, 0.1f), skin);
            Part(PrimitiveType.Cylinder, "Forearm", elbow[i], new Vector3(0f, -0.23f, 0f), new Vector3(0.07f, 0.24f, 0.07f), skin);

            wrist[i] = Pivot("Wrist", elbow[i], new Vector3(0f, -0.47f, 0f));
            Part(PrimitiveType.Cube, "Palm", wrist[i], new Vector3(0f, -0.06f, 0f), new Vector3(0.1f, 0.12f, 0.04f), skin);

            // four claw fingers and a thumb
            fingers[i] = new Transform[5];
            for (int f = 0; f < 4; f++)
            {
                Transform fp = Pivot("Finger", wrist[i], new Vector3(-0.036f + f * 0.024f, -0.12f, 0f));
                Part(PrimitiveType.Cylinder, "FingerBone", fp, new Vector3(0f, -0.06f, 0f), new Vector3(0.016f, 0.07f, 0.016f), skin);
                Part(PrimitiveType.Cube, "Claw", fp, new Vector3(0f, -0.14f, 0.004f), new Vector3(0.012f, 0.06f, 0.012f), bone);
                fingers[i][f] = fp;
            }
            float thumbSide = i == 0 ? 1f : -1f;
            Transform th = Pivot("Thumb", wrist[i], new Vector3(thumbSide * 0.06f, -0.04f, 0.01f));
            Part(PrimitiveType.Cylinder, "ThumbBone", th, new Vector3(0f, -0.04f, 0f), new Vector3(0.018f, 0.05f, 0.018f), skin);
            Part(PrimitiveType.Cube, "ThumbClaw", th, new Vector3(0f, -0.1f, 0f), new Vector3(0.012f, 0.05f, 0.012f), bone);
            fingers[i][4] = th;
        }
    }

    static Transform Pivot(string name, Transform parent, Vector3 localPos)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        return g.transform;
    }

    static Transform Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        DestroyImmediate(g.GetComponent<Collider>());      // visual only (the creature has no colliders)
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = localScale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g.transform;
    }

    // =====================================================================
    // ANIMATION (runs after StalkerAI has moved and posed the creature)
    // =====================================================================
    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (ai == null || dt <= 0f || hip[0] == null) return;

        // how far did the creature really move this frame?
        Vector3 d = transform.position - lastPos;
        d.y = 0f;
        float moved = d.magnitude;
        lastPos = transform.position;
        if (moved > 1f) moved = 0f;                                  // ignore teleports
        float speed = moved / dt;

        bool roar = ai.CurrentState == StalkerAI.State.Roar;
        bool hunt = ai.CurrentState == StalkerAI.State.Hunt;
        bool lunge = speed > 5.5f;
        float t = Time.time;

        // walk cycle: one full cycle = two strides; stride is shorter when it runs
        amp = Mathf.MoveTowards(amp, Mathf.Clamp01(speed), 5f * dt);
        phase += moved * (hunt ? 4.5f : 3.3f);

        float swing = (lunge ? 55f : (hunt ? 42f : 28f)) * amp;
        float baseKnee = roar ? 20f : (hunt ? 14f : 6f);             // crouched when hunting
        float spread = roar ? 14f : 0f;                              // feet planted wide when roaring

        for (int i = 0; i < 2; i++)
        {
            float ph = phase + (i == 0 ? 0f : Mathf.PI);             // legs half a cycle apart
            float hipX = -Mathf.Sin(ph) * swing;
            float kneeX = baseKnee + Mathf.Max(0f, Mathf.Cos(ph)) * (hunt ? 70f : 50f) * amp;   // bends while swinging forward

            hip[i].localRotation = Quaternion.Euler(hipX, 0f, i == 0 ? -spread : spread);
            knee[i].localRotation = Quaternion.Euler(kneeX, 0f, 0f);
            foot[i].localRotation = Quaternion.Euler(-(hipX + kneeX) * 0.8f, 0f, 0f);             // keeps the foot flat

            // ---- arms: the shoulders are posed by StalkerAI, we add elbows, wrists and claws ----
            if (elbow[i] == null) continue;

            float armPhase = Mathf.Cos(phase + (i == 0 ? 0f : Mathf.PI));
            float elbowX;
            if (roar) elbowX = -55f + Mathf.Sin(t * 30f + i) * 8f;                    // arms flung wide, trembling
            else if (lunge) elbowX = -12f;                                           // reaching forward
            else elbowX = -(14f + 24f * amp * Mathf.Max(0f, armPhase));              // swings with the walk
            elbow[i].localRotation = Quaternion.Euler(elbowX, 0f, 0f);
            wrist[i].localRotation = Quaternion.Euler(-10f + Mathf.Sin(t * 3f + i * 2f) * 6f, 0f, 0f);

            for (int f = 0; f < 5; f++)
            {
                if (fingers[i] == null || fingers[i][f] == null) continue;

                float curl;
                float fan = (f - 1.5f);
                if (roar) curl = 15f;                                                            // fingers splayed
                else if (hunt) curl = 55f + Mathf.Sin(t * 14f + f + i) * 14f;                   // clutching, grabbing
                else curl = 28f + (Mathf.PerlinNoise(t * 3f + f * 5f, i * 7f) - 0.5f) * 36f;    // slow nervous twitch

                float fanAngle = roar ? fan * 14f : fan * 3f;
                fingers[i][f].localRotation = Quaternion.Euler(-curl, 0f, (i == 0 ? 1f : -1f) * fanAngle);
            }
        }

        // ---- chest breathing ----
        if (torso != null)
        {
            float b = Mathf.Sin(t * (hunt ? 9f : 2.2f)) * (hunt ? 0.06f : 0.035f);
            torso.localScale = new Vector3(torsoBase.x * (1f + b * 0.5f), torsoBase.y * (1f + b), torsoBase.z * (1f + b * 0.5f));
        }

        // ---- head bulb throbs, fungus petals open and close, spore glow pulses ----
        if (headBulb != null)
            headBulb.localScale = bulbBase * (1f + 0.05f * Mathf.Sin(t * (hunt || roar ? 12f : 3f)));

        float petalSpeed = roar ? 14f : (hunt ? 9f : 2.5f);
        float petalAmount = roar ? 30f : (hunt ? 20f : 12f);
        for (int k = 0; k < petals.Count; k++)
            if (petals[k] != null)
                petals[k].localRotation = petalBase[k] * Quaternion.Euler(Mathf.Sin(t * petalSpeed + k) * petalAmount, 0f, 0f);

        if (glow != null)
        {
            float k = roar ? 3.2f : (hunt ? 1.8f + 0.4f * Mathf.Sin(t * 20f) : 1f + 0.25f * Mathf.Sin(t * 3f));
            glow.intensity = glowBase * k;
        }
    }
}

/// <summary>Adds CreatureLimbs to the creature whenever the game scene loads (also after a restart).</summary>
public static class CreatureLimbsInstaller
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += (scene, mode) => Install();
        Install();
    }

    static void Install()
    {
        StalkerAI ai = Object.FindFirstObjectByType<StalkerAI>();
        if (ai != null && ai.GetComponent<CreatureLimbs>() == null)
            ai.gameObject.AddComponent<CreatureLimbs>();
    }
}
