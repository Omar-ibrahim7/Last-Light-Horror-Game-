using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Last Light - LastLightUpperFloor (Editor only). Called by LastLightSceneBuilder.Build().
/// Builds the SECOND FLOOR above the main corridor (z 0..40):
///   - a floor slab with two stairwell holes, two staircases (one on each side of the corridor),
///   - hollow upper walls, 8 rooms with their own furniture and hinged doors (SchoolDoors.cs),
///   - 3 fuses, 3 batteries, 1 story note and 5 lockers upstairs,
///   - waypoints for the creature, including points ON the stairs so it can climb them.
/// The ground floor keeps its 4 fuses and the EXIT DOOR (front door, corridor level).
/// </summary>
public static class LastLightUpperFloor
{
    public const float Y0 = 3.2f;       // top of the upper floor
    public const float YT = 6.2f;       // underside of the upper ceiling
    const float T = 0.2f;               // wall thickness
    const float StepH = 0.2f;           // stair riser
    const float StepD = 0.3f;           // stair tread depth
    const int Steps = 15;               // 15 steps + the slab edge = 16 risers of 0.2 m = 3.2 m
    const float SX0 = 0.2f, SX1 = 1.9f; // stairs run from 0.2 m to 1.9 m away from the corridor centre

    // Staircase A: right side, z 7 to 11.5.  Staircase B: left side, z 17 to 21.5. Both climb toward +z.
    static readonly float[] stairSide = { 1f, -1f };
    static readonly float[] stairZ0 = { 7f, 17f };
    static float StairLen { get { return Steps * StepD; } }

    static Transform root { get { return LastLightSceneBuilder.root; } }

    public static void Build()
    {
        GameObject marker = new GameObject("UpperFloor_Marker");      // SchoolDoors.cs looks for this
        marker.transform.SetParent(root, false);

        BuildSlab();
        BuildShell();
        BuildInteriorWalls();
        for (int s = 0; s < 2; s++) BuildStairs(stairSide[s], stairZ0[s]);
        BuildRooms();
        BuildLighting();
        BuildPickups();
        BuildLockers();
    }

    // ---------------------------------------------------------------
    // FLOOR SLAB (ground ceiling + upper floor) with a hole for each staircase
    // ---------------------------------------------------------------
    static void BuildSlab()
    {
        float[] xs = { -10f, -SX1, -SX0, SX0, SX1, 10f };
        // column 1 (x -1.9..-0.2) has the hole of staircase B, column 3 (x 0.2..1.9) the hole of staircase A
        SlabPiece(xs[0], xs[1], 0f, 40f);
        SlabPiece(xs[1], xs[2], 0f, stairZ0[1]);
        SlabPiece(xs[1], xs[2], stairZ0[1] + StairLen, 40f);
        SlabPiece(xs[2], xs[3], 0f, 40f);
        SlabPiece(xs[3], xs[4], 0f, stairZ0[0]);
        SlabPiece(xs[3], xs[4], stairZ0[0] + StairLen, 40f);
        SlabPiece(xs[4], xs[5], 0f, 40f);
    }

    static void SlabPiece(float x0, float x1, float z0, float z1)
    {
        // lower layer = ceiling of the ground floor, top layer = floor of the upper level
        LastLightSceneBuilder.Box("Ceiling", new Vector3(x0, 3f, z0), new Vector3(x1, 3.15f, z1), LastLightSceneBuilder.ceilMat);
        LastLightSceneBuilder.Box("Upper_Floor", new Vector3(x0, 3.15f, z0), new Vector3(x1, Y0, z1), LastLightSceneBuilder.floorMat);
    }

    // ---------------------------------------------------------------
    // OUTER SHELL (replaces the old solid "School_Upper" block) and the roof
    // ---------------------------------------------------------------
    static void BuildShell()
    {
        float e = T / 2f;
        Material wall = LastLightSceneBuilder.wallMat;
        // all named School_Upper, so the Visual Polish pack still puts brick on them
        LastLightSceneBuilder.WallZ("School_Upper", -10f, -e, 40f + e, wall, Y0, YT);
        LastLightSceneBuilder.WallZ("School_Upper", 10f, -e, 40f + e, wall, Y0, YT);
        LastLightSceneBuilder.WallX("School_Upper", 0f, -10f - e, 10f + e, wall, Y0, YT);
        LastLightSceneBuilder.WallX("School_Upper", 40f, -10f - e, 10f + e, wall, Y0, YT);

        LastLightSceneBuilder.Box("Upper_Ceiling", new Vector3(-10f, YT, 0f), new Vector3(10f, YT + 0.2f, 40f), LastLightSceneBuilder.ceilMat);
        LastLightSceneBuilder.Box("School_Roof", new Vector3(-10.3f, YT + 0.2f, -0.3f), new Vector3(10.3f, YT + 0.6f, 40.3f), LastLightSceneBuilder.roofMat);
    }

    // Corridor walls with a doorway for every room, and the dividers between rooms (same layout as the ground floor)
    static void BuildInteriorWalls()
    {
        Material wall = LastLightSceneBuilder.wallMat;
        float[] doorCenters = { 5f, 15f, 25f, 35f };
        foreach (float x in new[] { -2f, 2f })
        {
            float z0 = 0f;
            foreach (float c in doorCenters)
            {
                LastLightSceneBuilder.WallZ("Up_Corridor_Wall", x, z0, c - 0.8f, wall, Y0, YT);
                LastLightSceneBuilder.WallZ("Up_Door_Lintel", x, c - 0.8f, c + 0.8f, wall, Y0 + 2.4f, YT);
                z0 = c + 0.8f;
            }
            LastLightSceneBuilder.WallZ("Up_Corridor_Wall", x, z0, 40f, wall, Y0, YT);
        }

        foreach (float z in new[] { 10f, 20f, 30f })
        {
            LastLightSceneBuilder.WallX("Up_Divider_L", z, -10f, -2f, wall, Y0, YT);
            LastLightSceneBuilder.WallX("Up_Divider_R", z, 2f, 10f, wall, Y0, YT);
        }
    }

    // ---------------------------------------------------------------
    // STAIRS: 15 solid steps stacked on the floor, plus a railing around the hole upstairs
    // ---------------------------------------------------------------
    static void BuildStairs(float side, float z0)
    {
        for (int i = 1; i <= Steps; i++)
        {
            float za = z0 + StepD * (i - 1);
            float xa = Mathf.Min(side * SX0, side * SX1);
            float xb = Mathf.Max(side * SX0, side * SX1);
            LastLightSceneBuilder.Box("Stair_Step", new Vector3(xa, 0f, za), new Vector3(xb, StepH * i, za + StepD), LastLightSceneBuilder.ceilMat);
        }

        // railing on the open sides of the hole (upper floor): along the corridor side and at the low end
        float rx0 = side > 0f ? SX0 - 0.06f : -SX0;
        float rx1 = side > 0f ? SX0 : -SX0 + 0.06f;
        Material rail = LastLightSceneBuilder.shelfMat;
        LastLightSceneBuilder.Box("Stair_Rail", new Vector3(rx0, Y0, z0), new Vector3(rx1, Y0 + 1f, z0 + StairLen), rail);
        float xa2 = Mathf.Min(side * SX0, side * SX1);
        float xb2 = Mathf.Max(side * SX0, side * SX1);
        LastLightSceneBuilder.Box("Stair_Rail", new Vector3(xa2, Y0, z0 - 0.06f), new Vector3(xb2, Y0 + 1f, z0), rail);

        // a dim light so the stairwell is not pitch black
        LastLightSceneBuilder.RoomLight("Stair_Light", new Vector3(side * 1.1f, 2.7f, z0 + 2.2f), new Color(1f, 0.8f, 0.55f), 0.8f, 6f, false);
    }

    // ---------------------------------------------------------------
    // ROOMS (furniture keeps the walking lane z = centre +- 1 m free for the creature)
    // ---------------------------------------------------------------
    static void BuildRooms()
    {
        string[] left = { "computer", "science", "art", "class" };
        string[] right = { "office", "class", "staff", "storage" };
        for (int i = 0; i < 4; i++)
        {
            float zc = 5f + 10f * i;
            FurnishRoom(-1f, zc, left[i]);
            FurnishRoom(1f, zc, right[i]);
        }
    }

    static void FurnishRoom(float s, float zc, string kind)
    {
        Material prop = LastLightSceneBuilder.propMat;
        Material shelf = LastLightSceneBuilder.shelfMat;
        float y = Y0;
        Color warm = new Color(1f, 0.85f, 0.6f);

        switch (kind)
        {
            case "class":
                foreach (float dz in new[] { -2.5f, 2.5f })
                    foreach (float dx in new[] { 5f, 8f })
                        LastLightSceneBuilder.RBox("Desk", s, dx - 0.6f, dx + 0.6f, y, y + 0.75f, zc + dz - 0.4f, zc + dz + 0.4f, prop);
                LastLightSceneBuilder.RBox("Teacher_Desk", s, 2.6f, 3.6f, y, y + 0.8f, zc + 3.6f, zc + 4.6f, prop);
                LastLightSceneBuilder.RBox("Blackboard", s, 9.85f, 9.9f, y + 0.9f, y + 2.3f, zc - 3f, zc + 3f, LastLightSceneBuilder.boardMat);
                break;

            case "computer":
                foreach (float dz in new[] { -3.5f, 3.5f })
                    foreach (float dx in new[] { 4.6f, 7.6f })
                    {
                        LastLightSceneBuilder.RBox("Computer_Table", s, dx - 0.6f, dx + 0.6f, y, y + 0.75f, zc + dz - 0.4f, zc + dz + 0.4f, prop);
                        GameObject m = LastLightSceneBuilder.RBox("Monitor", s, dx - 0.25f, dx + 0.25f, y + 0.75f, y + 1.1f, zc + dz - 0.05f, zc + dz + 0.05f, LastLightSceneBuilder.screenMat);
                        Object.DestroyImmediate(m.GetComponent<Collider>());
                    }
                warm = new Color(0.6f, 0.75f, 1f);
                break;

            case "science":
                foreach (float dx in new[] { 4.8f, 7.6f })
                {
                    LastLightSceneBuilder.RBox("Lab_Bench", s, dx - 0.6f, dx + 0.6f, y, y + 0.95f, zc - 3.6f, zc - 1.2f, prop);
                    LastLightSceneBuilder.RBox("Lab_Bench", s, dx - 0.6f, dx + 0.6f, y, y + 0.95f, zc + 1.2f, zc + 3.6f, prop);
                    LastLightSceneBuilder.RBox("Bench_Top", s, dx - 0.65f, dx + 0.65f, y + 0.95f, y + 1f, zc - 3.65f, zc - 1.15f, LastLightSceneBuilder.porcelainMat);
                    LastLightSceneBuilder.RBox("Bench_Top", s, dx - 0.65f, dx + 0.65f, y + 0.95f, y + 1f, zc + 1.15f, zc + 3.65f, LastLightSceneBuilder.porcelainMat);
                }
                LastLightSceneBuilder.RBox("Chemical_Shelf", s, 9.3f, 9.9f, y, y + 2.2f, zc - 4f, zc + 4f, shelf);
                warm = new Color(0.7f, 1f, 0.8f);
                break;

            case "art":
                LastLightSceneBuilder.RBox("Art_Table", s, 4.0f, 5.4f, y, y + 0.75f, zc + 1.8f, zc + 3.2f, prop);
                foreach (float dz in new[] { -3.8f, -2.2f, 3.9f })
                {
                    LastLightSceneBuilder.RBox("Easel", s, 7.5f, 7.58f, y, y + 1.7f, zc + dz, zc + dz + 0.7f, prop);
                    GameObject c = LastLightSceneBuilder.RBox("Canvas", s, 7.4f, 7.5f, y + 0.8f, y + 1.5f, zc + dz + 0.05f, zc + dz + 0.65f, LastLightSceneBuilder.paperMat);
                    Object.DestroyImmediate(c.GetComponent<Collider>());
                }
                LastLightSceneBuilder.RBox("Paint_Shelf", s, 9.4f, 9.9f, y, y + 1.8f, zc - 4f, zc + 4f, shelf);
                break;

            case "office":
                LastLightSceneBuilder.RBox("Principal_Desk", s, 5.5f, 7.5f, y, y + 0.8f, zc + 1.6f, zc + 3.6f, prop);
                LastLightSceneBuilder.RBox("Desk_Chair", s, 7.8f, 8.4f, y, y + 0.5f, zc + 2.2f, zc + 2.8f, LastLightSceneBuilder.matMat);
                LastLightSceneBuilder.RBox("Bookcase", s, 9.3f, 9.9f, y, y + 2.3f, zc - 4.5f, zc - 1.5f, LastLightSceneBuilder.bookMat);
                LastLightSceneBuilder.RBox("File_Cabinet", s, 9.0f, 9.8f, y, y + 1.3f, zc + 2.5f, zc + 3.3f, shelf);
                warm = new Color(1f, 0.75f, 0.45f);
                break;

            case "staff":
                LastLightSceneBuilder.RBox("Sofa", s, 8.8f, 9.8f, y, y + 0.45f, zc - 4f, zc - 1.8f, LastLightSceneBuilder.matMat);
                LastLightSceneBuilder.RBox("Sofa_Back", s, 9.6f, 9.9f, y + 0.45f, y + 1.0f, zc - 4f, zc - 1.8f, LastLightSceneBuilder.matMat);
                LastLightSceneBuilder.RBox("Coffee_Table", s, 7.0f, 8.0f, y, y + 0.4f, zc - 3.6f, zc - 2.4f, prop);
                LastLightSceneBuilder.RBox("Kitchen_Counter", s, 8.6f, 9.8f, y, y + 0.9f, zc + 2.5f, zc + 4.5f, LastLightSceneBuilder.stallMat);
                break;

            case "storage":
                LastLightSceneBuilder.RBox("Crate", s, 8.0f, 9.0f, y, y + 0.8f, zc - 4.5f, zc - 3.4f, LastLightSceneBuilder.crateMat);
                LastLightSceneBuilder.RBox("Crate", s, 8.1f, 8.8f, y + 0.8f, y + 1.3f, zc - 4.4f, zc - 3.7f, LastLightSceneBuilder.crateMat);
                LastLightSceneBuilder.RBox("Crate", s, 4.5f, 5.5f, y, y + 0.6f, zc + 3.6f, zc + 4.6f, LastLightSceneBuilder.crateMat);
                LastLightSceneBuilder.RBox("Shelf_Unit", s, 9.2f, 9.9f, y, y + 2.2f, zc + 0.5f + 1f, zc + 4.2f, shelf);
                break;
        }

        // every room gets a ceiling lamp (some flicker)
        LastLightSceneBuilder.RoomLight("Upper_Room_Light", new Vector3(s * 5.5f, YT - 0.5f, zc), warm, 1.0f, 7f, (Mathf.RoundToInt(zc) / 10 + (s > 0f ? 1 : 0)) % 2 == 0);
    }

    // ---------------------------------------------------------------
    // CORRIDOR LIGHTS
    // ---------------------------------------------------------------
    static void BuildLighting()
    {
        float[] zs = { 5f, 15f, 25f, 35f };
        for (int i = 0; i < zs.Length; i++)
        {
            LastLightSceneBuilder.Box("Lamp_Fixture", new Vector3(-0.4f, YT - 0.1f, zs[i] - 0.15f), new Vector3(0.4f, YT, zs[i] + 0.15f), LastLightSceneBuilder.lampMat);
            LastLightSceneBuilder.RoomLight("Upper_Corridor_Light", new Vector3(0f, Y0 + 2.7f, zs[i]), new Color(1f, 0.85f, 0.6f), 1.4f, 8f, i % 2 == 0);
        }
    }

    // ---------------------------------------------------------------
    // PICKUPS: 3 fuses (so the 7 fuses are split 4 downstairs / 3 upstairs), 3 batteries, 1 note
    // ---------------------------------------------------------------
    static void BuildPickups()
    {
        Vector3[] fuses =
        {
            new Vector3(-7.15f, Y0 + 0.95f, 1.8f),    // computer lab (left room 1), on a computer table
            new Vector3(-4.8f, Y0 + 1.15f, 12.5f),    // science lab (left room 2), on a lab bench
            new Vector3(6.5f, Y0 + 1.0f, 7.6f)        // principal's office (right room 1), on the desk
        };
        for (int i = 0; i < fuses.Length; i++)
        {
            GameObject f = LastLightSceneBuilder.MakePickup("Fuse_Upper_" + (i + 1), fuses[i], PrimitiveType.Cylinder,
                new Vector3(0.08f, 0.12f, 0.08f), LastLightSceneBuilder.fuseMat, new Color(0.3f, 1f, 0.6f));
            FuseCollectible fc = f.AddComponent<FuseCollectible>();
            fc.model = f.transform.Find("Model");
        }

        Vector3[] batteries =
        {
            new Vector3(-4.7f, Y0 + 0.95f, 27f),      // art room table
            new Vector3(8f, Y0 + 0.95f, 17.5f),       // classroom desk (right room 2)
            new Vector3(-5f, Y0 + 0.95f, 37.5f)       // classroom desk (left room 4)
        };
        for (int i = 0; i < batteries.Length; i++)
        {
            GameObject b = LastLightSceneBuilder.MakePickup("Battery_Upper_" + (i + 1), batteries[i], PrimitiveType.Cube,
                new Vector3(0.1f, 0.16f, 0.1f), LastLightSceneBuilder.batteryMat, new Color(1f, 0.6f, 0.2f));
            BatteryPickup bp = b.AddComponent<BatteryPickup>();
            bp.model = b.transform.Find("Model");
        }

        // the principal's log (note 6), lying on the principal's desk
        GameObject n = new GameObject("Note_6");
        n.transform.SetParent(root, false);
        n.transform.position = new Vector3(5.9f, Y0 + 0.83f, 8.4f);
        SphereCollider sc = n.AddComponent<SphereCollider>();
        sc.radius = 0.4f;
        sc.isTrigger = true;
        GameObject paper = LastLightSceneBuilder.Visual(PrimitiveType.Cube, "Paper", n.transform, new Vector3(0f, -0.005f, 0f), new Vector3(0.32f, 0.01f, 0.22f), LastLightSceneBuilder.paperMat);
        paper.transform.localRotation = Quaternion.Euler(0f, 64f, 0f);
        StoryNote sn = n.AddComponent<StoryNote>();
        sn.title = "THE PRINCIPAL'S LOG";
        sn.body = "The vents on the second floor opened first. The spores settled up here, then drifted down the stairs.\n\nI can hear it walking below me. The floor is thin. It hears running through the ceiling, so do not run upstairs.\n\nThree fuses are up here, in the labs and my office. The rest are downstairs. The exit is on the ground floor, at the end of the main corridor.";
    }

    // ---------------------------------------------------------------
    // LOCKERS upstairs (HidingSpot.cs now uses the locker's own floor height)
    // ---------------------------------------------------------------
    static void BuildLockers()
    {
        Vector2[] spots =
        {
            new Vector2(-1.45f, 8f),
            new Vector2(1.45f, 16f),
            new Vector2(-1.45f, 29f),
            new Vector2(1.45f, 33f),
            new Vector2(-1.45f, 38.5f)
        };

        foreach (Vector2 sp in spots)
        {
            float x = sp.x;
            float z = sp.y;
            float dir = -Mathf.Sign(x);

            GameObject locker = LastLightSceneBuilder.Box("Locker", new Vector3(x - 0.45f, Y0, z - 0.45f), new Vector3(x + 0.45f, Y0 + 2f, z + 0.45f), LastLightSceneBuilder.lockerMat);
            locker.isStatic = false;
            HidingSpot hs = locker.AddComponent<HidingSpot>();
            hs.facing = new Vector3(dir, 0f, 0f);

            float frontX = x + dir * 0.45f;
            float x0 = Mathf.Min(frontX, frontX + dir * 0.02f);
            float x1 = Mathf.Max(frontX, frontX + dir * 0.02f);
            GameObject vent = LastLightSceneBuilder.Box("Locker_Vent", new Vector3(x0, Y0 + 1.5f, z - 0.25f), new Vector3(x1, Y0 + 1.8f, z + 0.25f), LastLightSceneBuilder.ventMat);
            Object.DestroyImmediate(vent.GetComponent<Collider>());
        }
    }

    // ---------------------------------------------------------------
    // CREATURE WAYPOINTS: upper corridor, upper rooms, and points ON both staircases
    // ---------------------------------------------------------------
    public static void AddWaypoints(Transform parent, List<Transform> wps)
    {
        float yU = Y0 + 0.05f;

        foreach (float z in new[] { 2.5f, 5f, 10f, 15f, 20f, 25f, 30f, 35f, 38f })
            wps.Add(LastLightSceneBuilder.MakeWaypoint(parent, new Vector3(0f, yU, z)));

        foreach (float side in new[] { -1f, 1f })
            foreach (float zc in new[] { 5f, 15f, 25f, 35f })
            {
                wps.Add(LastLightSceneBuilder.MakeWaypoint(parent, new Vector3(side * 3f, yU, zc)));
                wps.Add(LastLightSceneBuilder.MakeWaypoint(parent, new Vector3(side * 6.5f, yU, zc)));
            }

        for (int s = 0; s < 2; s++)
        {
            float cx = stairSide[s] * (SX0 + SX1) / 2f;
            float z0 = stairZ0[s];
            wps.Add(LastLightSceneBuilder.MakeWaypoint(parent, new Vector3(cx, 0.05f, z0 - 0.6f)));              // foot of the stairs
            foreach (int step in new[] { 3, 8, 13 })                                                           // on the stairs
                wps.Add(LastLightSceneBuilder.MakeWaypoint(parent, new Vector3(cx, StepH * step + 0.05f, z0 + StepD * (step - 1) + StepD / 2f)));
            wps.Add(LastLightSceneBuilder.MakeWaypoint(parent, new Vector3(cx, yU, z0 + StairLen + 0.5f)));     // top of the stairs
        }
    }
}
