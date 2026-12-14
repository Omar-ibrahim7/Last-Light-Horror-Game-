using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Last Light - one-click scene builder (Editor only).
/// Menu: Last Light > 1 - Build Scene
/// Builds a one-floor school: corridor + 8 classrooms, dark atmosphere, fog,
/// flickering ceiling lights, and the first-person player with a flashlight.
/// Safe to run again: it deletes the previous version first.
/// </summary>
public static class LastLightSceneBuilder
{
    const float H = 3f;      // wall height
    const float T = 0.2f;    // wall thickness

    static Material floorMat, wallMat, ceilMat, propMat, exitMat, lampMat;
    static Transform root;

    [MenuItem("Last Light/1 - Build Scene")]
    public static void Build()
    {
        Cleanup();
        CreateMaterials();
        root = new GameObject("LastLight_Level").transform;

        BuildFloorAndCeiling();
        BuildWalls();
        BuildProps();
        BuildLights();
        SetupAtmosphere();
        BuildPlayer();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Last Light: scene built. Press Play, then save the scene with Ctrl+S.");
    }

    // ---------- CLEANUP ----------
    static void Cleanup()
    {
        // Keep the camera alive if it is parented to an old player
        GameObject oldPlayer = GameObject.Find("Player");
        if (oldPlayer != null)
        {
            Camera oldCam = oldPlayer.GetComponentInChildren<Camera>();
            if (oldCam != null) oldCam.transform.SetParent(null);
        }

        foreach (string n in new[] { "LastLight_Level", "Player", "Directional Light", "Ground", "TestObstacle" })
        {
            GameObject g;
            while ((g = GameObject.Find(n)) != null) Object.DestroyImmediate(g);
        }
    }

    // ---------- MATERIALS ----------
    static Material MakeMat(string name, Color color, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material m = new Material(shader) { name = name };
        m.color = color;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);

        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        string path = "Assets/Materials/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void CreateMaterials()
    {
        floorMat = MakeMat("LL_Floor", new Color(0.20f, 0.17f, 0.14f), 0.65f);   // shiny, slightly wet floor
        wallMat  = MakeMat("LL_Wall",  new Color(0.36f, 0.40f, 0.34f), 0.10f);
        ceilMat  = MakeMat("LL_Ceiling", new Color(0.25f, 0.25f, 0.25f), 0.05f);
        propMat  = MakeMat("LL_Props", new Color(0.28f, 0.18f, 0.10f), 0.30f);
        exitMat  = MakeMat("LL_ExitDoor", new Color(0.35f, 0.05f, 0.05f), 0.40f);

        lampMat = MakeMat("LL_Lamp", new Color(1f, 0.9f, 0.7f), 0.2f);
        lampMat.EnableKeyword("_EMISSION");
        if (lampMat.HasProperty("_EmissionColor")) lampMat.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.55f) * 2f);
    }

    // ---------- GEOMETRY HELPERS ----------
    static GameObject Box(string name, Vector3 min, Vector3 max, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(root, false);
        go.transform.position = (min + max) / 2f;
        go.transform.localScale = max - min;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.isStatic = true;
        return go;
    }

    // Wall running along the Z axis at a given X
    static GameObject WallZ(string name, float x, float z0, float z1, Material mat, float y0 = 0f, float y1 = H)
    {
        return Box(name, new Vector3(x - T / 2f, y0, z0), new Vector3(x + T / 2f, y1, z1), mat);
    }

    // Wall running along the X axis at a given Z
    static GameObject WallX(string name, float z, float x0, float x1, Material mat, float y0 = 0f, float y1 = H)
    {
        return Box(name, new Vector3(x0, y0, z - T / 2f), new Vector3(x1, y1, z + T / 2f), mat);
    }

    // ---------- LEVEL ----------
    static void BuildFloorAndCeiling()
    {
        Box("Floor", new Vector3(-10f, -0.2f, 0f), new Vector3(10f, 0f, 40f), floorMat);
        Box("Ceiling", new Vector3(-10f, H, 0f), new Vector3(10f, H + 0.2f, 40f), ceilMat);
    }

    static void BuildWalls()
    {
        float e = T / 2f;

        // Outer shell: 20 m wide, 40 m long
        WallZ("Outer_Left", -10f, -e, 40f + e, wallMat);
        WallZ("Outer_Right", 10f, -e, 40f + e, wallMat);
        WallX("Outer_Back", 0f, -10f - e, 10f + e, wallMat);
        WallX("Outer_Front", 40f, -10f - e, 10f + e, wallMat);

        // Corridor walls (x = -2 and x = +2) with a door gap for each classroom
        float[] doorCenters = { 5f, 15f, 25f, 35f };
        foreach (float x in new[] { -2f, 2f })
        {
            float z0 = 0f;
            foreach (float c in doorCenters)
            {
                WallZ("Corridor_Wall", x, z0, c - 0.8f, wallMat);
                WallZ("Door_Lintel", x, c - 0.8f, c + 0.8f, wallMat, 2.4f, H);
                z0 = c + 0.8f;
            }
            WallZ("Corridor_Wall", x, z0, 40f, wallMat);
        }

        // Walls between classrooms
        foreach (float z in new[] { 10f, 20f, 30f })
        {
            WallX("Divider_Left", z, -10f, -2f, wallMat);
            WallX("Divider_Right", z, 2f, 10f, wallMat);
        }

        // Placeholder exit door at the end of the corridor (made interactive tomorrow)
        Box("ExitDoor", new Vector3(-1f, 0f, 39.7f), new Vector3(1f, 2.5f, 39.9f), exitMat);
    }

    static void BuildProps()
    {
        // A few desks in every classroom
        foreach (float side in new[] { -1f, 1f })
        {
            for (int i = 0; i < 4; i++)
            {
                float zc = 5f + 10f * i;
                foreach (float dz in new[] { -2.5f, 2.5f })
                {
                    foreach (float dx in new[] { 5f, 8f })
                    {
                        float cx = side * dx;
                        float cz = zc + dz;
                        Box("Desk", new Vector3(cx - 0.6f, 0f, cz - 0.4f), new Vector3(cx + 0.6f, 0.75f, cz + 0.4f), propMat);
                    }
                }
            }
        }
    }

    static void BuildLights()
    {
        float[] zs = { 5f, 15f, 25f, 35f };
        for (int i = 0; i < zs.Length; i++)
        {
            // Visible lamp fixture
            Box("Lamp_Fixture", new Vector3(-0.4f, 2.9f, zs[i] - 0.15f), new Vector3(0.4f, 3f, zs[i] + 0.15f), lampMat);

            GameObject lg = new GameObject("Corridor_Light");
            lg.transform.SetParent(root, false);
            lg.transform.position = new Vector3(0f, 2.7f, zs[i]);
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 9f;
            l.intensity = 1.5f;
            l.color = new Color(1f, 0.85f, 0.6f);
            l.shadows = LightShadows.None;

            if (i % 2 == 1) lg.AddComponent<LightFlicker>();   // every second lamp is broken
        }
    }

    static void SetupAtmosphere()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.02f, 0.02f, 0.03f);
        RenderSettings.reflectionIntensity = 0.1f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.02f, 0.02f, 0.03f);
        RenderSettings.fogDensity = 0.04f;
    }

    // ---------- PLAYER ----------
    static void BuildPlayer()
    {
        GameObject player = new GameObject("Player");
        player.transform.position = new Vector3(0f, 0.05f, 2f);

        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.9f, 0f);

        GameObject holder = new GameObject("CameraHolder");
        holder.transform.SetParent(player.transform, false);
        holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject cg = new GameObject("Main Camera");
            cg.tag = "MainCamera";
            cam = cg.AddComponent<Camera>();
            cg.AddComponent<AudioListener>();
        }

        // Remove the old runner-game FollowCamera script if it is still attached
        foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
        {
            if (mb != null && mb.GetType().Name == "FollowCamera") Object.DestroyImmediate(mb);
        }

        cam.transform.SetParent(holder.transform, false);
        cam.transform.localPosition = Vector3.zero;
        cam.transform.localRotation = Quaternion.identity;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 70f;

        // Flashlight (spot light) attached to the camera
        GameObject fl = new GameObject("Flashlight");
        fl.transform.SetParent(cam.transform, false);
        fl.transform.localPosition = new Vector3(0.15f, -0.15f, 0.2f);
        Light spot = fl.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.range = 22f;
        spot.spotAngle = 55f;
        spot.innerSpotAngle = 30f;
        spot.intensity = 8f;
        spot.color = new Color(1f, 0.95f, 0.85f);
        spot.shadows = LightShadows.Soft;

        Flashlight flashlight = fl.AddComponent<Flashlight>();
        flashlight.beam = spot;

        FirstPersonController fpc = player.AddComponent<FirstPersonController>();
        fpc.cameraHolder = holder.transform;

        Selection.activeGameObject = player;
    }
}
