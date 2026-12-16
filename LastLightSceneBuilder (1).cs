using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Last Light - one-click scene builder (Editor only). Version 2.
/// Menu: Last Light > 1 - Build Scene
/// Builds the whole game: one-floor school, fuses, exit door, atmosphere, first-person
/// player with flashlight, interaction system, GameManager and HUD.
/// If textures named floor / wall / wood (.jpg or .png) exist in Assets/Textures they are applied.
/// Safe to run again: it deletes the previous version first.
/// </summary>
public static class LastLightSceneBuilder
{
    const float H = 3f;      // wall height
    const float T = 0.2f;   // wall thickness

    static Material floorMat, wallMat, ceilMat, propMat, exitMat, lampMat, fuseMat;
    static Texture2D floorTex, wallTex, woodTex;
    static Transform root;

    [MenuItem("Last Light/1 - Build Scene")]
    public static void Build()
    {
        EnsureSceneSaved();
        Cleanup();
        LoadTextures();
        CreateMaterials();
        root = new GameObject("LastLight_Level").transform;

        BuildFloorAndCeiling();
        BuildWalls();
        BuildOutside();
        BuildProps();
        BuildLights();
        BuildFuses();
        SetupAtmosphere();
        FirstPersonController fpc = BuildPlayer();
        BuildGameSystems(fpc);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AddSceneToBuildSettings();
        Debug.Log("Last Light: scene built and saved. Press Play!");
    }

    // ---------- SCENE FILE ----------
    static void EnsureSceneSaved()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainScene.unity");
        }
    }

    static void AddSceneToBuildSettings()
    {
        string path = EditorSceneManager.GetActiveScene().path;
        if (string.IsNullOrEmpty(path)) return;

        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in list)
        {
            if (s.path == path)
            {
                s.enabled = true;
                EditorBuildSettings.scenes = list.ToArray();
                return;
            }
        }
        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // ---------- CLEANUP ----------
    static void Cleanup()
    {
        GameObject oldPlayer = GameObject.Find("Player");
        if (oldPlayer != null)
        {
            Camera oldCam = oldPlayer.GetComponentInChildren<Camera>();
            if (oldCam != null) oldCam.transform.SetParent(null);   // keep the camera alive
        }

        foreach (string n in new[] { "LastLight_Level", "Player", "GameManager", "Directional Light", "Ground", "TestObstacle" })
        {
            GameObject g;
            while ((g = GameObject.Find(n)) != null) Object.DestroyImmediate(g);
        }
    }

    // ---------- TEXTURES AND MATERIALS ----------
    static Texture2D FindTex(string baseName)
    {
        foreach (string ext in new[] { ".jpg", ".png", ".jpeg", ".tga" })
        {
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/" + baseName + ext);
            if (t != null) return t;
        }
        return null;
    }

    static void LoadTextures()
    {
        floorTex = FindTex("floor");
        wallTex = FindTex("wall");
        woodTex = FindTex("wood");
        Debug.Log("Last Light textures found - floor: " + (floorTex != null) + ", wall: " + (wallTex != null) + ", wood: " + (woodTex != null));
    }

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
        wallMat = MakeMat("LL_Wall", new Color(0.36f, 0.40f, 0.34f), 0.10f);     // matte walls
        ceilMat = MakeMat("LL_Ceiling", new Color(0.25f, 0.25f, 0.25f), 0.05f);
        propMat = MakeMat("LL_Props", new Color(0.28f, 0.18f, 0.10f), 0.30f);
        exitMat = MakeMat("LL_ExitDoor", new Color(0.35f, 0.05f, 0.05f), 0.40f);

        lampMat = MakeMat("LL_Lamp", new Color(1f, 0.9f, 0.7f), 0.2f);
        lampMat.EnableKeyword("_EMISSION");
        if (lampMat.HasProperty("_EmissionColor")) lampMat.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.55f) * 2f);

        fuseMat = MakeMat("LL_Fuse", new Color(0.2f, 1f, 0.6f), 0.8f);
        fuseMat.EnableKeyword("_EMISSION");
        if (fuseMat.HasProperty("_EmissionColor")) fuseMat.SetColor("_EmissionColor", new Color(0.2f, 1f, 0.6f) * 2.5f);

        // Apply real textures when available (colour becomes a tint)
        if (floorTex != null) { floorMat.mainTexture = floorTex; floorMat.color = new Color(0.75f, 0.75f, 0.75f); }
        if (wallTex != null)
        {
            wallMat.mainTexture = wallTex; wallMat.color = new Color(0.7f, 0.7f, 0.7f);
            ceilMat.mainTexture = wallTex; ceilMat.color = new Color(0.5f, 0.5f, 0.5f);
        }
        if (woodTex != null) { propMat.mainTexture = woodTex; propMat.color = new Color(0.8f, 0.8f, 0.8f); }

        EditorUtility.SetDirty(floorMat);
        EditorUtility.SetDirty(wallMat);
        EditorUtility.SetDirty(ceilMat);
        EditorUtility.SetDirty(propMat);
    }

    // Textured materials get a per-object copy whose tiling matches the object's size (1 tile = 2 m)
    static Material Tiled(Material src, Vector3 size)
    {
        if (src.mainTexture == null) return src;
        Material m = new Material(src);
        bool slab = size.y < size.x && size.y < size.z && size.y < 0.5f;     // floor / ceiling
        Vector2 tile = slab
            ? new Vector2(size.x / 2f, size.z / 2f)
            : new Vector2(Mathf.Max(size.x, size.z) / 2f, size.y / 2f);
        m.mainTextureScale = new Vector2(Mathf.Max(0.25f, tile.x), Mathf.Max(0.25f, tile.y));
        return m;
    }

    // ---------- GEOMETRY HELPERS ----------
    static GameObject Box(string name, Vector3 min, Vector3 max, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(root, false);
        go.transform.position = (min + max) / 2f;
        go.transform.localScale = max - min;
        go.GetComponent<Renderer>().sharedMaterial = Tiled(mat, max - min);
        go.isStatic = true;
        return go;
    }

    static GameObject WallZ(string name, float x, float z0, float z1, Material mat, float y0 = 0f, float y1 = H)
    {
        return Box(name, new Vector3(x - T / 2f, y0, z0), new Vector3(x + T / 2f, y1, z1), mat);
    }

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

        // Front wall with a doorway (x from -1 to 1, 2.5 m high) for the exit door
        WallX("Outer_Front_Left", 40f, -10f - e, -1f, wallMat);
        WallX("Outer_Front_Right", 40f, 1f, 10f + e, wallMat);
        WallX("Outer_Front_Lintel", 40f, -1f, 1f, wallMat, 2.5f, H);

        // The exit door itself (slides up when opened) - must NOT be static
        GameObject door = Box("ExitDoor", new Vector3(-1f, 0f, 40f - T / 2f), new Vector3(1f, 2.5f, 40f + T / 2f), exitMat);
        door.isStatic = false;
        door.AddComponent<ExitDoor>();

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
    }

    // Small walled yard outside the exit: reaching it wins the game
    static void BuildOutside()
    {
        Box("Outside_Floor", new Vector3(-3f, -0.2f, 40f), new Vector3(3f, 0f, 46f), floorMat);
        WallZ("Outside_Wall_L", -3f, 40f, 46f, wallMat);
        WallZ("Outside_Wall_R", 3f, 40f, 46f, wallMat);
        WallX("Outside_Wall_End", 46f, -3f - T / 2f, 3f + T / 2f, wallMat);

        GameObject lg = new GameObject("Outside_Moonlight");
        lg.transform.SetParent(root, false);
        lg.transform.position = new Vector3(0f, 2.8f, 43f);
        Light l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 10f;
        l.intensity = 2f;
        l.color = new Color(0.5f, 0.6f, 1f);
    }

    static void BuildProps()
    {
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

            if (i % 2 == 1) lg.AddComponent<LightFlicker>();
        }
    }

    // ---------- FUSES ----------
    static void BuildFuses()
    {
        // Each fuse sits on a desk (desk top is at y = 0.75)
        Vector3[] positions =
        {
            new Vector3(-8f, 0.95f, 7.5f),     // left classroom 1
            new Vector3(8f, 0.95f, 12.5f),     // right classroom 2
            new Vector3(-5f, 0.95f, 22.5f),    // left classroom 3
            new Vector3(5f, 0.95f, 37.5f),     // right classroom 4
            new Vector3(-8f, 0.95f, 37.5f)     // left classroom 4
        };

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject fuse = new GameObject("Fuse_" + (i + 1));
            fuse.transform.SetParent(root, false);
            fuse.transform.position = positions[i];

            // Generous trigger so the interaction ray hits easily
            SphereCollider sc = fuse.AddComponent<SphereCollider>();
            sc.radius = 0.35f;
            sc.isTrigger = true;

            // Visible model (spins and floats)
            GameObject model = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            model.name = "Model";
            model.transform.SetParent(fuse.transform, false);
            model.transform.localScale = new Vector3(0.08f, 0.12f, 0.08f);
            Object.DestroyImmediate(model.GetComponent<Collider>());
            model.GetComponent<Renderer>().sharedMaterial = fuseMat;

            // Green glow
            GameObject glow = new GameObject("FuseGlow");
            glow.transform.SetParent(fuse.transform, false);
            Light l = glow.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 3f;
            l.intensity = 1.2f;
            l.color = new Color(0.3f, 1f, 0.6f);

            FuseCollectible fc = fuse.AddComponent<FuseCollectible>();
            fc.model = model.transform;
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
    static FirstPersonController BuildPlayer()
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

        PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
        interactor.cam = cam;

        Selection.activeGameObject = player;
        return fpc;
    }

    // ---------- GAME SYSTEMS ----------
    static void BuildGameSystems(FirstPersonController fpc)
    {
        GameObject gmObj = new GameObject("GameManager");
        GameManager gm = gmObj.AddComponent<GameManager>();
        gm.player = fpc;
        gm.fusesRequired = 5;
        gmObj.AddComponent<GameHUD>();
    }
}
