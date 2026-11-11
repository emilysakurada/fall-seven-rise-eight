using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FallSevenRiseEight.EditorTools
{
    /// <summary>
    /// Menu: Fall Seven ▸ Sections ▸ Install or Update Section 02 (Rising Stone).
    ///
    /// Additive and idempotent. It works only in the scene that is already open, never creates or saves over a scene,
    /// and owns exactly one root object: <c>Section_02_RisingStone</c>. Rerunning it replaces that root (so nothing
    /// is ever duplicated) and recomputes the two shared settings it needs from scratch:
    ///   • the camera's right limit (CameraFollow2D.maxX)
    ///   • the far backdrop's start x, so the painted backdrop still covers the frame at the new right limit.
    /// Every change is undoable (Ctrl/Cmd+Z). Save the scene afterwards.
    ///
    /// Layout: the pit starts at the measured right edge of Ground_B's collider, so it follows Section 01 wherever it is.
    /// </summary>
    public static class Section02Installer
    {
        const string RootName = "Section_02_RisingStone";
        const string RepairId = "S02_RisingStone";
        const string BridgeRepairId = "S01_Bridge";   // assigned to Section 01's bridge only if it has no id yet
        const string Art = "Assets/FallSevenRiseEight/Art/";

        // ---- layout (world units, 100 PPU) ----
        const float PitWidth = 3.3f;            // ≈ 83 % of the daruma's running-jump reach: hard, but fair
        const int GroundCMiddles = 4;            // CapL + 4 middles + CapR = 12 units of landing ground
        const float CheckpointBack = 2.5f;       // checkpoint this far before the pit: room to reach full speed
        const float DeckOverlap = 0.30f;         // stone's walk collider continues this far onto each cliff top
        const float DeckRadius = 0.02f;
        const float StoneSurfaceFromTop = 0.18f; // walk surface is 18 px below the top of the stone art (same as terrain)
        const float HalfViewWidth = 9.6f;        // ortho 5.4 at 16:9, as in VerticalSliceBuilder
        const float BackdropMargin = 0.2f;

        // sorting orders (same table as VerticalSliceBuilder)
        const int Hazard = -5, Gameplay = 0, Fx = 5;

        // ------------------------------------------------------------------ menu
        [MenuItem("Fall Seven/Sections/Install or Update Section 02 (Rising Stone)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Fall Seven: leave Play mode before installing Section 02."); return; }
            var ctx = SceneContext.Find(out string problem);
            if (ctx == null) { Debug.LogError("Fall Seven: Section 02 not installed. " + problem); return; }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Install Section 02");

            RemoveRoots(ctx.scene);                                     // idempotent: one section root, ever
            var layout = Layout.From(ctx.groundB);
            bool later = LaterSectionsInstalled();
            var root = BuildSection(layout, withEndWall: !later);
            Undo.RegisterCreatedObjectUndo(root, "Install Section 02");

            AssignRepairIds(ctx, root.GetComponentInChildren<RepairableObstacle>(true));
            if (later) Debug.Log("Fall Seven: Sections 03+ are installed, so the level installer keeps managing the camera limit and backdrop.");
            else ApplyCameraAndBackdrop(ctx, layout.groundCRight);

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(ctx.scene);
            Selection.activeGameObject = root;

            bool ok = Validate(ctx);
            Debug.Log("Fall Seven: Section 02 installed (pit " + layout.gapL.ToString("F2") + " → " + layout.gapR.ToString("F2")
                      + "). " + (ok ? "All checks passed. " : "Some checks FAILED, see above. ") + "Save the scene to keep it.");
        }

        [MenuItem("Fall Seven/Sections/Validate Section 02")]
        public static void ValidateMenu()
        {
            var ctx = SceneContext.Find(out string problem);
            if (ctx == null) { Debug.LogError("Fall Seven: " + problem); return; }
            Validate(ctx);
        }

        [MenuItem("Fall Seven/Sections/Remove Section 02")]
        public static void Remove()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var ctx = SceneContext.Find(out string problem);
            if (ctx == null) { Debug.LogError("Fall Seven: " + problem); return; }
            if (LaterSectionsInstalled()) { Debug.LogError("Fall Seven: Sections 03+ start at the end of Section 02. Remove them first (Fall Seven ▸ Level ▸ Remove Sections 03–07 + Shrine)."); return; }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Remove Section 02");
            RemoveRoots(ctx.scene);
            ApplyCameraAndBackdrop(ctx, SurfaceRight(ctx.groundB));     // back to the Section 01 limits
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(ctx.scene);
            Debug.Log("Fall Seven: Section 02 removed; camera and backdrop restored to the Section 01 limits. Save the scene to keep it.");
        }

        // ------------------------------------------------------------------ scene context
        /// <summary>The existing Section 01 objects the installer depends on. It never creates any of these.</summary>
        class SceneContext
        {
            public UnityEngine.SceneManagement.Scene scene;
            public BoxCollider2D groundB;
            public CameraFollow2D follow;
            public Transform backdrop;
            public RepairableObstacle bridge;

            public static SceneContext Find(out string problem)
            {
                problem = null;
                var c = new SceneContext { scene = EditorSceneManager.GetActiveScene() };
                var gb = GameObject.Find("Ground_B");
                c.groundB = gb != null ? gb.GetComponent<BoxCollider2D>() : null;
                var cams = Object.FindObjectsByType<CameraFollow2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                c.follow = cams.Length == 1 ? cams[0] : null;
                var bridgeGO = GameObject.Find("Bridge_Repairable");
                c.bridge = bridgeGO != null ? bridgeGO.GetComponent<RepairableObstacle>() : null;
                var bg = GameObject.Find("BG_Far (temporary painted backdrop)");
                c.backdrop = bg != null ? bg.transform : null;

                if (c.groundB == null) problem = "Open the vertical slice scene first (Ground_B with a BoxCollider2D was not found).";
                else if (c.follow == null) problem = "Expected exactly one CameraFollow2D, found " + cams.Length + ".";
                else if (Object.FindObjectsByType<GameState>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length != 1) problem = "Expected exactly one GameState.";
                else if (Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length != 1) problem = "Expected exactly one daruma (PlayerController).";
                return problem == null ? c : null;
            }
        }

        static bool LaterSectionsInstalled() => GameObject.Find("Section_03_CrumblingSteps") != null;

        /// <summary>Used by the level installer after it removes Sections 03+: puts back the end wall and Section 02's camera limit.</summary>
        public static void RestoreEndWallAndCamera()
        {
            var ctx = SceneContext.Find(out string problem);
            if (ctx == null) { Debug.LogError("Fall Seven: " + problem); return; }
            GameObject root = null; foreach (var go in ctx.scene.GetRootGameObjects()) if (go.name == RootName) root = go;
            if (root == null) return;
            var layout = Layout.From(ctx.groundB);
            if (root.transform.Find("EndWall_Temporary") == null)
                Undo.RegisterCreatedObjectUndo(CreateEndWall(root, layout), "Restore Section 02 end wall");
            ApplyCameraAndBackdrop(ctx, layout.groundCRight);
        }

        static GameObject CreateEndWall(GameObject root, Layout l)
        {
            var wall = new GameObject("EndWall_Temporary");
            wall.transform.SetParent(root.transform, false);
            wall.transform.position = new Vector3(l.groundCRight + 0.25f, l.walkY + 4f, 0f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(0.5f, 10f);
            return wall;
        }

        static void RemoveRoots(UnityEngine.SceneManagement.Scene scene)
        {
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == RootName) Undo.DestroyObjectImmediate(go);
        }

        // ------------------------------------------------------------------ layout
        struct Layout
        {
            public float gapL, gapR, walkY, groundCStart, groundCRight;
            public float Mid => (gapL + gapR) / 2f;

            public static Layout From(BoxCollider2D groundB)
            {
                var l = new Layout { gapL = SurfaceRight(groundB), walkY = SurfaceTop(groundB) };
                l.gapR = l.gapL + PitWidth;
                l.groundCStart = l.gapR - 0.1f;                                  // stone caps have a 10 px margin
                l.groundCRight = l.groundCStart + 2f * (GroundCMiddles + 2) - 0.1f;
                return l;
            }
        }

        static float SurfaceLeft(BoxCollider2D c)  => c.transform.TransformPoint(c.offset - c.size / 2f).x;
        static float SurfaceRight(BoxCollider2D c) => c.transform.TransformPoint(c.offset + c.size / 2f).x;
        static float SurfaceTop(BoxCollider2D c)   => c.transform.TransformPoint(c.offset + c.size / 2f).y;

        // ------------------------------------------------------------------ build
        static GameObject BuildSection(Layout l, bool withEndWall)
        {
            var root = new GameObject(RootName);

            BuildGround(root, "Ground_C", l.groundCStart, GroundCMiddles, l.walkY);

            // dark mist down the pit, tucked slightly behind both walls (as under the bridge)
            var pitSprite = LoadSprite("Terrain/spr_haz_pitshade.png");
            if (pitSprite != null)
            {
                var p = NewSprite("PitShade", pitSprite, Hazard, root.transform);
                p.transform.position = new Vector3(l.Mid, l.walkY - 7f, 0f);
                var sr = p.GetComponent<SpriteRenderer>();
                sr.drawMode = SpriteDrawMode.Sliced;
                sr.size = new Vector2(PitWidth + 0.4f, 6.8f);
            }

            // ---- the obstacle: an open pit that becomes a risen stone ----
            var obstacleGO = new GameObject("RisingStone_Repairable");
            obstacleGO.transform.SetParent(root.transform, false);
            obstacleGO.transform.position = new Vector3(l.Mid, l.walkY, 0f);

            var original = new GameObject("State_Original");               // the open pit: nothing to draw or collide with
            original.transform.SetParent(obstacleGO.transform, false);

            var repaired = new GameObject("State_Repaired");
            repaired.transform.SetParent(obstacleGO.transform, false);

            var stone = new GameObject("RisingStone");                     // the moving part: body, collider and art
            stone.transform.SetParent(repaired.transform, false);
            var rb = stone.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            stone.AddComponent<RisingPlatform>();

            // walk surface: one edge, flush with both cliff tops and overlapping them, so there is no seam to snag on
            var edge = stone.AddComponent<EdgeCollider2D>();
            float half = PitWidth / 2f + DeckOverlap;
            edge.points = new[] { new Vector2(-half, -DeckRadius), new Vector2(half, -DeckRadius) };
            edge.edgeRadius = DeckRadius;

            var stoneSprite = LoadSprite("Obstacles/spr_obs_risingstone.png");
            var art = NewSprite("Art", stoneSprite, Gameplay, stone.transform);
            if (stoneSprite != null)   // place the painted walk surface exactly on the collider, centred in the pit
                art.transform.localPosition = new Vector3(-stoneSprite.bounds.center.x, -(stoneSprite.bounds.max.y - StoneSurfaceFromTop), 0f);

            var glowGO = NewSprite("RepairGlow", LoadSprite("FX/fx_repair_glow.png"), Fx, obstacleGO.transform);
            glowGO.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            glowGO.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0f);
            var glow = glowGO.AddComponent<GlowPulse>();
            var gso = new SerializedObject(glow); gso.FindProperty("baseScale").floatValue = 1.8f; gso.ApplyModifiedPropertiesWithoutUndo();

            var obstacle = obstacleGO.AddComponent<RepairableObstacle>();
            obstacle.Configure(original, repaired, glow);
            obstacle.SetRepairId(RepairId);
            repaired.SetActive(false);                                      // saved in its unrepaired state

            // falls into the pit are credited to this obstacle only
            var zone = new GameObject("FallZone_Pit");
            zone.transform.SetParent(obstacleGO.transform, false);
            zone.transform.position = new Vector3(l.Mid, l.walkY - 3f, 0f);
            var zb = zone.AddComponent<BoxCollider2D>(); zb.isTrigger = true; zb.size = new Vector2(PitWidth, 2f);
            zone.AddComponent<FallZone>().Configure(obstacle);

            // checkpoint on Ground_B before the pit (same trigger shape as Section 01's)
            var rp = new GameObject("RespawnPoint_BeforePit");
            rp.transform.SetParent(root.transform, false);
            rp.transform.position = new Vector3(l.gapL - CheckpointBack, l.walkY + 0.05f, 0f);
            var rpBox = rp.AddComponent<BoxCollider2D>(); rpBox.isTrigger = true; rpBox.size = new Vector2(0.6f, 4f); rpBox.offset = new Vector2(0f, 1.5f);
            rp.AddComponent<RespawnPoint>();

            // temporary invisible wall at the end of Ground_C until Section 03 exists
            if (withEndWall) CreateEndWall(root, l);

            return root;
        }

        /// <summary>Same module layout and single seamless collider as VerticalSliceBuilder.BuildGround.</summary>
        static void BuildGround(GameObject parent, string name, float startX, int middles, float walkY)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent.transform, false);
            g.transform.position = new Vector3(0f, walkY, 0f);
            var capL = LoadSprite("Terrain/spr_plat_stone_cap_l.png");
            var midA = LoadSprite("Terrain/spr_plat_stone_mid_a.png");
            var midB = LoadSprite("Terrain/spr_plat_stone_mid_b.png");
            var capR = LoadSprite("Terrain/spr_plat_stone_cap_r.png");
            float x = startX;
            NewSprite("CapL", capL, Gameplay, g.transform).transform.localPosition = new Vector3(x, 0f, 0f); x += 2f;
            for (int i = 0; i < middles; i++)
            { NewSprite("Mid" + i, i % 2 == 0 ? midA : midB, Gameplay, g.transform).transform.localPosition = new Vector3(x, 0f, 0f); x += 2f; }
            NewSprite("CapR", capR, Gameplay, g.transform).transform.localPosition = new Vector3(x, 0f, 0f); x += 2f;

            float left = startX + 0.1f, right = x - 0.1f;
            var box = g.AddComponent<BoxCollider2D>();
            box.size = new Vector2(right - left, 3.42f);
            box.offset = new Vector2((left + right) / 2f, -1.71f);
        }

        // ------------------------------------------------------------------ shared settings
        static void AssignRepairIds(SceneContext ctx, RepairableObstacle pit)
        {
            if (ctx.bridge != null && string.IsNullOrEmpty(ctx.bridge.RepairId))
            {
                var so = new SerializedObject(ctx.bridge);
                so.FindProperty("repairId").stringValue = BridgeRepairId;   // id only; the bridge's state is untouched
                so.ApplyModifiedProperties();
            }
            if (pit != null && pit.RepairId != RepairId) pit.SetRepairId(RepairId);
        }

        /// <summary>Sets the camera's right limit for a level ending at <paramref name="levelRight"/>, and shifts the
        /// far backdrop's start just enough to keep the frame covered. Computed from scratch, so reruns give the same result.</summary>
        static void ApplyCameraAndBackdrop(SceneContext ctx, float levelRight)
        {
            var cso = new SerializedObject(ctx.follow);
            float minX = cso.FindProperty("minX").floatValue;
            float sectionOneMax = SurfaceRight(ctx.groundB) - HalfViewWidth;
            float maxX = Mathf.Max(sectionOneMax, levelRight - HalfViewWidth);
            cso.FindProperty("maxX").floatValue = maxX;
            cso.ApplyModifiedProperties();

            if (ctx.backdrop == null) return;
            var sr = ctx.backdrop.GetComponent<SpriteRenderer>();
            var px = ctx.backdrop.GetComponent<ParallaxLayer>();
            if (sr == null || sr.sprite == null || px == null) return;
            float f = new SerializedObject(px).FindProperty("scrollFactor").floatValue;
            float halfW = sr.sprite.bounds.extents.x * Mathf.Abs(ctx.backdrop.lossyScale.x);

            // ParallaxLayer: backdrop x = start + (1 − f)·(camera x − camera start x); the camera starts at minX
            float needAtRight = maxX + HalfViewWidth + BackdropMargin - halfW - (1f - f) * (maxX - minX);
            float allowedAtLeft = minX - HalfViewWidth - BackdropMargin + halfW;
            float startX = Mathf.Max(minX, needAtRight);                    // minX = where VerticalSliceBuilder puts it
            if (startX > allowedAtLeft)
                Debug.LogWarning("Fall Seven: the far backdrop is too narrow to cover the whole camera range; it will show a strip of sky colour at one end.");
            startX = Mathf.Min(startX, Mathf.Max(minX, allowedAtLeft));
            Undo.RecordObject(ctx.backdrop, "Section 02 backdrop");
            var p = ctx.backdrop.position; p.x = startX; ctx.backdrop.position = p;
        }

        // ------------------------------------------------------------------ validation
        static bool Validate(SceneContext ctx)
        {
            var log = new System.Text.StringBuilder();
            bool ok = true;
            void Check(bool pass, string what) { ok &= pass; log.AppendLine((pass ? "  ok    " : "  FAIL  ") + what); }

            // one of everything shared
            int Count<T>() where T : Component { int n = 0; foreach (var r in ctx.scene.GetRootGameObjects()) n += r.GetComponentsInChildren<T>(true).Length; return n; }
            Check(Count<PlayerController>() == 1, "one daruma (" + Count<PlayerController>() + ")");
            Check(Count<GameState>() == 1, "one GameState (" + Count<GameState>() + ")");
            Check(Count<Camera>() == 1, "one camera (" + Count<Camera>() + ")");
            Check(Count<FallHUD>() == 1, "one HUD (" + Count<FallHUD>() + ")");
            int roots = 0; foreach (var go in ctx.scene.GetRootGameObjects()) if (go.name == RootName) roots++;
            Check(roots == 1, "one " + RootName + " (" + roots + ")");
            if (roots != 1) { Debug.LogError("Fall Seven: Section 02 check FAILED\n" + log); return false; }

            GameObject root = null; foreach (var go in ctx.scene.GetRootGameObjects()) if (go.name == RootName) root = go;
            var pit = root.GetComponentInChildren<RepairableObstacle>(true);

            // repair ids: present and unique
            var ids = new HashSet<string>(); bool unique = true;
            foreach (var o in Object.FindObjectsByType<RepairableObstacle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (string.IsNullOrEmpty(o.RepairId) || !ids.Add(o.RepairId)) unique = false;
            Check(unique, "repair ids present and unique (" + string.Join(", ", ids) + ")");

            // each fall zone credits its own obstacle
            Check(ZoneCause("FallZone_Pit", root.transform) == pit, "pit fall zone repairs " + RepairId + " only");
            if (ctx.bridge != null)
                Check(ZoneCause("FallZone_BridgeGap", ctx.bridge.transform) == ctx.bridge, "bridge fall zone still repairs the bridge only");

            // jump: hard but possible
            PlayerController pc = null; foreach (var r in ctx.scene.GetRootGameObjects()) { var c = r.GetComponentInChildren<PlayerController>(true); if (c != null) pc = c; }
            var ps = new SerializedObject(pc);
            float speed = ps.FindProperty("moveSpeed").floatValue, h = ps.FindProperty("jumpHeight").floatValue;
            float g = Mathf.Abs(Physics2D.gravity.y) * ps.FindProperty("gravityScale").floatValue;
            float tUp = Mathf.Sqrt(2f * h / g), tDown = Mathf.Sqrt(2f * h / (g * ps.FindProperty("fallGravityMultiplier").floatValue));
            float reach = speed * (tUp + tDown), ratio = PitWidth / reach;
            Check(ratio > 0.6f && ratio < 0.9f, "pit " + PitWidth.ToString("F2") + " vs running-jump reach " + reach.ToString("F2")
                                               + " (" + (ratio * 100f).ToString("F0") + " %: needs a run-up and a held jump)");

            // colliders in both states
            var layout = Layout.From(ctx.groundB);
            var original = pit.transform.Find("State_Original").gameObject;
            var repaired = pit.transform.Find("State_Repaired").gameObject;
            bool wasO = original.activeSelf, wasR = repaired.activeSelf;
            original.SetActive(true); repaired.SetActive(false);
            bool openOk = Probe(layout, true, log);
            original.SetActive(false); repaired.SetActive(true);
            bool closedOk = Probe(layout, false, log);
            ok = ok && openOk && closedOk;
            original.SetActive(wasO); repaired.SetActive(wasR);
            Physics2D.SyncTransforms();

            string msg = "Fall Seven: Section 02 check " + (ok ? "PASSED" : "FAILED") + "\n" + log;
            if (ok) Debug.Log(msg); else Debug.LogError(msg);
            return ok;
        }

        static RepairableObstacle ZoneCause(string zoneName, Transform under)
        {
            foreach (var z in under.GetComponentsInChildren<FallZone>(true))
                if (z.name == zoneName) return new SerializedObject(z).FindProperty("cause").objectReferenceValue as RepairableObstacle;
            return null;
        }

        /// <summary>Downward raycasts every 1 cm across the pit (triggers ignored).</summary>
        static bool Probe(Layout l, bool open, System.Text.StringBuilder log)
        {
            Physics2D.SyncTransforms();
            var filter = new ContactFilter2D { useTriggers = false };
            var hits = new RaycastHit2D[4];
            int holes = 0, missing = 0, blocked = 0; float maxErr = 0f, maxStep = 0f, prev = float.NaN;
            for (float x = l.gapL - 1f; x <= l.gapR + 1f; x += 0.01f)
            {
                bool inPit = x > l.gapL + 0.03f && x < l.gapR - 0.03f;
                if (open && !inPit && x > l.gapL - 0.03f && x < l.gapR + 0.03f) { prev = float.NaN; continue; }   // wall corners
                int n = Physics2D.Raycast(new Vector2(x, l.walkY + 1f), Vector2.down, filter, hits, 1.5f);
                if (n == 0) { if (open && inPit) holes++; else missing++; prev = float.NaN; continue; }
                if (open && inPit) { blocked++; continue; }
                float y = hits[0].point.y;
                maxErr = Mathf.Max(maxErr, Mathf.Abs(y - l.walkY));
                if (!float.IsNaN(prev)) maxStep = Mathf.Max(maxStep, Mathf.Abs(y - prev));
                prev = y;
            }
            bool pass = missing == 0 && blocked == 0 && maxErr < 0.005f && maxStep < 0.004f && (!open || holes > 0);
            log.AppendLine((pass ? "  ok    " : "  FAIL  ") + (open ? "unrepaired: pit is open" : "repaired: stone is a flush, continuous walk surface")
                           + " (surface error " + maxErr.ToString("F4") + ", largest step " + maxStep.ToString("F4")
                           + (open ? ", open samples " + holes : "") + (missing + blocked > 0 ? ", unexpected " + (missing + blocked) : "") + ")");
            return pass;
        }

        // ------------------------------------------------------------------ helpers
        static Sprite LoadSprite(string relPath)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(Art + relPath);
            if (s == null) Debug.LogWarning("Fall Seven: missing sprite " + Art + relPath);
            return s;
        }

        static GameObject NewSprite(string name, Sprite s, int order, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            return go;
        }
    }
}
