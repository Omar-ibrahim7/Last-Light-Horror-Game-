using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Last Light - one-click scene builder (Editor only). Version 7.
/// Menu: Last Light > 1 - Build Scene
/// Builds the whole game: school, fuses, batteries, story notes, lockers, the Caretaker (stalker),
/// restrooms, janitor room, reception, exit door, atmosphere, first-person player with flashlight,
/// interaction system, GameManager, HUD, procedural audio, post-processing, particles and the intro cutscene.
/// If textures named floor / wall / wood (.jpg or .png) exist in Assets/Textures they are applied.
/// Safe to run again: it deletes the previous version first.
/// </summary>
public static class LastLightSceneBuilder
{
    const float H = 3f;      // wall height
    const float T = 0.2f;    // wall thickness

    internal static Material floorMat, wallMat, ceilMat, propMat, exitMat, lampMat, fuseMat;
    internal static Material lockerMat, ventMat, stalkerMat, eyesMat, batteryMat, paperMat;
    internal static Material monsterSkinMat, monsterFungusMat, bookMat, matMat, boardMat, rimMat;
    internal static Material tileMat, porcelainMat, mirrorMat, stallMat, crateMat, shelfMat, screenMat, signMat, bucketMat, particleMat;
    internal static Texture2D floorTex, wallTex, woodTex;
    internal static Transform root;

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
        BuildCourtyard();
        BuildProps();
        BuildRooms();
        BuildSouthWing();
        BuildLights();
        BuildFuses();
        BuildBatteries();
        BuildNotes();
        BuildLockers();
        LastLightUpperFloor.Build();
        BuildStalker();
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
    internal static Texture2D FindTex(string baseName)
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

    internal static Material MakeMat(string name, Color color, float smoothness)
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

    static void SetEmission(Material m, Color c)
    {
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c);
    }

    static void CreateMaterials()
    {
        floorMat = MakeMat("LL_Floor", new Color(0.20f, 0.17f, 0.14f), 0.65f);   // shiny, slightly wet floor
        wallMat = MakeMat("LL_Wall", new Color(0.36f, 0.40f, 0.34f), 0.10f);     // matte walls
        ceilMat = MakeMat("LL_Ceiling", new Color(0.25f, 0.25f, 0.25f), 0.05f);
        propMat = MakeMat("LL_Props", new Color(0.28f, 0.18f, 0.10f), 0.30f);
        exitMat = MakeMat("LL_ExitDoor", new Color(0.35f, 0.05f, 0.05f), 0.40f);
        lockerMat = MakeMat("LL_Locker", new Color(0.18f, 0.28f, 0.30f), 0.55f); // shiny metal
        ventMat = MakeMat("LL_LockerVent", new Color(0.02f, 0.02f, 0.02f), 0.1f);
        paperMat = MakeMat("LL_Paper", new Color(0.85f, 0.80f, 0.62f), 0.1f);

        lampMat = MakeMat("LL_Lamp", new Color(1f, 0.9f, 0.7f), 0.2f);
        SetEmission(lampMat, new Color(1f, 0.85f, 0.55f) * 2f);

        fuseMat = MakeMat("LL_Fuse", new Color(0.2f, 1f, 0.6f), 0.8f);
        SetEmission(fuseMat, new Color(0.2f, 1f, 0.6f) * 2.5f);

        batteryMat = MakeMat("LL_Battery", new Color(1f, 0.6f, 0.1f), 0.8f);
        SetEmission(batteryMat, new Color(1f, 0.55f, 0.1f) * 2f);

        stalkerMat = MakeMat("LL_Stalker", new Color(0.02f, 0.02f, 0.02f), 0.2f);
        eyesMat = MakeMat("LL_StalkerEyes", new Color(1f, 0.05f, 0.05f), 0.5f);
        SetEmission(eyesMat, new Color(1f, 0.05f, 0.05f) * 4f);

        tileMat = MakeMat("LL_Tile", new Color(0.55f, 0.6f, 0.58f), 0.85f);
        porcelainMat = MakeMat("LL_Porcelain", new Color(0.8f, 0.82f, 0.8f), 0.9f);
        mirrorMat = MakeMat("LL_Mirror", new Color(0.12f, 0.16f, 0.2f), 1f);
        stallMat = MakeMat("LL_Stall", new Color(0.3f, 0.4f, 0.42f), 0.4f);
        crateMat = MakeMat("LL_Crate", new Color(0.35f, 0.25f, 0.14f), 0.1f);
        shelfMat = MakeMat("LL_Shelf", new Color(0.15f, 0.16f, 0.17f), 0.5f);
        bucketMat = MakeMat("LL_Bucket", new Color(0.8f, 0.65f, 0.1f), 0.4f);
        screenMat = MakeMat("LL_Screen", new Color(0.1f, 0.3f, 0.6f), 0.3f);
        SetEmission(screenMat, new Color(0.2f, 0.5f, 1f) * 1.5f);
        signMat = MakeMat("LL_ExitSign", new Color(0.1f, 0.8f, 0.3f), 0.3f);
        SetEmission(signMat, new Color(0.1f, 1f, 0.3f) * 3f);

        bookMat = MakeMat("LL_Books", new Color(0.28f, 0.14f, 0.1f), 0.15f);
        matMat = MakeMat("LL_GymMat", new Color(0.12f, 0.2f, 0.45f), 0.3f);
        boardMat = MakeMat("LL_Backboard", new Color(0.75f, 0.75f, 0.78f), 0.5f);
        rimMat = MakeMat("LL_Rim", new Color(0.9f, 0.35f, 0.1f), 0.4f);
        monsterSkinMat = MakeMat("LL_MonsterSkin", new Color(0.13f, 0.11f, 0.10f), 0.25f);
        monsterFungusMat = MakeMat("LL_MonsterFungus", new Color(0.5f, 0.1f, 0.07f), 0.4f);
        SetEmission(monsterFungusMat, new Color(0.35f, 0.04f, 0.02f) * 1.5f);

        // Custom shader materials for the pickups and particles (fall back to the plain materials above)
        Material customFuse = MakeGlowMat("LL_Fuse", new Color(0.2f, 1f, 0.6f));
        if (customFuse != null) fuseMat = customFuse;
        Material customBattery = MakeGlowMat("LL_Battery", new Color(1f, 0.6f, 0.1f));
        if (customBattery != null) batteryMat = customBattery;
        particleMat = MakeParticleMat();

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
    internal static Material Tiled(Material src, Vector3 size)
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
    internal static GameObject Box(string name, Vector3 min, Vector3 max, Material mat)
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

    internal static GameObject WallZ(string name, float x, float z0, float z1, Material mat, float y0 = 0f, float y1 = H)
    {
        return Box(name, new Vector3(x - T / 2f, y0, z0), new Vector3(x + T / 2f, y1, z1), mat);
    }

    internal static GameObject WallX(string name, float z, float x0, float x1, Material mat, float y0 = 0f, float y1 = H)
    {
        return Box(name, new Vector3(x0, y0, z - T / 2f), new Vector3(x1, y1, z + T / 2f), mat);
    }

    // A primitive child of a parent with no collider (visual only)
    internal static GameObject Visual(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = localScale;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    // ---------- LEVEL ----------
    static void BuildFloorAndCeiling()
    {
        Box("Floor", new Vector3(-10f, -0.2f, 0f), new Vector3(10f, 0f, 40f), floorMat);
        // The ceiling of the main corridor level is built by LastLightUpperFloor.BuildSlab (it leaves the stairwell holes open)
    }

    static void BuildWalls()
    {
        float e = T / 2f;

        WallZ("Outer_Left", -10f, -e, 40f + e, wallMat);
        WallZ("Outer_Right", 10f, -e, 40f + e, wallMat);
        // Back wall with an open archway (x from -1 to 1) leading to the south wing
        WallX("Outer_Back_Left", 0f, -10f - e, -1f, wallMat);
        WallX("Outer_Back_Right", 0f, 1f, 10f + e, wallMat);
        WallX("Outer_Back_Lintel", 0f, -1f, 1f, wallMat, 2.5f, H);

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

        foreach (float z in new[] { 10f, 20f, 30f })
        {
            WallX("Divider_Left", z, -10f, -2f, wallMat);
            WallX("Divider_Right", z, 2f, 10f, wallMat);
        }
    }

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
                if (IsSpecialRoom(side, i)) continue;        // restrooms and the janitor room have no desks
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

    // ---------- PICKUPS ----------
    // A pickup = empty parent with a trigger sphere (easy to aim at) + visible "Model" child + glow light
    internal static GameObject MakePickup(string name, Vector3 pos, PrimitiveType type, Vector3 modelScale, Material mat, Color glow)
    {
        GameObject p = new GameObject(name);
        p.transform.SetParent(root, false);
        p.transform.position = pos;

        SphereCollider sc = p.AddComponent<SphereCollider>();
        sc.radius = 0.35f;
        sc.isTrigger = true;

        Visual(type, "Model", p.transform, Vector3.zero, modelScale, mat);

        GameObject glowObj = new GameObject("Glow");
        glowObj.transform.SetParent(p.transform, false);
        Light l = glowObj.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 3f;
        l.intensity = 1.2f;
        l.color = glow;
        return p;
    }

    static void BuildFuses()
    {
        Vector3[] positions =
        {
            new Vector3(-8f, 0.95f, 7.5f),     // left classroom 1
            new Vector3(5f, 0.95f, 37.5f),     // janitor room workbench
            new Vector3(-8.1f, 0.95f, -9f),    // library reading table (south wing)
            new Vector3(7.8f, 1.2f, -18f)      // gym vaulting box (south wing)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject f = MakePickup("Fuse_" + (i + 1), positions[i], PrimitiveType.Cylinder, new Vector3(0.08f, 0.12f, 0.08f), fuseMat, new Color(0.3f, 1f, 0.6f));
            FuseCollectible fc = f.AddComponent<FuseCollectible>();
            fc.model = f.transform.Find("Model");
        }
    }

    static void BuildBatteries()
    {
        Vector3[] positions =
        {
            new Vector3(5f, 0.95f, 2.5f),      // right classroom 1
            new Vector3(-8f, 0.95f, 22.5f),    // left classroom 3
            new Vector3(-8.1f, 0.95f, -15f),   // library reading table 2 (south wing)
            new Vector3(2.45f, 0.6f, -8.25f)   // gym bench (south wing)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject b = MakePickup("Battery_" + (i + 1), positions[i], PrimitiveType.Cube, new Vector3(0.1f, 0.16f, 0.1f), batteryMat, new Color(1f, 0.6f, 0.2f));
            BatteryPickup bp = b.AddComponent<BatteryPickup>();
            bp.model = b.transform.Find("Model");
        }
    }

    // ---------- STORY NOTES ----------
    static void BuildNotes()
    {
        Vector3[] positions =
        {
            new Vector3(8f, 0.77f, 2.5f),
            new Vector3(-8f, 0.77f, 2.5f),
            new Vector3(5f, 0.77f, 17.5f),
            new Vector3(-8f, 0.77f, 27.5f),
            new Vector3(8f, 0.77f, 32.5f)
        };

        string[] titles =
        {
            "OPEN DAY - VISITOR INFORMATION",
            "LOCKDOWN LOG",
            "MAINTENANCE MEMO",
            "SCRATCHED INTO A DESK",
            "THE LAST PAGE"
        };

        string[] bodies =
        {
            "Welcome to Last Light High School Open Day! Doors are open from 8:00 AM to 4:00 PM. Please sign in at reception.\n\nVentilation maintenance is underway at the main entrance. If you notice a sweet smell, please move along quickly.\n\n- Administration",
            "07:52 - Vent sensor 3 detects unknown spores.\n07:58 - Automatic lockdown: all exits sealed, main power cut.\n08:03 - Visitors collapsed in the entrance hall. Cause unknown.\n08:20 - Something is moving in the corridors. It clicks. It does not see us.",
            "The exit lock runs on seven fuses. They were pulled out during the lockdown and hidden around the school: downstairs, the library and the gym, and upstairs, the labs and the offices.\n\nWithout all seven, the front door stays dead. Check every room.",
            "LOCKERS ARE SAFE.\n\nIt is blind. The spores took its eyes long ago. If you stay silent, it walks right past.\n\nHold C to creep. Do not let it stand next to you for long.",
            "The Listener was a student, once. He breathed the spores on his first day, and the school never let him leave. All he has left is the click.\n\nYou breathed them too, in the entrance hall. That is why you slept. If you are reading this, you are close. Find the fuses. Open the door. Do not make a sound."
        };

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject n = new GameObject("Note_" + (i + 1));
            n.transform.SetParent(root, false);
            n.transform.position = positions[i];

            SphereCollider sc = n.AddComponent<SphereCollider>();
            sc.radius = 0.4f;
            sc.isTrigger = true;

            GameObject paper = Visual(PrimitiveType.Cube, "Paper", n.transform, new Vector3(0f, -0.005f, 0f), new Vector3(0.32f, 0.01f, 0.22f), paperMat);
            paper.transform.localRotation = Quaternion.Euler(0f, 20f + i * 37f, 0f);

            StoryNote sn = n.AddComponent<StoryNote>();
            sn.title = titles[i];
            sn.body = bodies[i];
        }
    }

    // ---------- LOCKERS ----------
    static void BuildLockers()
    {
        Vector2[] spots =
        {
            new Vector2(-1.45f, 10f),
            new Vector2(1.45f, 20f),
            new Vector2(-1.45f, 30f),
            new Vector2(1.45f, 2.5f),
            new Vector2(-1.45f, 38f),
            new Vector2(-1.45f, -5f),
            new Vector2(1.45f, -18f),
            new Vector2(-1.45f, -22f)
        };

        foreach (Vector2 s in spots)
        {
            float x = s.x;
            float z = s.y;
            float dir = -Mathf.Sign(x);            // door faces the corridor centre

            GameObject locker = Box("Locker", new Vector3(x - 0.45f, 0f, z - 0.45f), new Vector3(x + 0.45f, 2f, z + 0.45f), lockerMat);
            locker.isStatic = false;
            HidingSpot hs = locker.AddComponent<HidingSpot>();
            hs.facing = new Vector3(dir, 0f, 0f);

            // Dark vent slits on the door (visual only)
            float frontX = x + dir * 0.45f;
            float x0 = Mathf.Min(frontX, frontX + dir * 0.02f);
            float x1 = Mathf.Max(frontX, frontX + dir * 0.02f);
            GameObject vent = Box("Locker_Vent", new Vector3(x0, 1.5f, z - 0.25f), new Vector3(x1, 1.8f, z + 0.25f), ventMat);
            Object.DestroyImmediate(vent.GetComponent<Collider>());
        }
    }

    // ---------- THE LISTENER (blind, fungus-headed creature that hunts by sound) ----------
    static void BuildStalker()
    {
        GameObject m = new GameObject("Stalker_Listener");
        m.transform.SetParent(root, false);
        m.transform.position = new Vector3(0f, 0.05f, -16f);       // starts deep in the south wing

        // Legs
        foreach (float sgn in new[] { -1f, 1f })
            Visual(PrimitiveType.Cylinder, "Leg", m.transform, new Vector3(sgn * 0.15f, 0.45f, 0f), new Vector3(0.16f, 0.45f, 0.16f), monsterSkinMat);

        // Upper body pivot (leans forward, animated by StalkerAI)
        GameObject bodyPivot = new GameObject("Body");
        bodyPivot.transform.SetParent(m.transform, false);
        bodyPivot.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        bodyPivot.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

        Visual(PrimitiveType.Capsule, "Torso", bodyPivot.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.5f, 0.4f), monsterSkinMat);

        // Fungus spikes growing out of the back and shoulders
        for (int k = 0; k < 4; k++)
        {
            GameObject spike = Visual(PrimitiveType.Cube, "Spike", bodyPivot.transform, new Vector3((k % 2 == 0 ? -0.12f : 0.12f), 0.15f + k * 0.14f, -0.22f), new Vector3(0.06f, 0.06f, 0.22f), monsterFungusMat);
            spike.transform.localRotation = Quaternion.Euler(-25f - k * 6f, (k % 2 == 0 ? -12f : 12f), 0f);
        }

        // Long arms hanging from the shoulders (pivots at the shoulders so they can swing)
        Transform[] arms = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            float sgn = i == 0 ? -1f : 1f;
            GameObject pivot = new GameObject(i == 0 ? "Arm_L" : "Arm_R");
            pivot.transform.SetParent(bodyPivot.transform, false);
            pivot.transform.localPosition = new Vector3(sgn * 0.32f, 0.5f, 0.05f);
            Visual(PrimitiveType.Cylinder, "Arm", pivot.transform, new Vector3(0f, -0.4f, 0f), new Vector3(0.08f, 0.45f, 0.08f), monsterSkinMat);
            Visual(PrimitiveType.Sphere, "Hand", pivot.transform, new Vector3(0f, -0.72f, 0f), new Vector3(0.11f, 0.13f, 0.09f), monsterSkinMat);
            for (int c = -1; c <= 1; c++)
            {
                GameObject claw = Visual(PrimitiveType.Cylinder, "Claw", pivot.transform, new Vector3(c * 0.035f, -0.82f, 0.01f), new Vector3(0.015f, 0.07f, 0.015f), monsterFungusMat);
                claw.transform.localRotation = Quaternion.Euler(0f, 0f, c * 10f);
            }
            arms[i] = pivot.transform;
        }

        // Head: a fleshy bulb ringed with fungus petals. It has no eyes: it is blind.
        GameObject headPivot = new GameObject("Head");
        headPivot.transform.SetParent(bodyPivot.transform, false);
        headPivot.transform.localPosition = new Vector3(0f, 0.85f, 0.2f);

        Visual(PrimitiveType.Sphere, "Head_Bulb", headPivot.transform, Vector3.zero, new Vector3(0.34f, 0.3f, 0.36f), monsterFungusMat);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f;
            GameObject petal = Visual(PrimitiveType.Cube, "Petal", headPivot.transform,
                new Vector3(Mathf.Sin(a) * 0.2f, 0.03f, Mathf.Cos(a) * 0.2f), new Vector3(0.13f, 0.04f, 0.22f), monsterFungusMat);
            petal.transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f) * Quaternion.Euler(-35f, 0f, 0f);
        }

        // Faint red spore glow so it can be spotted in the dark when close
        GameObject glow = new GameObject("SporeGlow");
        glow.transform.SetParent(headPivot.transform, false);
        Light gl = glow.AddComponent<Light>();
        gl.type = LightType.Point;
        gl.range = 3f;
        gl.intensity = 0.6f;
        gl.color = new Color(1f, 0.35f, 0.15f);

        // Waypoints: main corridor, two points inside every classroom, south-wing corridor, library and gym
        GameObject wpRoot = new GameObject("Waypoints");
        wpRoot.transform.SetParent(root, false);
        List<Transform> wps = new List<Transform>();

        foreach (float z in new[] { 5f, 10f, 15f, 20f, 25f, 30f, 35f, 38f })
            wps.Add(MakeWaypoint(wpRoot.transform, new Vector3(0f, 0.05f, z)));

        foreach (float side in new[] { -1f, 1f })
        {
            foreach (float zc in new[] { 5f, 15f, 25f, 35f })
            {
                wps.Add(MakeWaypoint(wpRoot.transform, new Vector3(side * 3f, 0.05f, zc)));
                wps.Add(MakeWaypoint(wpRoot.transform, new Vector3(side * 6.5f, 0.05f, zc)));
            }

            // south wing: library (left) and gym (right)
            wps.Add(MakeWaypoint(wpRoot.transform, new Vector3(side * 3f, 0.05f, -12f)));
            wps.Add(MakeWaypoint(wpRoot.transform, new Vector3(side * 5.5f, 0.05f, -12f)));
            wps.Add(MakeWaypoint(wpRoot.transform, new Vector3(side * 5.5f, 0.05f, -6f)));
            wps.Add(MakeWaypoint(wpRoot.transform, new Vector3(side * 5.5f, 0.05f, -18f)));
        }

        foreach (float z in new[] { -4f, -8f, -12f, -16f, -20f, -22.5f })
            wps.Add(MakeWaypoint(wpRoot.transform, new Vector3(0f, 0.05f, z)));

        LastLightUpperFloor.AddWaypoints(wpRoot.transform, wps);

        StalkerAI ai = m.AddComponent<StalkerAI>();
        ai.waypoints = wps.ToArray();
        ai.body = bodyPivot.transform;
        ai.head = headPivot.transform;
        ai.armLeft = arms[0];
        ai.armRight = arms[1];

        // If free animated character files (Mixamo) are in Assets/Models/Monster, use them instead
        Animator modelAnim = TryAttachMonsterModel(m);
        if (modelAnim != null)
        {
            ai.body = null;
            ai.head = null;
            ai.armLeft = null;
            ai.armRight = null;
            ai.animator = modelAnim;
        }
    }

    internal static Transform MakeWaypoint(Transform parent, Vector3 pos)
    {
        GameObject w = new GameObject("WP");
        w.transform.SetParent(parent, false);
        w.transform.position = pos;
        return w.transform;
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

    // ---------- NEW IN DAY 4: RESTROOMS, JANITOR ROOM, RECEPTION ----------
    // Rooms that are not classrooms: left room 2 (restroom), right room 3 (restroom), right room 4 (janitor)
    static bool IsSpecialRoom(float side, int i)
    {
        return (side < 0f && i == 1) || (side > 0f && i == 2) || (side > 0f && i == 3);
    }

    // Box with x measured as a distance from the corridor centre, mirrored by "side" (-1 left, +1 right)
    internal static GameObject RBox(string name, float side, float xa, float xb, float y0, float y1, float z0, float z1, Material mat)
    {
        float xmin = Mathf.Min(side * xa, side * xb);
        float xmax = Mathf.Max(side * xa, side * xb);
        return Box(name, new Vector3(xmin, y0, z0), new Vector3(xmax, y1, z1), mat);
    }

    static void BuildRooms()
    {
        BuildRestroom(-1f, 15f);     // left room 2
        BuildRestroom(1f, 25f);      // right room 3
        BuildJanitorRoom(1f, 35f);   // right room 4
        BuildReception();
        BuildExitSign();
    }

    internal static void RoomLight(string name, Vector3 pos, Color color, float intensity, float range, bool flicker)
    {
        GameObject lg = new GameObject(name);
        lg.transform.SetParent(root, false);
        lg.transform.position = pos;
        Light l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = range;
        l.intensity = intensity;
        l.color = color;
        l.shadows = LightShadows.None;
        if (flicker)
        {
            LightFlicker lf = lg.AddComponent<LightFlicker>();
            lf.dropoutChance = 0.03f;
        }
    }

    static void BuildRestroom(float s, float zc)
    {
        // Shiny tiled floor (a thin slab on top of the main floor)
        RBox("Restroom_Tiles", s, 2.1f, 9.9f, 0f, 0.01f, zc - 4.9f, zc + 4.9f, tileMat);

        // Three toilet stalls along the outer wall: 4 partitions, doors on stalls 1 and 3 (stall 2 stays open)
        float[] parts = { -4.6f, -3.6f, -2.6f, -1.6f };
        foreach (float dz in parts)
            RBox("Stall_Partition", s, 8.0f, 9.9f, 0.15f, 1.9f, zc + dz - 0.025f, zc + dz + 0.025f, stallMat);

        for (int i = 0; i < 3; i++)
        {
            float zStart = zc + parts[i];
            float zEnd = zc + parts[i + 1];
            float zMid = (zStart + zEnd) / 2f;

            if (i != 1)
                RBox("Stall_Door", s, 7.97f, 8.03f, 0.2f, 1.8f, zStart + 0.05f, zEnd - 0.05f, stallMat);

            RBox("Toilet_Base", s, 9.1f, 9.8f, 0f, 0.4f, zMid - 0.2f, zMid + 0.2f, porcelainMat);
            RBox("Toilet_Tank", s, 9.65f, 9.85f, 0.4f, 0.9f, zMid - 0.18f, zMid + 0.18f, porcelainMat);
        }

        // Sink counter against the divider wall, with a mirror above it
        RBox("Sink_Cabinet", s, 3.5f, 8.0f, 0f, 0.85f, zc + 4.2f, zc + 4.9f, stallMat);
        RBox("Sink_Top", s, 3.45f, 8.05f, 0.85f, 0.9f, zc + 4.15f, zc + 4.9f, porcelainMat);
        RBox("Mirror", s, 3.7f, 7.8f, 1.2f, 2.3f, zc + 4.88f, zc + 4.9f, mirrorMat);

        // Cold green flickering light
        RoomLight("Restroom_Light", new Vector3(s * 5.5f, 2.7f, zc), new Color(0.7f, 1f, 0.8f), 1.3f, 7f, true);
    }

    static void BuildJanitorRoom(float s, float zc)
    {
        // Workbenches where the fuse and the last note lie
        RBox("Workbench", s, 4.4f, 5.6f, 0f, 0.75f, 37.1f, 37.9f, propMat);
        RBox("Workbench", s, 7.4f, 8.6f, 0f, 0.75f, 32.1f, 32.9f, propMat);

        // Two metal shelving units against the outer wall, with crates on the shelves
        foreach (float z0 in new[] { 31f, 36f })
        {
            float z1 = z0 + 3f;
            foreach (float y in new[] { 0.4f, 1.0f, 1.6f, 2.2f })
                RBox("Shelf_Plank", s, 9.0f, 9.8f, y, y + 0.05f, z0, z1, shelfMat);

            foreach (float pz in new[] { z0, z1 - 0.06f })
            {
                RBox("Shelf_Post", s, 9.0f, 9.06f, 0f, 2.3f, pz, pz + 0.06f, shelfMat);
                RBox("Shelf_Post", s, 9.74f, 9.8f, 0f, 2.3f, pz, pz + 0.06f, shelfMat);
            }

            RBox("Shelf_Crate", s, 9.2f, 9.6f, 0.45f, 0.8f, z0 + 0.3f, z0 + 0.8f, crateMat);
            RBox("Shelf_Crate", s, 9.2f, 9.6f, 1.05f, 1.4f, z0 + 1.6f, z0 + 2.2f, crateMat);
            RBox("Shelf_Crate", s, 9.2f, 9.6f, 1.65f, 1.95f, z0 + 0.9f, z0 + 1.4f, crateMat);
        }

        // Crates piled on the floor (the z = 35 walkway stays free for the stalker)
        RBox("Crate", s, 3.0f, 3.8f, 0f, 0.6f, 30.3f, 31.1f, crateMat);
        RBox("Crate", s, 3.9f, 4.5f, 0f, 0.45f, 30.3f, 30.9f, crateMat);
        RBox("Crate", s, 3.3f, 3.9f, 0.6f, 1.0f, 30.4f, 30.9f, crateMat);
        RBox("Crate", s, 6.0f, 7.0f, 0f, 0.8f, 38.9f, 39.7f, crateMat);

        // Mop bucket and mop
        GameObject bucket = Visual(PrimitiveType.Cylinder, "Mop_Bucket", root, new Vector3(s * 7.4f, 0.25f, 38.4f), new Vector3(0.4f, 0.25f, 0.4f), bucketMat);
        GameObject mop = Visual(PrimitiveType.Cylinder, "Mop", root, new Vector3(s * 7.4f, 0.8f, 38.4f), new Vector3(0.04f, 0.7f, 0.04f), crateMat);
        mop.transform.localRotation = Quaternion.Euler(0f, 0f, 14f);

        RoomLight("Janitor_Light", new Vector3(s * 6f, 2.7f, zc), new Color(1f, 0.8f, 0.45f), 1.0f, 7f, true);
    }

    static void BuildReception()
    {
        // Reception counter against the left corridor wall, near the start
        Box("Reception_Counter", new Vector3(-1.9f, 0f, 6.3f), new Vector3(-1.0f, 1.1f, 7.9f), propMat);
        Box("Reception_Top", new Vector3(-1.95f, 1.1f, 6.25f), new Vector3(-0.9f, 1.15f, 7.95f), shelfMat);

        GameObject monitor = Box("Reception_Monitor", new Vector3(-1.62f, 1.15f, 6.8f), new Vector3(-1.57f, 1.5f, 7.3f), screenMat);
        Object.DestroyImmediate(monitor.GetComponent<Collider>());
        Box("Reception_Monitor_Base", new Vector3(-1.75f, 1.15f, 6.95f), new Vector3(-1.6f, 1.2f, 7.15f), shelfMat);

        RoomLight("Reception_Glow", new Vector3(-1.3f, 1.45f, 7.05f), new Color(0.4f, 0.6f, 1f), 0.7f, 3.5f, true);
    }

    static void BuildExitSign()
    {
        GameObject sign = Box("Exit_Sign", new Vector3(-0.5f, 2.6f, 39.8f), new Vector3(0.5f, 2.8f, 39.9f), signMat);
        Object.DestroyImmediate(sign.GetComponent<Collider>());
        RoomLight("Exit_Sign_Glow", new Vector3(0f, 2.5f, 39.4f), new Color(0.2f, 1f, 0.4f), 0.8f, 4f, false);
    }

    // Custom-shader material (falls back to a plain emissive URP material when the shader is missing)
    internal static Material MakeGlowMat(string name, Color color)
    {
        Shader s = Shader.Find("LastLight/PulseDissolve");
        if (s == null || !s.isSupported)
        {
            Debug.LogWarning("Last Light: shader LastLight/PulseDissolve not found, using a plain material for " + name);
            return null;
        }

        Material m = new Material(s) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetColor("_EdgeColor", Color.Lerp(color, Color.white, 0.5f));

        string path = "Assets/Materials/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    internal static Material MakeParticleMat()
    {
        Shader s = Shader.Find("LastLight/SoftParticle");
        if (s == null || !s.isSupported)
        {
            Debug.LogWarning("Last Light: shader LastLight/SoftParticle not found, particles are disabled.");
            return null;
        }

        Material m = new Material(s) { name = "LL_Particle" };
        string path = "Assets/Materials/LL_Particle.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // ---------- NEW IN DAY 5: SOUTH WING (library + gym) ----------
    // Reached through the archway behind the start position. A second corridor (z from 0 to -24)
    // with a big library on the left and a gym on the right.
    static void BuildSouthWing()
    {
        float e = T / 2f;

        Box("Wing_Floor", new Vector3(-10f, -0.2f, -24f), new Vector3(10f, 0f, 0f), floorMat);
        Box("Wing_Ceiling", new Vector3(-10f, H, -24f), new Vector3(10f, H + 0.2f, 0f), ceilMat);

        WallZ("Wing_Outer_Left", -10f, -24f - e, 0f, wallMat);
        WallZ("Wing_Outer_Right", 10f, -24f - e, 0f, wallMat);
        WallX("Wing_Outer_End", -24f, -10f - e, 10f + e, wallMat);

        // Corridor walls with one doorway (z = -12) to the library and one to the gym
        foreach (float x in new[] { -2f, 2f })
        {
            WallZ("Wing_Corridor_Wall", x, -24f, -12.8f, wallMat);
            WallZ("Wing_Door_Lintel", x, -12.8f, -11.2f, wallMat, 2.4f, H);
            WallZ("Wing_Corridor_Wall", x, -11.2f, 0f, wallMat);
        }

        // Corridor lamps
        foreach (float z in new[] { -6f, -18f })
        {
            Box("Lamp_Fixture", new Vector3(-0.4f, 2.9f, z - 0.15f), new Vector3(0.4f, 3f, z + 0.15f), lampMat);
            RoomLight("Wing_Corridor_Light", new Vector3(0f, 2.7f, z), new Color(1f, 0.85f, 0.6f), 1.5f, 9f, z < -10f);
        }

        // ---- Library (left): bookshelves along the walls, two reading tables ----
        foreach (float[] r in new[] { new[] { -22f, -15f }, new[] { -9f, -2f } })
        {
            RBox("Bookshelf", -1f, 9.4f, 9.95f, 0f, 2.4f, r[0], r[1], bookMat);
            foreach (float y in new[] { 0.55f, 1.05f, 1.55f, 2.05f })
                RBox("Bookshelf_Plank", -1f, 9.3f, 9.95f, y, y + 0.05f, r[0], r[1], shelfMat);
        }
        Box("Bookshelf_Back", new Vector3(-9.5f, 0f, -23.9f), new Vector3(-3.5f, 2.4f, -23.5f), bookMat);
        foreach (float y in new[] { 0.55f, 1.05f, 1.55f, 2.05f })
            Box("Bookshelf_Plank", new Vector3(-9.5f, y, -23.9f), new Vector3(-3.5f, y + 0.05f, -23.4f), shelfMat);

        RBox("Reading_Table", -1f, 7.4f, 8.8f, 0f, 0.75f, -9.6f, -8.4f, propMat);      // fuse 6 lies here
        RBox("Reading_Table", -1f, 7.4f, 8.8f, 0f, 0.75f, -15.6f, -14.4f, propMat);    // a battery lies here
        RoomLight("Library_Light", new Vector3(-6f, 2.7f, -12f), new Color(1f, 0.8f, 0.5f), 1.1f, 9f, true);

        // ---- Gym (right): bleachers, mats, vaulting box, basketball hoop ----
        RBox("Bleacher_1", 1f, 8.4f, 9.9f, 0f, 0.4f, -21f, -3f, propMat);
        RBox("Bleacher_2", 1f, 8.9f, 9.9f, 0.4f, 0.8f, -21f, -3f, propMat);
        RBox("Bleacher_3", 1f, 9.4f, 9.9f, 0.8f, 1.2f, -21f, -3f, propMat);
        RBox("Gym_Mat", 1f, 3.5f, 7.5f, 0f, 0.04f, -20f, -16f, matMat);
        RBox("Gym_Mat", 1f, 3.5f, 7.5f, 0f, 0.04f, -8f, -4f, matMat);
        RBox("Vault_Box", 1f, 7.2f, 8.4f, 0f, 1.0f, -18.4f, -17.6f, crateMat);          // fuse 7 lies here
        RBox("Gym_Bench", 1f, 2.15f, 2.75f, 0f, 0.45f, -9f, -7.5f, crateMat);           // a battery lies here
        Box("Hoop_Backboard", new Vector3(5f, 1.9f, -23.9f), new Vector3(6.8f, 2.8f, -23.85f), boardMat);
        Box("Hoop_Rim", new Vector3(5.5f, 2.2f, -23.85f), new Vector3(6.3f, 2.25f, -23.4f), rimMat);
        RoomLight("Gym_Light", new Vector3(6f, 2.7f, -12f), new Color(0.8f, 0.9f, 1f), 1.1f, 10f, true);
    }

    // ---------- NEW IN DAY 6: COURTYARD, BUILDING EXTERIORS, SUN ----------
    static List<Light> nightLights = new List<Light>();
    static Light sunLight;
    internal static Material grassMat, pathMat, buildingMat, roofMat, glassMat, litWindowMat, trunkMat, leafMat, waterMat, fenceMat, doorMat;

    static void BuildCourtyard()
    {
        nightLights.Clear();

        grassMat = MakeMat("LL_Grass", new Color(0.22f, 0.38f, 0.15f), 0.05f);
        pathMat = MakeMat("LL_Path", new Color(0.55f, 0.52f, 0.47f), 0.2f);
        buildingMat = MakeMat("LL_Building", new Color(0.66f, 0.58f, 0.46f), 0.1f);
        roofMat = MakeMat("LL_Roof", new Color(0.25f, 0.2f, 0.2f), 0.15f);
        glassMat = MakeMat("LL_Glass", new Color(0.05f, 0.09f, 0.12f), 0.9f);
        litWindowMat = MakeMat("LL_LitWindow", new Color(0.9f, 0.75f, 0.4f), 0.3f);
        SetEmission(litWindowMat, new Color(1f, 0.75f, 0.35f) * 1.6f);
        trunkMat = MakeMat("LL_Trunk", new Color(0.25f, 0.17f, 0.1f), 0.05f);
        leafMat = MakeMat("LL_Leaves", new Color(0.12f, 0.3f, 0.1f), 0.05f);
        waterMat = MakeMat("LL_Water", new Color(0.2f, 0.4f, 0.55f), 0.95f);
        fenceMat = MakeMat("LL_Fence", new Color(0.16f, 0.16f, 0.18f), 0.4f);
        doorMat = MakeMat("LL_BuildingDoor", new Color(0.3f, 0.12f, 0.1f), 0.3f);

        // ---- the sun (a directional light, switched on in the morning, off at night) ----
        GameObject sunObj = new GameObject("Sun");
        sunObj.transform.SetParent(root, false);
        sunObj.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
        sunLight = sunObj.AddComponent<Light>();
        sunLight.type = LightType.Directional;
        sunLight.intensity = 1.3f;
        sunLight.color = new Color(1f, 0.96f, 0.85f);
        sunLight.shadows = LightShadows.Hard;
        sunLight.enabled = false;

        // ---- ground, paths and the fence around the courtyard (x -38..38, z 40..98) ----
        Box("Courtyard_Grass", new Vector3(-60f, -0.2f, 40f), new Vector3(60f, 0f, 120f), grassMat);
        Box("Courtyard_Path", new Vector3(-3f, 0f, 40f), new Vector3(3f, 0.03f, 98f), pathMat);
        Box("Courtyard_CrossPath", new Vector3(-34f, 0f, 60f), new Vector3(34f, 0.03f, 64f), pathMat);

        Box("Fence_Left", new Vector3(-38.1f, 0f, 40f), new Vector3(-37.9f, 2.2f, 98.1f), fenceMat);
        Box("Fence_Right", new Vector3(37.9f, 0f, 40f), new Vector3(38.1f, 2.2f, 98.1f), fenceMat);
        Box("Fence_Back_Left", new Vector3(-38f, 0f, 97.9f), new Vector3(-4f, 2.2f, 98.1f), fenceMat);
        Box("Fence_Back_Right", new Vector3(4f, 0f, 97.9f), new Vector3(38f, 2.2f, 98.1f), fenceMat);
        Box("Fence_School_Left", new Vector3(-38f, 0f, 39.9f), new Vector3(-10f, 2.2f, 40.1f), fenceMat);
        Box("Fence_School_Right", new Vector3(10f, 0f, 39.9f), new Vector3(38f, 2.2f, 40.1f), fenceMat);
        Box("Gate_Pillar_L", new Vector3(-4.2f, 0f, 97.5f), new Vector3(-3.2f, 3.2f, 98.5f), buildingMat);
        Box("Gate_Pillar_R", new Vector3(3.2f, 0f, 97.5f), new Vector3(4.2f, 3.2f, 98.5f), buildingMat);
        Box("Gate_Closed", new Vector3(-3.2f, 0f, 97.9f), new Vector3(3.2f, 2.6f, 98.1f), fenceMat);

        // ---- the school's front: upper floor, roof, windows, porch ----
        Box("School_Upper", new Vector3(-10f, 3.2f, -24f), new Vector3(10f, 7f, 0f), wallMat);
        Box("School_Roof", new Vector3(-10.3f, 7f, -24.3f), new Vector3(10.3f, 7.4f, 0.3f), roofMat);
        foreach (float x in new[] { -8f, -5f, -2f, 2f, 5f, 8f })
            Box("School_Window", new Vector3(x - 0.7f, 4.3f, 40.1f), new Vector3(x + 0.7f, 6f, 40.16f), (Mathf.RoundToInt(x) % 2 == 0) ? litWindowMat : glassMat);
        Box("School_Window", new Vector3(-9.5f, 1.2f, 40.1f), new Vector3(-6.5f, 2.4f, 40.16f), glassMat);
        Box("School_Window", new Vector3(7f, 1.2f, 40.1f), new Vector3(9.5f, 2.4f, 40.16f), glassMat);

        Box("Porch_Slab", new Vector3(-4f, 0f, 40.1f), new Vector3(4f, 0.12f, 43.5f), pathMat);
        Box("Porch_Column", new Vector3(-3.9f, 0f, 43f), new Vector3(-3.5f, 3.4f, 43.4f), buildingMat);
        Box("Porch_Column", new Vector3(3.5f, 0f, 43f), new Vector3(3.9f, 3.4f, 43.4f), buildingMat);
        Box("Porch_Canopy", new Vector3(-4.4f, 3.4f, 40.1f), new Vector3(4.4f, 3.7f, 43.9f), roofMat);

        // ---- notice board with the Open Day poster (an interactive note, not counted as a collectible) ----
        Box("Notice_Board", new Vector3(4.4f, 1.2f, 40.1f), new Vector3(6.4f, 2.2f, 40.18f), boardMat);
        GameObject poster = new GameObject("Note_Poster");
        poster.transform.SetParent(root, false);
        poster.transform.position = new Vector3(5.4f, 1.7f, 40.9f);
        SphereCollider psc = poster.AddComponent<SphereCollider>();
        psc.radius = 0.55f;
        psc.isTrigger = true;
        StoryNote pn = poster.AddComponent<StoryNote>();
        pn.title = "OPEN DAY - TODAY!";
        pn.body = "Welcome to Last Light High School!\n\nDoors open 8:00 AM - 4:00 PM.\nFree tours every hour.\n\nNOTICE: Air vent maintenance at the main entrance. Please do not linger near the doors.";
        pn.countsAsCollectible = false;

        // ---- three building exteriors around the courtyard (locked, seen from outside) ----
        BuildExteriorBuilding("Library", -36f, -16f, 50f, 70f, 9f, -16f, 1f, 60f);
        BuildExteriorBuilding("Gym", 16f, 36f, 50f, 70f, 11f, 16f, -1f, 60f);
        BuildExteriorBuilding("Science_Block", 16f, 34f, 78f, 94f, 7f, 16f, -1f, 86f);

        // ---- fountain, flagpole, benches, trees, lamp posts ----
        Box("Fountain_Base", new Vector3(-2.2f, 0f, 59.8f), new Vector3(2.2f, 0.5f, 64.2f), buildingMat);
        Box("Fountain_Water", new Vector3(-1.9f, 0.45f, 60.1f), new Vector3(1.9f, 0.52f, 63.9f), waterMat);
        Box("Fountain_Pillar", new Vector3(-0.25f, 0.5f, 61.75f), new Vector3(0.25f, 2.1f, 62.25f), buildingMat);
        Box("Flagpole", new Vector3(-6.06f, 0f, 51.94f), new Vector3(-5.94f, 10f, 52.06f), shelfMat);
        Box("Flag", new Vector3(-5.94f, 8.6f, 51.99f), new Vector3(-4.3f, 9.9f, 52.01f), rimMat);

        foreach (float z in new[] { 50f, 74f })
        {
            Box("Bench", new Vector3(4.2f, 0.4f, z), new Vector3(4.7f, 0.5f, z + 1.6f), propMat);
            Box("Bench_Back", new Vector3(4.65f, 0.5f, z), new Vector3(4.72f, 1f, z + 1.6f), propMat);
            Box("Bench", new Vector3(-4.7f, 0.4f, z), new Vector3(-4.2f, 0.5f, z + 1.6f), propMat);
            Box("Bench_Back", new Vector3(-4.72f, 0.5f, z), new Vector3(-4.65f, 1f, z + 1.6f), propMat);
        }

        float[][] trees =
        {
            new[] { -7f, 47f }, new[] { 7f, 47f }, new[] { -9f, 56f }, new[] { 9f, 56f },
            new[] { -9f, 70f }, new[] { 9f, 70f }, new[] { -8f, 82f }, new[] { 8f, 82f },
            new[] { -12f, 90f }, new[] { 12f, 90f }, new[] { -25f, 80f }, new[] { 25f, 100f - 22f },
            new[] { -22f, 44f }, new[] { 22f, 44f }, new[] { -30f, 92f }, new[] { 30f, 72f }
        };
        for (int i = 0; i < trees.Length; i++)
            MakeTree(trees[i][0], trees[i][1], 0.9f + (i % 3) * 0.15f);

        foreach (float z in new[] { 46f, 70f, 88f })
        {
            LampPost(-4f, z);
            LampPost(4f, z);
        }

        // ---- cold moonlight over the courtyard (night only) ----
        foreach (Vector3 p in new[] { new Vector3(0f, 4f, 50f), new Vector3(0f, 4f, 44f), new Vector3(0f, 5f, 75f) })
        {
            GameObject mg = new GameObject("Courtyard_Moonlight");
            mg.transform.SetParent(root, false);
            mg.transform.position = p;
            Light ml = mg.AddComponent<Light>();
            ml.type = LightType.Point;
            ml.range = 24f;
            ml.intensity = 2.2f;
            ml.color = new Color(0.5f, 0.6f, 1f);
            ml.shadows = LightShadows.None;
            nightLights.Add(ml);
        }
    }

    // A building seen from the courtyard: solid body, roof, windows and a locked front door
    static void BuildExteriorBuilding(string name, float x0, float x1, float z0, float z1, float height, float faceX, float faceDir, float doorZ)
    {
        Box(name, new Vector3(x0, 0f, z0), new Vector3(x1, height, z1), buildingMat);
        Box(name + "_Roof", new Vector3(x0 - 0.3f, height, z0 - 0.3f), new Vector3(x1 + 0.3f, height + 0.4f, z1 + 0.3f), roofMat);

        float xa = Mathf.Min(faceX, faceX + faceDir * 0.15f);
        float xb = Mathf.Max(faceX, faceX + faceDir * 0.15f);

        GameObject d = Box(name + "_Door", new Vector3(xa, 0f, doorZ - 1f), new Vector3(xb, 2.5f, doorZ + 1f), doorMat);
        d.AddComponent<LockedDoor>();

        float wx0 = Mathf.Min(faceX, faceX + faceDir * 0.1f);
        float wx1 = Mathf.Max(faceX, faceX + faceDir * 0.1f);
        float[] rows = height > 8f ? new[] { 1.4f, 4.8f } : new[] { 1.4f, 4.2f };
        for (float z = z0 + 2.5f; z < z1 - 1.5f; z += 3.5f)
        {
            if (Mathf.Abs(z - doorZ) < 2.2f) continue;
            foreach (float y in rows)
            {
                bool lit = (Mathf.RoundToInt(z) + Mathf.RoundToInt(y * 2f)) % 4 == 0;
                Box(name + "_Window", new Vector3(wx0, y, z - 0.7f), new Vector3(wx1, y + 1.5f, z + 0.7f), lit ? litWindowMat : glassMat);
            }
        }
    }

    static void MakeTree(float x, float z, float scale)
    {
        Box("Tree_Trunk", new Vector3(x - 0.2f * scale, 0f, z - 0.2f * scale), new Vector3(x + 0.2f * scale, 3.2f * scale, z + 0.2f * scale), trunkMat);
        Visual(PrimitiveType.Sphere, "Tree_Leaves", root, new Vector3(x, 4.2f * scale, z), new Vector3(2.8f * scale, 2.4f * scale, 2.8f * scale), leafMat);
        Visual(PrimitiveType.Sphere, "Tree_Leaves", root, new Vector3(x + 0.5f * scale, 5.4f * scale, z - 0.3f * scale), new Vector3(2f * scale, 1.8f * scale, 2f * scale), leafMat);
    }

    static void LampPost(float x, float z)
    {
        Box("LampPost", new Vector3(x - 0.06f, 0f, z - 0.06f), new Vector3(x + 0.06f, 4f, z + 0.06f), shelfMat);
        Box("LampPost_Head", new Vector3(x - 0.25f, 4f, z - 0.25f), new Vector3(x + 0.25f, 4.3f, z + 0.25f), lampMat);

        GameObject lg = new GameObject("LampPost_Light");
        lg.transform.SetParent(root, false);
        lg.transform.position = new Vector3(x, 3.8f, z);
        Light l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 12f;
        l.intensity = 1.6f;
        l.color = new Color(1f, 0.85f, 0.55f);
        l.shadows = LightShadows.None;
        nightLights.Add(l);
    }

    // ---------- NEW IN DAY 7: ANIMATED MONSTER MODEL (Mixamo) ----------
    // Put these files in Assets/Models/Monster:
    //   - the character (an .fbx with a skin, e.g. a Mixamo zombie)
    //   - animation files whose names contain "idle", "walk", "run" (and optionally "scream")
    // The builder sets them up as Humanoid, builds an Animator controller (idle/walk/run blend tree),
    // converts the materials to URP, adds the fungus crown and replaces the built-in creature.
    const string MonsterFolder = "Assets/Models/Monster";

    static Animator TryAttachMonsterModel(GameObject creature)
    {
        if (!AssetDatabase.IsValidFolder(MonsterFolder)) return null;

        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { MonsterFolder });
        if (guids.Length == 0) return null;

        string idle = null, walk = null, run = null, scream = null;
        List<string> others = new List<string>();
        foreach (string g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            string n = System.IO.Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
            if (n.Contains("scream")) scream = p;
            else if (n.Contains("idle")) idle = p;
            else if (n.Contains("walk")) walk = p;
            else if (n.Contains("run")) run = p;
            else others.Add(p);
        }

        string character = null;
        foreach (string p in others)
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (go != null && go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null) { character = p; break; }
        }

        if (character == null)
        {
            Debug.LogWarning("Last Light monster: no character .fbx with a skin found in " + MonsterFolder + ". Using the built-in creature.");
            return null;
        }
        if (walk == null && run == null)
        {
            Debug.LogWarning("Last Light monster: no walk/run animation found (file names must contain 'walk' or 'run'). Using the built-in creature.");
            return null;
        }

        // Humanoid rig, looping and in-place animation clips
        PrepareMonsterImport(character, false, false);
        PrepareMonsterImport(idle, true, true);
        PrepareMonsterImport(walk, true, true);
        PrepareMonsterImport(run, true, true);
        PrepareMonsterImport(scream, true, false);

        AnimationClip cIdle = LoadClip(idle);
        AnimationClip cWalk = LoadClip(walk);
        AnimationClip cRun = LoadClip(run);
        AnimationClip cScream = LoadClip(scream);
        if (cWalk == null) cWalk = cRun;
        if (cRun == null) cRun = cWalk;
        if (cIdle == null) cIdle = cWalk;

        RuntimeAnimatorController controller = BuildMonsterController(cIdle, cWalk, cRun, cScream);

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(character);
        if (prefab == null) return null;

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, creature.transform);
        model.name = "MonsterModel";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        // Scale to a 1.9 m tall creature and put its feet on the floor
        Bounds bounds = ModelBounds(model);
        if (bounds.size.y > 0.01f) model.transform.localScale *= 1.9f / bounds.size.y;
        bounds = ModelBounds(model);
        model.transform.position += Vector3.up * (creature.transform.position.y - bounds.min.y);

        ConvertMaterialsToUrp(model);

        Animator anim = model.GetComponentInChildren<Animator>();
        if (anim == null) anim = model.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;

        // Remove the built-in primitive creature (legs and body pivot)
        List<GameObject> remove = new List<GameObject>();
        foreach (Transform child in creature.transform)
            if (child.name == "Leg" || child.name == "Body") remove.Add(child.gameObject);
        foreach (GameObject r in remove) Object.DestroyImmediate(r);

        // Fungus crown on the head (it is the Listener: the spores grow from its head)
        Transform headBone = anim.GetBoneTransform(HumanBodyBones.Head);
        if (headBone != null)
        {
            GameObject crown = new GameObject("FungusCrown");
            crown.transform.SetParent(headBone, true);
            crown.transform.position = headBone.position + Vector3.up * 0.15f;
            crown.transform.rotation = Quaternion.identity;

            Visual(PrimitiveType.Sphere, "Crown_Bulb", crown.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.24f, 0.13f, 0.24f), monsterFungusMat);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                GameObject petal = Visual(PrimitiveType.Cube, "Crown_Petal", crown.transform,
                    new Vector3(Mathf.Sin(a) * 0.14f, 0.03f, Mathf.Cos(a) * 0.14f), new Vector3(0.08f, 0.025f, 0.15f), monsterFungusMat);
                petal.transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f) * Quaternion.Euler(-35f, 0f, 0f);
            }
        }

        // Faint red glow so it can be spotted in the dark when close
        GameObject glow = new GameObject("SporeGlow");
        glow.transform.SetParent(creature.transform, false);
        glow.transform.localPosition = new Vector3(0f, 1.7f, 0.3f);
        Light gl = glow.AddComponent<Light>();
        gl.type = LightType.Point;
        gl.range = 3f;
        gl.intensity = 0.6f;
        gl.color = new Color(1f, 0.35f, 0.15f);

        Debug.Log("Last Light monster: animated model attached (" + System.IO.Path.GetFileName(character) +
                  "), idle/walk/run/scream clips: " + (cIdle != null) + "/" + (cWalk != null) + "/" + (cRun != null) + "/" + (cScream != null));
        return anim;
    }

    static void PrepareMonsterImport(string path, bool isAnimation, bool loop)
    {
        if (string.IsNullOrEmpty(path)) return;
        ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
        if (mi == null) return;

        if (mi.animationType != ModelImporterAnimationType.Human)
        {
            mi.animationType = ModelImporterAnimationType.Human;
            mi.SaveAndReimport();
        }

        if (!isAnimation) return;
        mi = AssetImporter.GetAtPath(path) as ModelImporter;
        if (mi == null || mi.clipAnimations.Length > 0) return;      // already configured

        ModelImporterClipAnimation[] clips = mi.defaultClipAnimations;
        if (clips == null || clips.Length == 0) return;
        foreach (ModelImporterClipAnimation c in clips)
        {
            c.loopTime = loop;
            c.loopPose = loop;
            c.lockRootRotation = true;          // keep the animation in place: the AI moves the creature
            c.lockRootHeightY = true;
            c.lockRootPositionXZ = true;
        }
        mi.clipAnimations = clips;
        mi.SaveAndReimport();
    }

    static AnimationClip LoadClip(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            AnimationClip c = o as AnimationClip;
            if (c != null && !c.name.StartsWith("__preview__")) return c;
        }
        return null;
    }

    // Animator controller: one blend tree driven by "Speed" (idle at 0, walk at 1.5, run at 4.4 m/s)
    // plus an optional "Scream" trigger state.
    static RuntimeAnimatorController BuildMonsterController(AnimationClip idle, AnimationClip walk, AnimationClip run, AnimationClip scream)
    {
        string path = MonsterFolder + "/MonsterController.controller";
        AssetDatabase.DeleteAsset(path);

        UnityEditor.Animations.AnimatorController controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Scream", AnimatorControllerParameterType.Trigger);

        UnityEditor.Animations.BlendTree tree;
        UnityEditor.Animations.AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out tree);
        tree.blendType = UnityEditor.Animations.BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        tree.AddChild(idle, 0f);
        tree.AddChild(walk, 1.5f);
        tree.AddChild(run, 4.4f);

        if (scream != null)
        {
            var machine = controller.layers[0].stateMachine;
            UnityEditor.Animations.AnimatorState screamState = machine.AddState("Scream");
            screamState.motion = scream;

            UnityEditor.Animations.AnimatorStateTransition into = machine.AddAnyStateTransition(screamState);
            into.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Scream");
            into.hasExitTime = false;
            into.duration = 0.1f;

            UnityEditor.Animations.AnimatorStateTransition back = screamState.AddTransition(locomotion);
            back.hasExitTime = true;
            back.exitTime = 0.9f;
            back.duration = 0.15f;
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    static Bounds ModelBounds(GameObject model)
    {
        Bounds b = new Bounds(model.transform.position, Vector3.zero);
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            b.Encapsulate(r.bounds);
        return b;
    }

    // Imported FBX materials may use the Built-in "Standard" shader (pink in URP): rebuild them as URP/Lit
    static void ConvertMaterialsToUrp(GameObject model)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) return;

        if (!AssetDatabase.IsValidFolder(MonsterFolder + "/Materials")) AssetDatabase.CreateFolder(MonsterFolder, "Materials");
        Dictionary<Material, Material> cache = new Dictionary<Material, Material>();

        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                Material src = mats[i];
                if (src == null) continue;
                if (src.shader != null && src.shader.name.StartsWith("Universal Render Pipeline")) continue;

                Material dst;
                if (!cache.TryGetValue(src, out dst))
                {
                    dst = new Material(lit) { name = "LL_Monster_" + src.name };

                    Texture main = src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null;
                    if (main != null) dst.SetTexture("_BaseMap", main);
                    Color tint = main != null ? new Color(0.8f, 0.8f, 0.8f) : (src.HasProperty("_Color") ? src.GetColor("_Color") : Color.gray);
                    dst.SetColor("_BaseColor", tint);

                    if (src.HasProperty("_BumpMap") && src.GetTexture("_BumpMap") != null)
                    {
                        dst.SetTexture("_BumpMap", src.GetTexture("_BumpMap"));
                        dst.EnableKeyword("_NORMALMAP");
                    }
                    dst.SetFloat("_Smoothness", 0.25f);

                    string path = AssetDatabase.GenerateUniqueAssetPath(MonsterFolder + "/Materials/" + dst.name + ".mat");
                    AssetDatabase.CreateAsset(dst, path);
                    cache[src] = dst;
                }
                mats[i] = dst;
            }
            r.sharedMaterials = mats;
        }
    }

    // ---------- PLAYER ----------
    static FirstPersonController BuildPlayer()
    {
        GameObject player = new GameObject("Player");
        player.transform.position = new Vector3(0f, 0.05f, 80f);          // courtyard gate (GameFlow also sets this)
        player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);        // facing the school

        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.35f;     // stairs have 0.2 m risers
        cc.slopeLimit = 50f;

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
        gm.fusesRequired = 7;
        gm.notesTotal = 5;
        gmObj.AddComponent<GameHUD>();

        // Day 4 systems
        gmObj.AddComponent<AudioManager>();            // procedural sound
        gmObj.AddComponent<PostProcessController>();   // vignette, grain, colour grading, bloom
        FxManager fx = gmObj.AddComponent<FxManager>();  // particles
        fx.particleMaterial = particleMat;
        gmObj.AddComponent<IntroCutscene>();           // wake-up cutscene

        // Day 6 systems: day/night, story flow, menus
        DayNightController dn = gmObj.AddComponent<DayNightController>();
        dn.sun = sunLight;
        dn.nightLights = nightLights.ToArray();
        GameFlow flow = gmObj.AddComponent<GameFlow>();
        flow.enableOpening = true;
        gmObj.AddComponent<MainMenu>();
    }
}
