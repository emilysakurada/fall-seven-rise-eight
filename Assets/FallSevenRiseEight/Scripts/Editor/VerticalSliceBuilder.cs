using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace FallSevenRiseEight.EditorTools
{
    /// <summary>
    /// Menu: Fall Seven ▸ Build Vertical Slice Scene.
    /// Builds the first playable test from the approved sprites: start ground → repairable rope bridge → far ground,
    /// with the daruma, fall zones, a respawn point, camera follow, parallax backdrop and the fall HUD.
    /// Safe to run again — it rebuilds the scene from scratch.
    /// The bridge is fitted to the measured gap between Ground_A and Ground_B (see BridgeFit); use
    /// Fall Seven ▸ Refit Bridge In Open Scene to update only the bridge, and ▸ Validate Bridge Colliders to re-check it.
    /// </summary>
    public static class VerticalSliceBuilder
    {
        const string Root = "Assets/FallSevenRiseEight/";
        const string Art = Root + "Art/";
        const string ScenePath = Root + "Scenes/VerticalSlice.unity";

        // sorting orders (one sorting layer for the slice; maps to Frame 07's layer list)
        const int BgFar = -30, BgHaze = -20, Hazard = -5, Gameplay = 0, Fx = 5, Player = 10;

        [MenuItem("Fall Seven/Build Vertical Slice Scene")]
        public static void Build()
        {
            if (System.IO.File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Replace the vertical slice scene?",
                    "This regenerates " + ScenePath + " from scratch with only Section 01.\n\n" +
                    "Everything else in that scene — Sections 02–07, the shrine and any hand edits — will be deleted.\n\n" +
                    "To update the level without losing anything, cancel and use Fall Seven ▸ Level ▸ Install or Update Full Level.",
                    "Replace the scene", "Cancel"))
                return;
            AssetDatabase.ImportAsset(Root + "Art", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- level layout (units; walk surface is y = 0) ----------
            float groundAStart = -8f;            // left cap position
            int groundAMiddles = 5;
            var groundA = BuildGround("Ground_A", groundAStart, groundAMiddles);            // right edge 5.9
            float groundBStart = 12.25f;                                                     // terrain anchor (unchanged layout)
            var groundB = BuildGround("Ground_B", groundBStart, 6);
            float groundBEnd = SurfaceRight(groundB);
            // the bridge is fitted to the real collider edges of the two grounds, never to hand-typed numbers
            var bridge = BuildBridge(groundA, groundB);

            // ---------- player ----------
            var player = BuildPlayer(new Vector3(-5f, 0.05f, 0f));

            // respawn point just before the bridge, plus a level-wide safety net below everything
            var rp = new GameObject("RespawnPoint_BeforeBridge");
            rp.transform.position = new Vector3(3f, 0.05f, 0f);
            var rpBox = rp.AddComponent<BoxCollider2D>(); rpBox.isTrigger = true; rpBox.size = new Vector2(0.6f, 4f); rpBox.offset = new Vector2(0f, 1.5f);
            rp.AddComponent<RespawnPoint>();

            var net = new GameObject("FallZone_SafetyNet");
            net.transform.position = new Vector3((groundAStart + groundBEnd) / 2f, -7.5f, 0f);
            var netBox = net.AddComponent<BoxCollider2D>(); netBox.isTrigger = true; netBox.size = new Vector2(groundBEnd - groundAStart + 20f, 2f);
            net.AddComponent<FallZone>();

            new GameObject("GameState").AddComponent<GameState>();

            // ---------- camera & backdrop ----------
            float half = 9.6f;                                   // half view width at ortho 5.4, 16:9
            float minX = groundAStart + 0.1f + half, maxX = groundBEnd - half;
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0xA9, 0xD4, 0xE4, 0xFF);
            camGO.transform.position = new Vector3(minX, 2.2f, -10f);
            camGO.AddComponent<CameraFollow2D>().Configure(player.transform, minX, maxX, 2.2f);

            var bg = LoadSprite("Backgrounds/bg_far_temp_painted.png");
            if (bg != null)
            {
                var b = NewSprite("BG_Far (temporary painted backdrop)", bg, BgFar);
                b.transform.position = new Vector3(minX, 2.2f, 0f);
                b.transform.localScale = Vector3.one * 1.3f;
                b.AddComponent<ParallaxLayer>().Configure(0.1f);
            }
            var haze = LoadSprite("Backgrounds/bg_haze_gradient.png");
            if (haze != null)
            {
                var h = NewSprite("Haze (camera child)", haze, BgHaze);
                h.transform.SetParent(camGO.transform, false);
                h.transform.localPosition = new Vector3(0f, 0f, 10f);
                h.transform.localScale = new Vector3(62f, 2.2f, 1f);
                h.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0.5f);
            }

            BuildHUD();
            ValidateBridge(bridge);               // collider check for both bridge states (logged to the Console)

            System.IO.Directory.CreateDirectory(Root + "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Selection.activeGameObject = player;
            Debug.Log("Fall Seven: vertical slice built at " + ScenePath + ". Press Play to test.");
        }

        /// <summary>
        /// Menu: Fall Seven ▸ Refit Bridge In Open Scene.
        /// Replaces only Bridge_Repairable (sprites, deck colliders, glow, gap fall zone, pit shade) in the open scene,
        /// fitted to the current Ground_A / Ground_B colliders. Everything else in the scene is left as it is.
        /// </summary>
        [MenuItem("Fall Seven/Refit Bridge In Open Scene")]
        public static void RefitBridgeInOpenScene()
        {
            var a = GameObject.Find("Ground_A"); var b = GameObject.Find("Ground_B");
            var ca = a != null ? a.GetComponent<BoxCollider2D>() : null;
            var cb = b != null ? b.GetComponent<BoxCollider2D>() : null;
            if (ca == null || cb == null) { Debug.LogError("Fall Seven: Ground_A / Ground_B with a BoxCollider2D not found in the open scene."); return; }

            var old = GameObject.Find("Bridge_Repairable");
            int sibling = old != null ? old.transform.GetSiblingIndex() : -1;
            var parent = old != null ? old.transform.parent : null;          // e.g. Section_01_Bridge
            string id = null;
            var oldObstacle = old != null ? old.GetComponent<RepairableObstacle>() : null;
            if (oldObstacle != null) id = oldObstacle.RepairId;
            if (old != null) Undo.DestroyObjectImmediate(old);
            var bridge = BuildBridge(ca, cb);
            Undo.RegisterCreatedObjectUndo(bridge, "Refit Bridge");
            if (parent != null) Undo.SetTransformParent(bridge.transform, parent, "Refit Bridge");
            if (!string.IsNullOrEmpty(id)) bridge.GetComponent<RepairableObstacle>().SetRepairId(id);
            if (sibling >= 0) bridge.transform.SetSiblingIndex(sibling);
            EditorSceneManager.MarkSceneDirty(bridge.scene);
            Selection.activeGameObject = bridge;
            ValidateBridge(bridge);
        }

        [MenuItem("Fall Seven/Validate Bridge Colliders")]
        public static void ValidateBridgeMenu()
        {
            var bridge = GameObject.Find("Bridge_Repairable");
            if (bridge == null) { Debug.LogError("Fall Seven: no Bridge_Repairable in the open scene."); return; }
            ValidateBridge(bridge);
        }

        // ---------------------------------------------------------------- level pieces
        static BoxCollider2D BuildGround(string name, float startX, int middles)
        {
            var root = new GameObject(name);
            var capL = LoadSprite("Terrain/spr_plat_stone_cap_l.png");
            var midA = LoadSprite("Terrain/spr_plat_stone_mid_a.png");
            var midB = LoadSprite("Terrain/spr_plat_stone_mid_b.png");
            var capR = LoadSprite("Terrain/spr_plat_stone_cap_r.png");
            float x = startX;
            Place(root, "CapL", capL, x); x += 2f;
            for (int i = 0; i < middles; i++) { Place(root, "Mid" + i, i % 2 == 0 ? midA : midB, x); x += 2f; }
            Place(root, "CapR", capR, x); x += 2f;

            // one collider for the whole run of modules (no seams to snag on)
            float left = startX + 0.1f, right = x - 0.1f;          // caps have a 10 px margin
            var box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(right - left, 3.42f);
            box.offset = new Vector2((left + right) / 2f, -1.71f);
            return box;
        }

        // world-space edges of a ground's walk surface, read from its collider
        static float SurfaceLeft(BoxCollider2D c)  => c.transform.TransformPoint(c.offset - c.size / 2f).x;
        static float SurfaceRight(BoxCollider2D c) => c.transform.TransformPoint(c.offset + c.size / 2f).x;
        static float SurfaceTop(BoxCollider2D c)   => c.transform.TransformPoint(c.offset + c.size / 2f).y;

        static void Place(GameObject parent, string name, Sprite s, float x)
        {
            var go = NewSprite(name, s, Gameplay);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = new Vector3(x, 0f, 0f);
        }

        // ---------------------------------------------------------------- bridge
        // Bridge sprite anatomy, measured from spr_obs_bridge_original/_repaired.png (650×195 px, 100 PPU).
        // Pivot (0, 0.573) = left edge of the image, at the height where the planks meet the posts.
        // Both states are painted on the same canvas, so they share every number below and one anchor.
        const float SpritePostL = 0.312f;      // left post centre  (px 18–44)
        const float SpritePostR = 6.188f;      // right post centre (px 605–631)
        const float SpriteBreakL = 2.106f;     // original: end of the last solid plank before the break
        const float SpriteBreakR = 3.484f;     // original: start of the first solid plank after the break
        const float SpriteGoldCentre = 2.79f;  // repaired: centre of the three gilded planks

        // fitting rules
        const float PostInset = 0.35f;         // each post stands this far back from the cliff edge, on the stone
        const float DeckOverlap = 0.30f;       // deck collider continues this far onto each platform, flush with its top
        const float DeckRadius = 0.02f;        // edge-collider skin; points are lowered by it so the surface is exact
        const float DeckStep = 0.2f;           // collider sample spacing along the sagging part
        const int BridgeOrder = Gameplay - 1;  // drawn just behind the stone, so the post bases sink into the ledge
        const float PlayerWidth = 0.95f;       // daruma capsule width (matches BuildPlayer)

        /// <summary>Bridge placement, derived only from the two ground colliders.</summary>
        struct BridgeFit
        {
            public float gapL, gapR, walkY;    // cliff edges and walk height (world units)
            public float scale;                // uniform art scale so each post lands PostInset onto its platform
            public Vector2 origin;             // world position of the bridge root (= sprite pivot)

            public static BridgeFit From(BoxCollider2D a, BoxCollider2D b)
            {
                var f = new BridgeFit { gapL = SurfaceRight(a), gapR = SurfaceLeft(b), walkY = SurfaceTop(a) };
                if (Mathf.Abs(SurfaceTop(b) - f.walkY) > 0.001f)
                    Debug.LogWarning("Fall Seven: Ground_A and Ground_B tops differ (" + f.walkY.ToString("F3") + " vs "
                                     + SurfaceTop(b).ToString("F3") + "); the bridge uses Ground_A's.");
                f.scale = (f.gapR - f.gapL + 2f * PostInset) / (SpritePostR - SpritePostL);
                float x = f.gapL - PostInset - SpritePostL * f.scale;
                // lift the art so the painted plank top meets the walk surface exactly at both cliff edges
                float lift = -SagSprite((f.gapL - x) / f.scale) * f.scale;
                f.origin = new Vector2(x, f.walkY + lift);
                return f;
            }

            public float ToWorld(float spriteX) => origin.x + spriteX * scale;
            public float ToSprite(float worldX) => (worldX - origin.x) / scale;

            /// <summary>Walkable height at world x: flat on the stone, following the painted planks over the gap.</summary>
            public float DeckTop(float worldX)
            {
                if (worldX <= gapL || worldX >= gapR) return walkY;
                return origin.y + SagSprite(ToSprite(worldX)) * scale;
            }
        }

        static GameObject BuildBridge(BoxCollider2D groundA, BoxCollider2D groundB)
        {
            var fit = BridgeFit.From(groundA, groundB);
            float s = fit.scale;
            float gapMid = (fit.gapL + fit.gapR) / 2f, gapWidth = fit.gapR - fit.gapL;

            var root = new GameObject("Bridge_Repairable");
            root.transform.position = new Vector3(fit.origin.x, fit.origin.y, 0f);

            // each state = an unscaled holder for its colliders + a scaled "Art" child,
            // so both states share the same terrain anchors and collider points are plain world-unit offsets
            var original = NewBridgeState(root, "State_Original", "Obstacles/spr_obs_bridge_original.png", s);
            AddDeck(original, fit, fit.gapL - DeckOverlap, fit.ToWorld(SpriteBreakL));   // near half, up to the break
            AddDeck(original, fit, fit.ToWorld(SpriteBreakR), fit.gapR + DeckOverlap);   // far half, after the break

            var repaired = NewBridgeState(root, "State_Repaired", "Obstacles/spr_obs_bridge_repaired.png", s);
            AddDeck(repaired, fit, fit.gapL - DeckOverlap, fit.gapR + DeckOverlap);      // one continuous deck

            var glowGO = NewSprite("RepairGlow", LoadSprite("FX/fx_repair_glow.png"), Fx);
            glowGO.transform.SetParent(root.transform, false);
            glowGO.transform.localPosition = new Vector3(SpriteGoldCentre * s, 0.1f * s, 0f);
            glowGO.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0f);
            var glow = glowGO.AddComponent<GlowPulse>();
            var so = new SerializedObject(glow); so.FindProperty("baseScale").floatValue = 1.6f * s; so.ApplyModifiedPropertiesWithoutUndo();

            var obstacle = root.AddComponent<RepairableObstacle>();
            obstacle.Configure(original, repaired, glow);

            // the gap's fall zone credits falls to this bridge; it spans the whole gap, wall to wall
            var zone = new GameObject("FallZone_BridgeGap");
            zone.transform.SetParent(root.transform, false);
            zone.transform.position = new Vector3(gapMid, fit.walkY - 3f, 0f);
            var zb = zone.AddComponent<BoxCollider2D>(); zb.isTrigger = true; zb.size = new Vector2(gapWidth, 2f);
            zone.AddComponent<FallZone>().Configure(obstacle);

            // dark mist under the bridge so the gap reads as dangerous (tucked slightly behind both walls)
            var pit = LoadSprite("Terrain/spr_haz_pitshade.png");
            if (pit != null)
            {
                var p = NewSprite("PitShade", pit, Hazard);
                p.transform.SetParent(root.transform, false);
                p.transform.position = new Vector3(gapMid, fit.walkY - 7f, 0f);
                var sr = p.GetComponent<SpriteRenderer>();
                sr.drawMode = SpriteDrawMode.Sliced;
                sr.size = new Vector2(gapWidth + 0.4f, 6.8f);
            }

            Debug.Log("Fall Seven: bridge fitted to gap " + fit.gapL.ToString("F3") + " → " + fit.gapR.ToString("F3")
                      + " (width " + gapWidth.ToString("F3") + "), art scale " + s.ToString("F3")
                      + ", posts at " + (fit.gapL - PostInset).ToString("F3") + " / " + (fit.gapR + PostInset).ToString("F3")
                      + ", opening " + fit.ToWorld(SpriteBreakL).ToString("F3") + " → " + fit.ToWorld(SpriteBreakR).ToString("F3"));
            return root;
        }

        static GameObject NewBridgeState(GameObject root, string name, string sprite, float scale)
        {
            var state = new GameObject(name);
            state.transform.SetParent(root.transform, false);
            var art = NewSprite("Art", LoadSprite(sprite), BridgeOrder);
            art.transform.SetParent(state.transform, false);
            art.transform.localScale = new Vector3(scale, scale, 1f);
            return state;
        }

        /// <summary>
        /// Edge collider from world x <paramref name="fromX"/> to <paramref name="toX"/> whose surface is exactly
        /// <see cref="BridgeFit.DeckTop"/>: flush with the stone top where it overlaps a platform, following the plank sag over the gap.
        /// </summary>
        static void AddDeck(GameObject state, BridgeFit fit, float fromX, float toX)
        {
            var xs = new System.Collections.Generic.List<float> { fromX, toX };
            if (fit.gapL > fromX && fit.gapL < toX) xs.Add(fit.gapL);    // exact kink points where flat meets sag
            if (fit.gapR > fromX && fit.gapR < toX) xs.Add(fit.gapR);
            for (float x = Mathf.Max(fromX, fit.gapL) + DeckStep; x < Mathf.Min(toX, fit.gapR); x += DeckStep)
                if (!xs.Exists(k => Mathf.Abs(k - x) < DeckStep * 0.25f)) xs.Add(x);
            xs.Sort();

            var pts = new Vector2[xs.Count];
            for (int i = 0; i < xs.Count; i++)
                pts[i] = new Vector2(xs[i] - fit.origin.x, fit.DeckTop(xs[i]) - DeckRadius - fit.origin.y);
            var edge = state.AddComponent<EdgeCollider2D>();
            edge.points = pts;
            edge.edgeRadius = DeckRadius;
        }

        // plank-top height relative to the pivot, sprite-local units at scale 1:
        // plank top = 64 + 40·t(1−t) Figma units below the image top (×1.3 export, 100 PPU); t = 0 at one post, 1 at the other
        static float SagSprite(float sx)
        {
            float fx = sx * 100f / 1.3f;
            float t = Mathf.Clamp01((fx - 24f) / 452f);
            return -(40f * t * (1f - t)) * 1.3f / 100f;
        }

        /// <summary>
        /// Probes the deck in both states with downward raycasts (triggers ignored) and logs a pass/fail report:
        /// continuous support with no steps or bumps, flush joins at both cliffs, and an open break in the original.
        /// </summary>
        static bool ValidateBridge(GameObject bridge)
        {
            var ga = GameObject.Find("Ground_A"); var gb = GameObject.Find("Ground_B");
            var a = ga != null ? ga.GetComponent<BoxCollider2D>() : null;
            var b = gb != null ? gb.GetComponent<BoxCollider2D>() : null;
            var originalT = bridge.transform.Find("State_Original");
            var repairedT = bridge.transform.Find("State_Repaired");
            if (a == null || b == null || originalT == null || repairedT == null)
            { Debug.LogError("Fall Seven: bridge validation could not find the grounds or bridge states."); return false; }

            var fit = BridgeFit.From(a, b);
            var original = originalT.gameObject; var repaired = repairedT.gameObject;
            bool wasO = original.activeSelf, wasR = repaired.activeSelf;
            var log = new System.Text.StringBuilder();
            bool ok = true;

            float breakL = fit.ToWorld(SpriteBreakL), breakR = fit.ToWorld(SpriteBreakR);
            float opening = breakR - breakL;
            if (opening < PlayerWidth + 0.2f) { ok = false; log.AppendLine("  FAIL opening " + opening.ToString("F2") + " is too narrow for the daruma"); }
            else log.AppendLine("  ok   opening " + opening.ToString("F2") + " wide (daruma " + PlayerWidth.ToString("F2") + ")");

            ok &= Probe("Repaired", fit, original, repaired, false, true, float.NaN, float.NaN, log);
            ok &= Probe("Original", fit, original, repaired, true, false, breakL, breakR, log);

            original.SetActive(wasO); repaired.SetActive(wasR);
            Physics2D.SyncTransforms();

            string msg = "Fall Seven: bridge collider check " + (ok ? "PASSED" : "FAILED") + "\n" + log;
            if (ok) Debug.Log(msg); else Debug.LogError(msg);
            return ok;
        }

        static bool Probe(string label, BridgeFit fit, GameObject original, GameObject repaired, bool showOriginal, bool showRepaired,
                          float holeL, float holeR, System.Text.StringBuilder log)
        {
            original.SetActive(showOriginal); repaired.SetActive(showRepaired);
            Physics2D.SyncTransforms();

            var filter = new ContactFilter2D { useTriggers = false };      // solid colliders only (fall zones / respawn are triggers)
            var hits = new RaycastHit2D[4];
            const float dx = 0.01f;
            float x0 = fit.gapL - DeckOverlap - 0.5f, x1 = fit.gapR + DeckOverlap + 0.5f;
            float maxErr = 0f, maxStep = 0f, maxAbove = 0f, minY = float.MaxValue;
            float prevY = float.NaN; int holes = 0, missing = 0;
            bool inHole = !float.IsNaN(holeL);

            for (float x = x0; x <= x1; x += dx)
            {
                bool expectHole = inHole && x > holeL + 0.03f && x < holeR - 0.03f;
                // skip the 3 cm at each broken plank tip, where the collider's rounded end cap curves away
                if (inHole && !expectHole && x > holeL - 0.03f && x < holeR + 0.03f) { prevY = float.NaN; continue; }
                int n = Physics2D.Raycast(new Vector2(x, fit.walkY + 1f), Vector2.down, filter, hits, 1.5f);
                if (n == 0)
                {
                    if (expectHole) holes++; else missing++;
                    prevY = float.NaN; continue;
                }
                float y = hits[0].point.y;
                if (expectHole) { missing++; continue; }            // something is blocking the opening
                maxErr = Mathf.Max(maxErr, Mathf.Abs(y - fit.DeckTop(x)));
                maxAbove = Mathf.Max(maxAbove, y - fit.walkY);
                minY = Mathf.Min(minY, y);
                if (!float.IsNaN(prevY)) maxStep = Mathf.Max(maxStep, Mathf.Abs(y - prevY));
                prevY = y;
            }

            bool ok = missing == 0 && maxErr < 0.005f && maxAbove < 0.003f && maxStep < 0.004f && (!inHole || holes > 0);
            log.AppendLine("  " + (ok ? "ok  " : "FAIL") + " " + label + ": surface error " + maxErr.ToString("F4")
                           + ", largest step per 1 cm " + maxStep.ToString("F4") + ", highest point above stone " + maxAbove.ToString("F4")
                           + ", lowest deck " + (minY - fit.walkY).ToString("F3")
                           + (inHole ? ", open samples in break " + holes : "") + (missing > 0 ? ", UNEXPECTED gaps/blocks " + missing : ""));
            return ok;
        }

        static GameObject BuildPlayer(Vector3 pos)
        {
            var root = new GameObject("Daruma");
            root.transform.position = pos;
            var rb = root.AddComponent<Rigidbody2D>();
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.freezeRotation = true;
            var capsule = root.AddComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.size = new Vector2(0.95f, 1.15f);
            capsule.offset = new Vector2(0f, 0.63f);
            capsule.sharedMaterial = NoFriction();

            var visualGO = new GameObject("Visual");
            visualGO.transform.SetParent(root.transform, false);
            var body = NewSprite("Body", LoadSprite("Character/spr_char_daruma_body_3q.png"), Player);
            body.transform.SetParent(visualGO.transform, false);
            var face = NewSprite("Face", LoadSprite("Character/spr_char_daruma_face_3q_idle.png"), Player + 1);
            face.transform.SetParent(visualGO.transform, false);

            var visual = visualGO.AddComponent<DarumaVisual>();
            visual.Configure(face.GetComponent<SpriteRenderer>(),
                LoadSprite("Character/spr_char_daruma_face_3q_idle.png"),
                LoadSprite("Character/spr_char_daruma_face_3q_jump.png"),
                LoadSprite("Character/spr_char_daruma_face_3q_fall.png"),
                LoadSprite("Character/spr_char_daruma_face_3q_happy.png"));
            root.AddComponent<PlayerController>().Configure(visual);
            return root;
        }

        static PhysicsMaterial2D NoFriction()
        {
            string path = Root + "Physics/NoFriction.physicsMaterial2D";
            var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (m != null) return m;
            System.IO.Directory.CreateDirectory(Root + "Physics");
            m = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ---------------------------------------------------------------- HUD
        static void BuildHUD()
        {
            var canvasGO = new GameObject("HUD");
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGO.AddComponent<GraphicRaycaster>();          // lets the HUD buttons take mouse clicks
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = UIImage(canvasGO.transform, "FallCounter", LoadSprite("UI/ui_panel_hud.png"), new Vector2(40, -36), new Vector2(372, 96));
            panel.type = Image.Type.Sliced;

            UIImage(panel.transform, "Icon_Body", LoadSprite("Character/spr_char_daruma_body_3q.png"), new Vector2(20, -17), new Vector2(58, 62));
            UIImage(panel.transform, "Icon_Face", LoadSprite("Character/spr_char_daruma_face_3q_idle.png"), new Vector2(20, -17), new Vector2(58, 62));

            var textGO = new GameObject("Count", typeof(RectTransform));
            textGO.transform.SetParent(panel.transform, false);
            var text = textGO.AddComponent<Text>();
            text.font = BuiltinFont();
            text.fontSize = 34; text.fontStyle = FontStyle.Bold;
            text.color = new Color32(0xF7, 0xEB, 0xD5, 0xFF);
            text.text = "× 0";
            SetRect(textGO.GetComponent<RectTransform>(), new Vector2(92, -6), new Vector2(170, 50));

            var pipEmpty = LoadSprite("UI/ui_pip_empty.png");
            var pipFilled = LoadSprite("UI/ui_pip_filled.png");
            var pips = new Image[GameState.LuckyFalls];
            for (int i = 0; i < pips.Length; i++)
                pips[i] = UIImage(panel.transform, "Pip" + (i + 1), pipEmpty, new Vector2(94 + i * 22, -62), new Vector2(14, 14));

            UIImage(panel.transform, "Seal_BG", LoadSprite("UI/ui_seal_bg.png"), new Vector2(284, -4), new Vector2(88, 88));
            var track = UIImage(panel.transform, "Seal_Track", LoadSprite("UI/ui_seal_ring.png"), new Vector2(290, -10), new Vector2(76, 76));
            track.color = new Color32(0xF7, 0xEB, 0xD5, 0x40);
            var fill = UIImage(panel.transform, "Seal_Fill", LoadSprite("UI/ui_seal_ring.png"), new Vector2(290, -10), new Vector2(76, 76));
            fill.color = new Color32(0xF2, 0xCF, 0x7A, 0xFF);
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top; fill.fillClockwise = true; fill.fillAmount = 0f;
            var glow = UIImage(panel.transform, "Seal_Glow", LoadSprite("UI/ui_seal_glow.png"), new Vector2(284, -4), new Vector2(88, 88));
            glow.gameObject.SetActive(false);

            var hint = new GameObject("ControlsHint", typeof(RectTransform));
            hint.transform.SetParent(canvasGO.transform, false);
            var ht = hint.AddComponent<Text>();
            ht.font = BuiltinFont(); ht.fontSize = 22; ht.color = new Color32(0x3A, 0x2C, 0x2E, 0xCC);
            ht.text = "Move: A / D or Arrow keys      Jump: Space, W or Up";
            var hr = hint.GetComponent<RectTransform>();
            hr.anchorMin = hr.anchorMax = new Vector2(0, 0); hr.pivot = new Vector2(0, 0);
            hr.anchoredPosition = new Vector2(40, 30); hr.sizeDelta = new Vector2(900, 40);

            canvasGO.AddComponent<FallHUD>().Configure(text, pips, pipEmpty, pipFilled, fill, glow.gameObject);
        }

        static Image UIImage(Transform parent, string name, Sprite s, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = s;
            img.preserveAspect = false;
            SetRect(go.GetComponent<RectTransform>(), pos, size);
            return img;
        }

        static void SetRect(RectTransform r, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(0, 1);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        static Font BuiltinFont()
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
            return f;
        }

        // ---------------------------------------------------------------- helpers
        static Sprite LoadSprite(string relPath)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(Art + relPath);
            if (s == null) Debug.LogWarning("Fall Seven: missing sprite " + Art + relPath);
            return s;
        }

        static GameObject NewSprite(string name, Sprite s, int order)
        {
            var go = new GameObject(name);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            return go;
        }

        static void AddToBuildSettings(string path)
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Exists(s => s.path == path)) return;
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
