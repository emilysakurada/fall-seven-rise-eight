using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FallSevenRiseEight.EditorTools
{
    /// <summary>
    /// Menu: Fall Seven ▸ Level ▸ …
    ///
    /// Additive, idempotent installer for Sections 03–07 and the shrine ending. It never creates or saves over a scene
    /// unless you click Save in the confirmation dialog. It owns only these roots (rebuilt from scratch on every run, so
    /// nothing is ever duplicated):
    ///   Section_03_CrumblingSteps · Section_04_FallenTree · Section_05_WindyPassage · Section_06_NarrowLedge
    ///   Section_07_ShrineApproach · Shrine_Ending · Level_BackdropExtension
    /// plus two children of the existing HUD canvas (BellPrompt, EndingPanel).
    /// It also makes these small, undoable changes to existing objects:
    ///   • groups Ground_A, Bridge_Repairable, Ground_B and RespawnPoint_BeforeBridge under Section_01_Bridge (world positions unchanged)
    ///   • removes Section 02's temporary end wall (Section 03 continues the level there)
    ///   • sets the camera's right limit; adds an EventSystem / AudioListener only if the scene has none.
    /// Each section starts at the measured exit of the one before it (Section 02's Ground_C, then each section's "Exit" marker).
    /// </summary>
    public static class LevelInstaller
    {
        public const string S01 = "Section_01_Bridge", S02 = "Section_02_RisingStone", S03 = "Section_03_CrumblingSteps",
            S04 = "Section_04_FallenTree", S05 = "Section_05_WindyPassage", S06 = "Section_06_NarrowLedge",
            S07 = "Section_07_ShrineApproach", Shrine = "Shrine_Ending", BackdropRoot = "Level_BackdropExtension";
        public static readonly string[] SectionRoots = { S01, S02, S03, S04, S05, S06, S07, Shrine };

        const string Art = "Assets/FallSevenRiseEight/Art/";
        const string AudioDir = "Assets/FallSevenRiseEight/Audio/";

        // sorting orders (extends the table in VerticalSliceBuilder)
        const int BgDecor = -12, Hazard = -5, Underfill = -4, ShrineHall = -3, ToriiOrder = -2, Behind = -1,
                  Gameplay = 0, VeinOrder = 1, WindOrder = 4, Fx = 5, OverPlayer = 15;

        const float Bottom = -9f;               // terrain bodies reach down to here
        const float FloatTopWidth = 2.2f;       // walk-surface width of spr_plat_floating at scale 1 (px 11–231)
        const float HalfView = 9.6f;            // ortho 5.4 at 16:9

        // tree sprite (680×260, centre pivot): the trunk's top edge starts at sprite-local (−3.4, 0.26)
        // and runs 1.43° downhill along the trunk
        const float TreeHalfW = 3.4f, TreeBaseTopY = 0.26f, TreeSpriteAngle = -1.432f;

        // ------------------------------------------------------------------ menus
        [MenuItem("Fall Seven/Level/Install or Update Full Level (Sections 03–07 + Shrine)", false, 100)]
        public static void InstallAll() => Rebuild(3);
        [MenuItem("Fall Seven/Level/Rebuild/From Section 03", false, 110)] static void From3() => Rebuild(3);
        [MenuItem("Fall Seven/Level/Rebuild/From Section 04", false, 111)] static void From4() => Rebuild(4);
        [MenuItem("Fall Seven/Level/Rebuild/From Section 05", false, 112)] static void From5() => Rebuild(5);
        [MenuItem("Fall Seven/Level/Rebuild/From Section 06", false, 113)] static void From6() => Rebuild(6);
        [MenuItem("Fall Seven/Level/Rebuild/From Section 07", false, 114)] static void From7() => Rebuild(7);
        [MenuItem("Fall Seven/Level/Rebuild/Shrine Ending Only", false, 115)] static void FromShrine() => Rebuild(8);

        [MenuItem("Fall Seven/Level/Remove Sections 03–07 + Shrine", false, 140)]
        static void RemoveAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorUtility.DisplayDialog("Remove Sections 03–07?", "Removes Sections 03–07, the shrine ending, its HUD panels and the backdrop extension. " +
                                             "Sections 01 and 02 stay. Undo is available.", "Remove", "Cancel")) return;
            var scene = EditorSceneManager.GetActiveScene();
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Remove Sections 03–07");
            for (int n = 3; n <= 8; n++) DestroyRoots(scene, RootName(n));
            DestroyRoots(scene, BackdropRoot);
            DestroyHudChildren();
            Section02Installer.RestoreEndWallAndCamera();
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Fall Seven: Sections 03–07 and the shrine removed; Section 02's end wall and camera limit restored. Save the scene to keep it.");
        }

        static string RootName(int n) => n switch { 1 => S01, 2 => S02, 3 => S03, 4 => S04, 5 => S05, 6 => S06, 7 => S07, _ => Shrine };

        // ------------------------------------------------------------------ rebuild
        static void Rebuild(int from)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Fall Seven: leave Play mode before installing the level."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (!SharedObjectsOk(scene, out string problem)) { Debug.LogError("Fall Seven: level not installed. " + problem); return; }

            if (FindRoot(scene, S02) == null)
            {
                Debug.Log("Fall Seven: Section 02 is not in this scene yet; installing it first.");
                Section02Installer.Install();
                if (FindRoot(scene, S02) == null) return;
            }
            for (int n = 3; n < from; n++)
                if (FindRoot(scene, RootName(n)) == null) { Debug.LogError("Fall Seven: " + RootName(n) + " is missing; use Install or Update Full Level."); return; }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Fall Seven level install");

            GroupSection01(scene);
            RemoveSection02EndWall(scene);
            for (int n = from; n <= 8; n++) DestroyRoots(scene, RootName(n));
            DestroyHudChildren();

            Vector2 exit = ExitOf(scene, from - 1);
            for (int n = from; n <= 7; n++)
            {
                exit = n switch
                {
                    3 => BuildSection03(exit),
                    4 => BuildSection04(exit),
                    5 => BuildSection05(exit),
                    6 => BuildSection06(exit),
                    _ => BuildSection07(exit),
                };
            }
            float levelEnd = BuildShrine(scene, exit);
            ApplyCameraAndBackdrop(scene, levelEnd);
            EnvironmentArtInstaller.ReapplyIfInstalled(scene);   // the rebuilt shrine gets its art (and hidden placeholders) back

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);

            bool ok = LevelValidator.Run(scene);
            if (EditorUtility.DisplayDialog("Fall Seven level " + (ok ? "installed" : "installed with warnings"),
                    (ok ? "All automatic checks passed." : "Some automatic checks FAILED — see the Console.") +
                    "\n\nSave the scene now? (Undo is still available until you close Unity.)", "Save scene", "Not yet"))
                EditorSceneManager.SaveScene(scene);
        }

        static bool SharedObjectsOk(UnityEngine.SceneManagement.Scene scene, out string problem)
        {
            problem = null;
            int players = Count<PlayerController>(scene), states = Count<GameState>(scene), follows = Count<CameraFollow2D>(scene);
            if (GameObject.Find("Ground_B") == null) problem = "Open the vertical slice scene first (Ground_B not found).";
            else if (players != 1) problem = "Expected exactly one daruma, found " + players + ".";
            else if (states != 1) problem = "Expected exactly one GameState, found " + states + ".";
            else if (follows != 1) problem = "Expected exactly one CameraFollow2D, found " + follows + ".";
            else if (FindHud() == null) problem = "The HUD canvas was not found.";
            return problem == null;
        }

        static Vector2 ExitOf(UnityEngine.SceneManagement.Scene scene, int n)
        {
            if (n == 2)
            {
                var gc = FindRoot(scene, S02).transform.Find("Ground_C").GetComponent<BoxCollider2D>();
                var top = gc.transform.TransformPoint(gc.offset + gc.size / 2f);
                return new Vector2(top.x, top.y);
            }
            var marker = FindRoot(scene, RootName(n)).transform.Find("Exit");
            return marker.position;
        }

        // ------------------------------------------------------------------ existing sections
        static void GroupSection01(UnityEngine.SceneManagement.Scene scene)
        {
            var root = FindRoot(scene, S01);
            if (root == null)
            {
                root = new GameObject(S01);
                Undo.RegisterCreatedObjectUndo(root, "Group Section 01");
            }
            foreach (var name in new[] { "Ground_A", "Bridge_Repairable", "Ground_B", "RespawnPoint_BeforeBridge" })
            {
                var go = FindRoot(scene, name);                  // only loose roots; already-grouped objects are left alone
                if (go != null) Undo.SetTransformParent(go.transform, root.transform, "Group Section 01");
            }
            var bridge = GameObject.Find("Bridge_Repairable");
            var bo = bridge != null ? bridge.GetComponent<RepairableObstacle>() : null;
            if (bo != null && string.IsNullOrEmpty(bo.RepairId))
            {
                var so = new SerializedObject(bo); so.FindProperty("repairId").stringValue = "S01_Bridge"; so.ApplyModifiedProperties();
            }
        }

        static void RemoveSection02EndWall(UnityEngine.SceneManagement.Scene scene)
        {
            var s2 = FindRoot(scene, S02);
            var wall = s2 != null ? s2.transform.Find("EndWall_Temporary") : null;
            if (wall != null) Undo.DestroyObjectImmediate(wall.gameObject);
        }

        // ------------------------------------------------------------------ Section 03 — Crumbling Steps
        // Entry: Ground_C's right edge (y0 = 0). A pit 10.25 wide climbs 3 units to a stone plateau.
        // Original: floating steps at +1 / +2 / +3 (the upper two narrow). Repaired: four solid stone steps, 0.75 high, no gaps.
        static Vector2 BuildSection03(Vector2 e)
        {
            float x0 = e.x, y0 = e.y;
            var root = NewRoot(S03);
            Checkpoint(root, "Checkpoint_03", x0 - 2.75f, y0);
            float plateauL = x0 + 10.25f, plateauR = x0 + 18.25f, top = y0 + 3f;
            StoneRun(root, "Ground_03_Plateau", plateauL, plateauR, top);
            PitShade(root, x0, plateauL, y0);

            var ob = NewObstacle(root, "CrumblingSteps_Repairable", "S03_CrumblingSteps", new Vector3(x0 + 5f, y0));
            var crumbly = new Color(0.86f, 0.82f, 0.86f);
            Floating(ob.original, "Step_A", x0 + 1.5f, x0 + 3.3f, y0 + 1f, true, Color.white);
            Floating(ob.original, "Step_B_Narrow", x0 + 4.8f, x0 + 6.0f, y0 + 2f, true, crumbly);
            Floating(ob.original, "Step_C_Narrow", x0 + 7.5f, x0 + 8.9f, y0 + 3f, true, crumbly);

            float[] edges = { x0, x0 + 2.6f, x0 + 5.2f, x0 + 7.8f, plateauL + 0.3f };     // last step overlaps the plateau
            for (int i = 0; i < 4; i++)
            {
                var step = StoneRun(ob.repaired, "Step_" + (i + 1), edges[i], edges[i + 1], y0 + 0.75f * (i + 1), Gameplay + i);
                MakeMoving(step.gameObject).Configure(RevealMode.Rise, 4.5f, 0.1f * i, 0.55f);
                Vein(step.transform, new Vector3((edges[i] + edges[i + 1]) / 2f, y0 + 0.75f * (i + 1) - 0.9f), 0.9f, Gameplay + i + 1);
            }
            FallZone(root, ob.o, x0, plateauL, y0 - 2f);
            Finish(ob, new Vector3(x0 + 5f, y0 + 1.6f), 2.6f);
            return Exit(root, plateauR, top);
        }

        // ------------------------------------------------------------------ Section 04 — Fallen Tree
        // Entry: the plateau's right edge. Gap 3.5 to a forest ledge 0.5 lower.
        // Original: a tall cedar stands at the cliff edge. Repaired: it topples across; its trunk is the walk surface.
        static Vector2 BuildSection04(Vector2 e)
        {
            float x0 = e.x, y0 = e.y;
            var root = NewRoot(S04);
            Checkpoint(root, "Checkpoint_04", x0 - 4.5f, y0);
            float farL = x0 + 3.5f, farR = x0 + 9.5f, farTop = y0 - 0.5f;
            StoneRun(root, "Ground_04_Forest", farL, farR, farTop);
            PitShade(root, x0, farL, farTop);

            // forest backdrop (placeholder trees, no colliders)
            var decor = Child(root, "Decor_ForestTrees");
            var tint = new Color(0.72f, 0.82f, 0.78f);
            float[] treeX = { x0 - 7.5f, x0 - 3.2f, farL + 2.2f, farR - 0.6f };
            for (int i = 0; i < treeX.Length; i++)
            {
                float groundY = treeX[i] < x0 ? y0 : farTop;
                var t = Tree(decor, "BackTree_" + i, new Vector3(treeX[i], groundY - 0.1f), 90f - TreeSpriteAngle, BgDecor, 0.62f + 0.08f * (i % 2));
                t.GetComponentInChildren<SpriteRenderer>().color = tint;
            }

            var ob = NewObstacle(root, "FallenTree_Repairable", "S04_FallenTree", new Vector3(x0 + 1.75f, y0));
            // the log's top edge passes through the cliff edge (x0, y0) and the far ledge at (x0 + 3.9, farTop)
            float slope = (farTop - y0) / 3.9f;
            float logAngle = Mathf.Atan(slope) * Mathf.Rad2Deg;                    // ≈ −7.3°
            var pivot = new Vector3(x0 - 0.45f, y0 - 0.45f * slope);
            float standing = 90f - TreeSpriteAngle, fallen = logAngle - TreeSpriteAngle;
            Tree(ob.original, "Tree_Standing", pivot, standing, Behind, 1f);
            var fallenTree = Tree(ob.repaired, "Tree_Fallen", pivot, fallen, Behind, 1f);

            var walk = Child(ob.repaired, "LogWalkSurface");
            walk.transform.position = Vector3.zero;                                  // points below are world coordinates
            var edge = walk.AddComponent<EdgeCollider2D>();
            const float r = 0.02f;
            edge.points = new[]
            {
                new Vector2(x0 - 0.3f, y0 - r), new Vector2(x0, y0 - r),
                new Vector2(x0 + 3.9f, farTop - r), new Vector2(x0 + 4.2f, farTop - r),
            };
            edge.edgeRadius = r;
            fallenTree.AddComponent<RevealMotion>().Configure(RevealMode.Topple, standing - fallen, 0.05f, 0.9f, edge);

            FallZone(root, ob.o, x0, farL, y0 - 3f);
            Finish(ob, new Vector3(x0 + 1.75f, y0 - 0.1f), 2.2f);
            return Exit(root, farR, farTop);
        }

        // ------------------------------------------------------------------ Section 05 — Windy Passage
        // Entry: the forest ledge's right edge. Three narrow stones (1.6 wide, gaps 2.2–2.4) at +0.5 to a landing.
        // Original: readable gusts push back while airborne. Repaired: wind at 20 % and a continuous stone causeway.
        static Vector2 BuildSection05(Vector2 e)
        {
            float x0 = e.x, y0 = e.y, top = y0 + 0.5f;
            var root = NewRoot(S05);
            Checkpoint(root, "Checkpoint_05", x0 - 3f, y0);
            float landL = x0 + 14.2f, landR = x0 + 20.2f;
            StoneRun(root, "Ground_05_Landing", landL, landR, top);
            PitShade(root, x0, landL, y0);

            var ob = NewObstacle(root, "WindyPassage_Repairable", "S05_WindyPassage", new Vector3(x0 + 7f, top));
            Floating(ob.original, "Stone_1", x0 + 2.2f, x0 + 3.8f, top, true, Color.white);
            Floating(ob.original, "Stone_2", x0 + 6.2f, x0 + 7.8f, top, true, Color.white);
            Floating(ob.original, "Stone_3", x0 + 10.2f, x0 + 11.8f, top, true, Color.white);

            var causeway = Child(ob.repaired, "Causeway");
            causeway.transform.position = new Vector3(x0 + 7f, top);
            var box = causeway.AddComponent<BoxCollider2D>();               // one surface from the ledge to the landing
            float cL = x0, cR = landL + 0.3f;
            box.size = new Vector2(cR - cL, 0.6f);
            box.offset = new Vector2((cL + cR) / 2f - (x0 + 7f), -0.3f);
            for (int i = 0; i < 7; i++)
            {
                float cx = x0 + 1.1f + i * 2.05f;
                Floating(causeway, "CausewayStone_" + i, cx - 1.1f, cx + 1.1f, top, false, Color.white);
                if (i % 2 == 1) Vein(causeway.transform, new Vector3(cx, top - 0.45f), 0.45f, VeinOrder);
            }
            MakeMoving(causeway).Configure(RevealMode.Rise, 2.5f, 0.05f, 0.6f);

            // wind
            var windGO = Child(root, "Wind");
            var streaks = new List<SpriteRenderer>();
            var streakSprite = LoadSprite("FX/fx_wind_streak_placeholder.png");
            var rng = new System.Random(5);
            for (int i = 0; i < 12; i++)
            {
                var s = SpriteObj(windGO, "Streak_" + i, streakSprite, WindOrder);
                s.transform.position = new Vector3(x0 + (float)rng.NextDouble() * 14f, top + 0.6f + (float)rng.NextDouble() * 4.2f);
                s.transform.localScale = new Vector3(0.8f + (float)rng.NextDouble() * 0.8f, 1f, 1f);
                var sr = s.GetComponent<SpriteRenderer>(); sr.color = new Color(1f, 1f, 1f, 0f);
                streaks.Add(sr);
            }
            windGO.AddComponent<WindPassage>().Configure(ob.o, Rect.MinMaxRect(x0, y0 - 1.5f, landL, y0 + 8f), streaks.ToArray());

            FallZone(root, ob.o, x0, landL, y0 - 2.5f);
            Finish(ob, new Vector3(x0 + 7f, top + 0.3f), 3f);
            return Exit(root, landR, top);
        }

        // ------------------------------------------------------------------ Section 06 — Narrow Ledge
        // Entry: the wind landing's right edge. A 1-unit ledge at +1, then the upper path at +1.5.
        // Original: one precise jump onto the ledge. Repaired: the ledge widens into a 5.2-wide stone shelf at +0.75.
        static Vector2 BuildSection06(Vector2 e)
        {
            float x0 = e.x, y0 = e.y;
            var root = NewRoot(S06);
            Checkpoint(root, "Checkpoint_06", x0 - 3.2f, y0);
            float upL = x0 + 5.2f, upR = x0 + 11.2f, upTop = y0 + 1.5f;
            StoneRun(root, "Ground_06_UpperPath", upL, upR, upTop);
            PitShade(root, x0, upL, y0);

            var ob = NewObstacle(root, "NarrowLedge_Repairable", "S06_NarrowLedge", new Vector3(x0 + 2.7f, y0 + 1f));
            Floating(ob.original, "Ledge_Narrow", x0 + 2.2f, x0 + 3.2f, y0 + 1f, true, Color.white);

            var shelf = StoneRun(ob.repaired, "Ledge_Wide", x0, upL, y0 + 0.75f);
            Vein(shelf.transform, new Vector3(x0 + 1.4f, y0 - 0.2f), 0.9f, VeinOrder);
            Vein(shelf.transform, new Vector3(x0 + 3.8f, y0 - 0.1f), 0.8f, VeinOrder);
            // grow around the narrow ledge's centre
            float centre = x0 + 2.7f;
            ReCentre(shelf.transform, centre);
            MakeMoving(shelf.gameObject).Configure(RevealMode.Grow, 1f / 5.2f, 0.05f, 0.6f);

            FallZone(root, ob.o, x0, upL, y0 - 2.5f);
            Finish(ob, new Vector3(centre, y0 + 1.2f), 2.2f);
            return Exit(root, upR, upTop);
        }

        // ------------------------------------------------------------------ Section 07 — Shrine Approach
        // Entry: the upper path's right edge. A broken approach: one final 3-unit jump on the level.
        // Repaired: three stepping stones rise and close the gap (no jump needed).
        static Vector2 BuildSection07(Vector2 e)
        {
            float x0 = e.x, y0 = e.y;
            var root = NewRoot(S07);
            Checkpoint(root, "Checkpoint_07", x0 - 3.4f, y0);
            float shrineL = x0 + 3f, shrineR = x0 + 15f;
            StoneRun(root, "Ground_07_ShrineGround", shrineL, shrineR, y0);
            PitShade(root, x0, shrineL, y0);

            var ob = NewObstacle(root, "ShrineApproach_Repairable", "S07_ShrineApproach", new Vector3(x0 + 1.5f, y0));
            // broken slabs hanging off both edges (decoration only)
            var broken = new Color(0.8f, 0.78f, 0.82f);
            var a = Floating(ob.original, "BrokenSlab_L", x0 - 0.3f, x0 + 0.7f, y0 - 0.35f, false, broken);
            a.transform.rotation = Quaternion.Euler(0f, 0f, -24f); SetOrder(a, Behind);
            var b = Floating(ob.original, "BrokenSlab_R", x0 + 2.3f, x0 + 3.2f, y0 - 0.45f, false, broken);
            b.transform.rotation = Quaternion.Euler(0f, 0f, 28f); SetOrder(b, Behind);

            var path = Child(ob.repaired, "SteppingPath");
            path.transform.position = new Vector3(x0 + 1.5f, y0);
            var box = path.AddComponent<BoxCollider2D>();
            box.size = new Vector2(3.6f, 0.6f);                 // x0 − 0.3 … x0 + 3.3: overlaps both cliff tops
            box.offset = new Vector2(0f, -0.3f);
            for (int i = 0; i < 3; i++)
            {
                float cx = x0 + 0.5f + i;
                var stone = Floating(path, "PathStone_" + i, cx - 0.68f, cx + 0.68f, y0, false, Color.white);
                Vein(stone.transform, new Vector3(cx, y0 - 0.35f), 0.35f, VeinOrder);
                var rm = stone.AddComponent<RevealMotion>();
                if (i == 2) rm.Configure(RevealMode.Rise, 3f, 0.24f, 0.5f, box);   // the path becomes solid when the last stone lands
                else rm.Configure(RevealMode.Rise, 3f, 0.12f * i, 0.5f);
            }

            FallZone(root, ob.o, x0, shrineL, y0 - 2.5f);
            Finish(ob, new Vector3(x0 + 1.5f, y0 + 0.2f), 2f);
            return Exit(root, shrineR, y0);
        }

        // ------------------------------------------------------------------ Shrine ending
        // On Section 07's shrine ground: checkpoint, torii, shrine hall, the bell on its rope, an end wall, and the ending UI.
        static float BuildShrine(UnityEngine.SceneManagement.Scene scene, Vector2 sectionSevenExit)
        {
            float groundR = sectionSevenExit.x, y = sectionSevenExit.y, groundL = groundR - 12f;
            var root = NewRoot(Shrine);
            Checkpoint(root, "Checkpoint_Shrine", groundL + 1.6f, y);

            var torii = SpriteObj(root, "Torii (placeholder)", LoadSprite("Props/spr_prop_torii_placeholder.png"), ToriiOrder);
            PlaceOnGround(torii, groundL + 3.6f, y - 0.1f);
            float hallX = groundL + 9f;
            var hall = SpriteObj(root, "ShrineHall (placeholder)", LoadSprite("Props/spr_prop_shrine_hall_placeholder.png"), ShrineHall);
            hall.transform.position = new Vector3(hallX, y);      // sprite pivot sits on its ground line

            var bellPivot = Child(root, "BellPivot");
            bellPivot.transform.position = new Vector3(hallX, y + 2.55f);
            var bell = SpriteObj(bellPivot, "Bell (placeholder)", LoadSprite("Props/spr_prop_bell_placeholder.png"), Behind);
            bell.transform.localPosition = Vector3.zero;          // sprite pivot is the top of the rope

            var wall = Child(root, "EndWall");
            wall.transform.position = new Vector3(groundR + 0.25f, y + 4f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(0.5f, 10f);

            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false; audio.spatialBlend = 0f; audio.volume = 0.8f;
            var clips = new AudioClip[8];
            for (int i = 0; i < 8; i++)
            {
                clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "sfx_bell_ring_" + (i + 1).ToString("00") + "_placeholder.wav");
                if (clips[i] == null) Debug.LogWarning("Fall Seven: missing bell sound " + (i + 1));
            }

            var eyeGlowGO = SpriteObj(root, "EyeGlow", LoadSprite("FX/fx_repair_glow.png"), OverPlayer);
            eyeGlowGO.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0f);
            var eyeGlow = eyeGlowGO.AddComponent<GlowPulse>();
            SetFloat(eyeGlow, "baseScale", 0.9f);

            // UI on the existing HUD canvas
            var hud = FindHud();
            var font = BuiltinFont();
            var ink = new Color32(0x3A, 0x2C, 0x2E, 0xFF);

            var prompt = UIObject("BellPrompt", hud.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(700f, 76f));
            var pImg = prompt.gameObject.AddComponent<Image>(); pImg.sprite = LoadSprite("UI/ui_panel_hud.png"); pImg.type = Image.Type.Sliced; pImg.raycastTarget = false;
            Label(prompt, "Text", "Press  E  or  ↓  to ring the bell", 30, FontStyle.Bold, new Color32(0xF7, 0xEB, 0xD5, 0xFF), Vector2.zero, new Vector2(680f, 70f), font);
            prompt.gameObject.SetActive(false);

            var panel = UIObject("EndingPanel", hud.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            panel.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.09f, 0.11f, 0.55f);
            var card = UIObject("Card", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 600f));
            card.gameObject.AddComponent<Image>().color = new Color(0.97f, 0.93f, 0.84f, 0.97f);
            var title = UIObject("Title_JP", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 185f), new Vector2(660f, 150f));
            var tImg = title.gameObject.AddComponent<Image>(); tImg.sprite = LoadSprite("UI/ui_title_nanakorobi_yaoki.png"); tImg.preserveAspect = true; tImg.raycastTarget = false;
            Label(card, "Subtitle", "Fall Seven, Rise Eight", 42, FontStyle.Bold, ink, new Vector2(0f, 75f), new Vector2(800f, 60f), font);
            Label(card, "Quote", "“Every fall brought you closer.”", 32, FontStyle.Italic, ink, new Vector2(0f, 15f), new Vector2(800f, 50f), font);
            var falls = Label(card, "Falls", "Falls taken: 0", 34, FontStyle.Bold, new Color32(0xB0, 0x3A, 0x2A, 0xFF), new Vector2(0f, -55f), new Vector2(800f, 50f), font);
            var btnRT = UIObject("RestartButton", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(280f, 78f));
            var btnImg = btnRT.gameObject.AddComponent<Image>(); btnImg.color = new Color32(0xC4, 0x46, 0x30, 0xFF);
            var btn = btnRT.gameObject.AddComponent<Button>(); btn.targetGraphic = btnImg;
            Label(btnRT, "Text", "Restart", 34, FontStyle.Bold, new Color32(0xFB, 0xF3, 0xE4, 0xFF), Vector2.zero, new Vector2(270f, 70f), font);
            Label(card, "Hint", "Click Restart, or press E / Enter", 22, FontStyle.Normal, new Color32(0x3A, 0x2C, 0x2E, 0xAA), new Vector2(0f, -240f), new Vector2(800f, 36f), font);
            panel.gameObject.SetActive(false);

            root.AddComponent<ShrineEnding>().Configure(bellPivot.transform, audio, clips,
                Rect.MinMaxRect(hallX - 1.4f, y - 0.3f, hallX + 1.4f, y + 2f),
                prompt.gameObject, panel.gameObject, falls, btn,
                LoadSprite("Character/spr_char_daruma_face_3q_idle_botheyes.png"), eyeGlow);

            EnsureEventSystem();
            EnsureAudioListener();
            return groundR;
        }

        // ------------------------------------------------------------------ camera & backdrop
        static void ApplyCameraAndBackdrop(UnityEngine.SceneManagement.Scene scene, float levelRight)
        {
            CameraFollow2D follow = null;
            foreach (var r in scene.GetRootGameObjects()) { var f = r.GetComponentInChildren<CameraFollow2D>(true); if (f != null) follow = f; }
            var cso = new SerializedObject(follow);
            float minX = cso.FindProperty("minX").floatValue;
            float maxX = levelRight - HalfView;
            cso.FindProperty("maxX").floatValue = maxX;
            cso.ApplyModifiedProperties();

            DestroyRoots(scene, BackdropRoot);
            var bgGO = GameObject.Find("BG_Far (temporary painted backdrop)");
            var bg = bgGO != null ? bgGO.GetComponent<SpriteRenderer>() : null;
            var px = bgGO != null ? bgGO.GetComponent<ParallaxLayer>() : null;
            if (bg == null || bg.sprite == null || px == null) return;

            var pso = new SerializedObject(px);
            float f0 = pso.FindProperty("scrollFactor").floatValue;
            float width = bg.sprite.bounds.size.x * Mathf.Abs(bgGO.transform.lossyScale.x);
            // ParallaxLayer: x = start + (1 − f)(cameraX − cameraStartX); the camera starts at minX.
            float rightmostAtEnd = bgGO.transform.position.x + (1f - f0) * (maxX - minX) + width / 2f;
            int tiles = Mathf.Max(0, Mathf.CeilToInt((maxX + HalfView + 0.3f - rightmostAtEnd) / width));
            if (tiles == 0) return;

            var root = NewRoot(BackdropRoot);
            for (int k = 1; k <= tiles; k++)
            {
                var t = SpriteObj(root, "BG_Far_Extension_" + k + " (temporary)", bg.sprite, bg.sortingOrder);
                t.transform.position = bgGO.transform.position + Vector3.right * width * k;
                t.transform.localScale = bgGO.transform.lossyScale;
                var sr = t.GetComponent<SpriteRenderer>();
                sr.flipX = (k % 2 == 1) != bg.flipX;              // mirrored so the seams match
                sr.color = bg.color;
                var p = t.AddComponent<ParallaxLayer>();
                var tso = new SerializedObject(p);
                tso.FindProperty("scrollFactor").floatValue = f0;
                tso.FindProperty("lockToCameraY").boolValue = pso.FindProperty("lockToCameraY").boolValue;
                tso.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ------------------------------------------------------------------ building blocks
        class Obstacle { public RepairableObstacle o; public GameObject original, repaired; }

        static Obstacle NewObstacle(GameObject root, string name, string id, Vector3 pos)
        {
            var go = Child(root, name);
            go.transform.position = pos;
            var ob = new Obstacle { original = Child(go, "State_Original"), repaired = Child(go, "State_Repaired") };
            ob.o = go.AddComponent<RepairableObstacle>();
            ob.o.SetRepairId(id);
            return ob;
        }

        /// <summary>Adds the gold repair glow, wires the obstacle and saves it in its unrepaired state.</summary>
        static void Finish(Obstacle ob, Vector3 glowPos, float glowScale)
        {
            var g = SpriteObj(ob.o.gameObject, "RepairGlow", LoadSprite("FX/fx_repair_glow.png"), Fx);
            g.transform.position = glowPos;
            g.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0f);
            var glow = g.AddComponent<GlowPulse>();
            SetFloat(glow, "baseScale", glowScale);
            ob.o.Configure(ob.original, ob.repaired, glow);
            ob.repaired.SetActive(false);
        }

        static RevealMotion MakeMoving(GameObject go)
        {
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            return go.AddComponent<RevealMotion>();
        }

        /// <summary>
        /// A solid stone run from x0 to x1 with its walk surface at <paramref name="top"/>, built from the existing
        /// stone modules (caps at both ends) over a tiled underfill down to <see cref="Bottom"/>, with one seamless box collider.
        /// The object's origin is the centre of its walk surface.
        /// </summary>
        static BoxCollider2D StoneRun(GameObject parent, string name, float x0, float x1, float top, int order = Gameplay)
        {
            var go = Child(parent, name);
            float cx = (x0 + x1) / 2f;
            go.transform.position = new Vector3(cx, top);
            var capL = LoadSprite("Terrain/spr_plat_stone_cap_l.png");
            var midA = LoadSprite("Terrain/spr_plat_stone_mid_a.png");
            var midB = LoadSprite("Terrain/spr_plat_stone_mid_b.png");
            var capR = LoadSprite("Terrain/spr_plat_stone_cap_r.png");
            float left = x0 - 0.1f, right = x1 + 0.1f;                 // caps have a 10 px margin
            int n = Mathf.Max(2, Mathf.CeilToInt((right - left) / 2f - 0.001f));
            for (int i = 0; i < n; i++)
            {
                float mx = i < n - 1 ? left + 2f * i : right - 2f;     // last module sits flush right (may overlap)
                var s = i == 0 ? capL : i == n - 1 ? capR : (i % 2 == 1 ? midA : midB);
                var m = SpriteObj(go, i == 0 ? "CapL" : i == n - 1 ? "CapR" : "Mid" + i, s, order);
                m.transform.localPosition = new Vector3(mx - cx, 0f, 0f);
            }
            var under = SpriteObj(go, "Underfill", LoadSprite("Terrain/spr_plat_underfill.png"), Underfill);
            var usr = under.GetComponent<SpriteRenderer>();
            usr.drawMode = SpriteDrawMode.Tiled;
            usr.size = new Vector2(x1 - x0 - 0.04f, top - 3.3f - Bottom);
            under.transform.localPosition = new Vector3(x0 + 0.02f - cx, -3.3f, 0f);

            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(x1 - x0, top - Bottom);
            box.offset = new Vector2(0f, (Bottom - top) / 2f);
            return box;
        }

        /// <summary>Moves a run's origin to world x <paramref name="cx"/> without moving anything it contains.</summary>
        static void ReCentre(Transform t, float cx)
        {
            float dx = cx - t.position.x;
            t.position += Vector3.right * dx;
            foreach (Transform c in t) c.localPosition -= Vector3.right * dx;
            var box = t.GetComponent<BoxCollider2D>();
            if (box != null) box.offset -= Vector2.right * dx;
        }

        /// <summary>A floating stone (existing sprite) with its walk surface from x0 to x1 at <paramref name="top"/>.</summary>
        static GameObject Floating(GameObject parent, string name, float x0, float x1, float top, bool collider, Color tint)
        {
            var go = Child(parent, name);
            go.transform.position = new Vector3((x0 + x1) / 2f, top);
            float sx = (x1 - x0) / FloatTopWidth, sy = Mathf.Clamp(sx, 0.75f, 1f);
            var art = SpriteObj(go, "Art", LoadSprite("Terrain/spr_plat_floating.png"), Gameplay);
            art.transform.localScale = new Vector3(sx, sy, 1f);
            art.GetComponent<SpriteRenderer>().color = tint;
            if (collider)
            {
                var box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(x1 - x0, 0.5f);
                box.offset = new Vector2(0f, -0.25f);
            }
            return go;
        }

        static void SetOrder(GameObject go, int order)
        {
            foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true)) sr.sortingOrder = order;
        }

        /// <summary>A cedar whose trunk-top-at-base sits on <paramref name="pivot"/>, rotated by <paramref name="angle"/> degrees.</summary>
        static GameObject Tree(GameObject parent, string name, Vector3 pivot, float angle, int order, float scale)
        {
            var go = Child(parent, name);
            go.transform.position = pivot;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            go.transform.localScale = Vector3.one * scale;
            var art = SpriteObj(go, "Art (placeholder)", LoadSprite("Obstacles/spr_obs_tree_cedar_placeholder.png"), order);
            art.transform.localPosition = new Vector3(TreeHalfW, -TreeBaseTopY, 0f);
            return go;
        }

        static void Vein(Transform parent, Vector3 worldPos, float scale, int order)
        {
            var v = SpriteObj(parent.gameObject, "GoldSeam", LoadSprite("FX/fx_kintsugi_vein.png"), order);
            v.transform.position = worldPos;
            v.transform.localScale = new Vector3(scale / Mathf.Max(0.01f, parent.lossyScale.x), scale / Mathf.Max(0.01f, parent.lossyScale.y), 1f);
        }

        static void PitShade(GameObject root, float xL, float xR, float topY)
        {
            var s = LoadSprite("Terrain/spr_haz_pitshade.png");
            if (s == null) return;
            var p = SpriteObj(root, "PitShade", s, Hazard);
            p.transform.position = new Vector3((xL + xR) / 2f, topY - 7f);
            var sr = p.GetComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(xR - xL + 0.4f, 6.8f);
        }

        static void FallZone(GameObject root, RepairableObstacle cause, float xL, float xR, float topY)
        {
            var z = Child(root, "FallZone");
            z.transform.position = new Vector3((xL + xR) / 2f, topY - 1f);
            var b = z.AddComponent<BoxCollider2D>(); b.isTrigger = true; b.size = new Vector2(xR - xL, 2f);
            z.AddComponent<FallZone>().Configure(cause);
        }

        static void Checkpoint(GameObject root, string name, float x, float groundY)
        {
            var c = Child(root, name);
            c.transform.position = new Vector3(x, groundY + 0.05f);
            var b = c.AddComponent<BoxCollider2D>(); b.isTrigger = true; b.size = new Vector2(0.6f, 4f); b.offset = new Vector2(0f, 1.5f);
            c.AddComponent<RespawnPoint>();
        }

        static Vector2 Exit(GameObject root, float x, float y)
        {
            Child(root, "Exit").transform.position = new Vector3(x, y);
            return new Vector2(x, y);
        }

        static void PlaceOnGround(GameObject spriteGO, float x, float groundY)
        {
            var sr = spriteGO.GetComponent<SpriteRenderer>();
            float below = sr.sprite != null ? sr.sprite.bounds.min.y : 0f;
            spriteGO.transform.position = new Vector3(x, groundY - below);
        }

        // ------------------------------------------------------------------ scene helpers
        static GameObject NewRoot(string name)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Fall Seven level");
            return go;
        }

        static GameObject Child(GameObject parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        static GameObject SpriteObj(GameObject parent, string name, Sprite s, int order)
        {
            var go = Child(parent, name);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            return go;
        }

        public static GameObject FindRoot(UnityEngine.SceneManagement.Scene scene, string name)
        {
            foreach (var go in scene.GetRootGameObjects()) if (go.name == name) return go;
            return null;
        }

        static void DestroyRoots(UnityEngine.SceneManagement.Scene scene, string name)
        {
            foreach (var go in scene.GetRootGameObjects()) if (go.name == name) Undo.DestroyObjectImmediate(go);
        }

        static GameObject FindHud()
        {
            var hud = GameObject.Find("HUD");
            return hud != null && hud.GetComponent<Canvas>() != null ? hud : null;
        }

        static void DestroyHudChildren()
        {
            var hud = FindHud();
            if (hud == null) return;
            foreach (var n in new[] { "BellPrompt", "EndingPanel" })
            {
                Transform t;
                while ((t = hud.transform.Find(n)) != null) Undo.DestroyObjectImmediate(t.gameObject);
            }
        }

        static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
            Undo.RegisterCreatedObjectUndo(es, "Fall Seven EventSystem");
        }

        static void EnsureAudioListener()
        {
            if (Object.FindFirstObjectByType<AudioListener>(FindObjectsInactive.Include) != null) return;
            var cam = Object.FindFirstObjectByType<CameraFollow2D>(FindObjectsInactive.Include);
            if (cam != null) Undo.AddComponent<AudioListener>(cam.gameObject);
        }

        static int Count<T>(UnityEngine.SceneManagement.Scene scene) where T : Component
        {
            int n = 0;
            foreach (var r in scene.GetRootGameObjects()) n += r.GetComponentsInChildren<T>(true).Length;
            return n;
        }

        static void SetFloat(Object target, string prop, float value)
        {
            var so = new SerializedObject(target); so.FindProperty(prop).floatValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Sprite LoadSprite(string rel)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(Art + rel);
            if (s == null) Debug.LogWarning("Fall Seven: missing sprite " + Art + rel);
            return s;
        }

        // ------------------------------------------------------------------ UI helpers
        static RectTransform UIObject(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        static Text Label(RectTransform parent, string name, string text, int size, FontStyle style, Color color, Vector2 pos, Vector2 box, Font font)
        {
            var rt = UIObject(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style; t.color = color; t.text = text;
            t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        static Font BuiltinFont()
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
            return f;
        }
    }
}
