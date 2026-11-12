using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FallSevenRiseEight.EditorTools
{
    /// <summary>
    /// The environment-art manifest: one entry per sprite in docs/ENVIRONMENT_ART_SPEC.md.
    /// SpriteImportRules reads pivots from here, and the installer reads canvas sizes and sorting orders,
    /// so the spec, the import settings and the scene can't drift apart.
    /// </summary>
    public static class EnvironmentArtManifest
    {
        public const string Root = "Assets/FallSevenRiseEight/Art/Environment/";

        public readonly struct Entry
        {
            public readonly string name, folder; public readonly int width, height, order; public readonly Vector2 pivot; public readonly bool required;
            public Entry(string n, string f, int w, int h, float px, float py, int o, bool req)
            { name = n; folder = f; width = w; height = h; pivot = new Vector2(px, py); order = o; required = req; }
            public string Path => Root + folder + "/" + name + ".png";
        }

        // ground-standing sprites put their ground line 40 px above the canvas bottom
        static readonly Entry[] entries =
        {
            // ---- A: shrine (all hall layers share one 760×640 canvas, ground line 40 px up → pivot y 0.0625)
            new Entry("Shrine_Main",     "Shrine", 760, 640, 0.5f, 0.0625f, -3, true),
            new Entry("Shrine_Roof",     "Shrine", 760, 640, 0.5f, 0.0625f,  0, false),
            new Entry("Shrine_Entrance", "Shrine", 760, 640, 0.5f, 0.0625f, -2, false),
            new Entry("Shrine_Steps",    "Shrine", 760, 640, 0.5f, 0.0625f, -1, true),
            new Entry("Shrine_Glow",     "Shrine", 760, 640, 0.5f, 0.0625f, -2, false),
            new Entry("Shrine_Bell",     "Shrine", 160, 240, 0.5f, 232f / 240f, -1, true),   // bell + rope; hang ring 8 px below the top
            new Entry("Shrine_BellRope", "Shrine",  64, 160, 0.5f, 0.95f,   -1, false),  // optional separate rope (Shrine_Bell already includes one)
            // ---- B: torii (one 600×640 canvas, ground line 40 px up)
            new Entry("Torii_Gate",         "Torii", 600, 640, 0.5f, 0.0625f, -2, true),
            new Entry("Torii_Gate_Back",    "Torii", 600, 640, 0.5f, 0.0625f, -4, false),
            new Entry("Torii_Gate_Details", "Torii", 600, 640, 0.5f, 0.0625f, -1, false),
            // ---- C: trees (one 900×1000 canvas, trunk base centre 40 px up)
            new Entry("Tree_Spring",   "Trees", 900, 1000, 0.5f, 0.04f, -10, true),
            new Entry("Tree_Summer",   "Trees", 900, 1000, 0.5f, 0.04f, -10, true),
            new Entry("Tree_Autumn",   "Trees", 900, 1000, 0.5f, 0.04f, -10, true),
            new Entry("Tree_Winter",   "Trees", 900, 1000, 0.5f, 0.04f, -10, true),
            new Entry("Tree_Trunk",    "Trees", 900, 1000, 0.5f, 0.04f, -10, false),
            new Entry("Tree_Branches", "Trees", 900, 1000, 0.5f, 0.04f, -10, false),
            new Entry("Tree_Log",      "Trees", 1042, 195, 0.1165f, 0.6942f, -1, false),   // Section 04 fallen log; pivot = trunk base on the top (walkable) edge
            // ---- path decor: no colliders, pivot = ground line (snap Y to the path top); prefabs in Prefabs/Decor
            new Entry("Decor_Flowers_White", "Decor", 140, 80, 0.5f, 0.1f, 2, false),
            new Entry("Decor_Flowers_Yellow", "Decor", 140, 80, 0.5f, 0.1f, 2, false),
            new Entry("Decor_Flowers_Blue", "Decor", 140, 80, 0.5f, 0.1f, 2, false),
            new Entry("Decor_Moss_Small", "Decor", 48, 28, 0.5f, 0.2143f, 2, false),
            new Entry("Decor_Moss_Medium", "Decor", 96, 40, 0.5f, 0.2f, 2, false),
            new Entry("Decor_Moss_Large", "Decor", 200, 44, 0.5f, 0.1818f, 2, false),
            new Entry("Decor_Stone_Small", "Decor", 48, 32, 0.5f, 0.1875f, 2, false),
            new Entry("Decor_Stone_Medium", "Decor", 88, 52, 0.5f, 0.1538f, 2, false),
            new Entry("Decor_Stone_Large", "Decor", 160, 84, 0.5f, 0.1429f, 2, false),
            new Entry("Tree_Foreground_Spring", "Trees", 1400, 560, 0.5f, 1f, 30, true),  // hangs from the top of the frame
            new Entry("Tree_Foreground_Summer", "Trees", 1400, 560, 0.5f, 1f, 30, true),
            new Entry("Tree_Foreground_Autumn", "Trees", 1400, 560, 0.5f, 1f, 30, true),
            new Entry("Tree_Foreground_Winter", "Trees", 1400, 560, 0.5f, 1f, 30, true),
            // ---- D: props
            new Entry("Lantern_Stone",  "Props", 200, 260, 0.5f, 40f / 260f, -1, true),
            new Entry("Lantern_Wooden", "Props", 160, 280, 0.5f, 40f / 280f, -1, false),
            new Entry("Lantern_Paper",  "Props", 160, 280, 0.5f, 40f / 280f, -1, true),   // paper lantern on a post
            new Entry("Lantern_Glow",   "Props", 256, 256, 0.5f, 0.5f, 3, true),
            new Entry("Shrine_Rope",    "Props", 600, 200, 0.5f, 0.9f, -2, true),
            new Entry("Stone_Mossy",    "Props", 220, 140, 0.5f, 40f / 140f, 2, true),
            new Entry("Flower_Cluster", "Props", 200, 110, 0.5f, 30f / 110f, 2, true),
            new Entry("Grass_Cluster",  "Props", 200, 110, 0.5f, 30f / 110f, 2, true),
            new Entry("Fallen_Leaves",  "Props", 300,  90, 0.5f, 30f / 90f, 2, true),
            new Entry("Snow_Cluster",   "Props", 300, 100, 0.5f, 30f / 100f, 2, true),
            new Entry("Sakura_Petals",  "Props", 512, 256, 0.5f, 0.5f, 3, true),
            // ---- E: weather sheets (2×2, used by SeasonAtmosphere as particle textures) and seasonal skies (replace the far backdrop)
            new Entry("Weather_Petals", "Weather", 256, 256, 0.5f, 0.5f, 20, true),
            new Entry("Weather_Rain",   "Weather", 256, 256, 0.5f, 0.5f, 20, true),
            new Entry("Weather_Leaves", "Weather", 256, 256, 0.5f, 0.5f, 20, true),
            new Entry("Weather_Snow",   "Weather", 256, 256, 0.5f, 0.5f, 20, true),
            new Entry("Weather_Golden", "Weather", 256, 256, 0.5f, 0.5f, 20, true),
            new Entry("BG_Sky_Spring", "Sky", 1920, 1080, 0.5f, 0.5f, -30, true),
            new Entry("BG_Sky_Rain",   "Sky", 1920, 1080, 0.5f, 0.5f, -30, true),
            new Entry("BG_Sky_Autumn", "Sky", 1920, 1080, 0.5f, 0.5f, -30, true),
            new Entry("BG_Sky_Winter", "Sky", 1920, 1080, 0.5f, 0.5f, -30, true),
            new Entry("BG_Sky_Golden", "Sky", 1920, 1080, 0.5f, 0.5f, -30, true),
        };

        static Dictionary<string, Entry> byName;
        public static IReadOnlyList<Entry> All => entries;

        public static bool TryGet(string fileNameWithoutExtension, out Entry e)
        {
            if (byName == null) { byName = new Dictionary<string, Entry>(); foreach (var x in entries) byName[x.name] = x; }
            return byName.TryGetValue(fileNameWithoutExtension, out e);
        }

        public static Sprite Load(string name)
            => TryGet(name, out var e) ? AssetDatabase.LoadAssetAtPath<Sprite>(e.Path) : null;
    }

    /// <summary>
    /// Menu: Fall Seven ▸ Art ▸ …
    /// Layers the new environment sprites over the level without touching gameplay. Only sprites that exist in
    /// Art/Environment are used; anything missing keeps its current placeholder, so art can arrive a piece at a time.
    /// Owns one root, <c>Environment_Art</c>, plus <c>EnvArt_*</c> children under Shrine_Ending/BellPivot (so the bell
    /// still swings in the ending). Placeholders it replaces are only hidden (SpriteRenderer disabled), never deleted.
    /// No collider, trigger, obstacle, checkpoint, camera or ending setting is changed. Idempotent and undoable.
    /// </summary>
    public static class EnvironmentArtInstaller
    {
        const string RootName = "Environment_Art";
        const string SeasonPref = "FallSeven.SeasonsFollowFalls";
        const string ToriiPh = "Torii (placeholder)", HallPh = "ShrineHall (placeholder)", BellPh = "Bell (placeholder)";
        const float BellRopeDrop = 0.72f;      // rope attaches 72 px below the bell's hang point (spec)
        const float TreeScale = 0.75f;
        const float FgParallax = 1.15f;        // ParallaxLayer factor > 1 = foreground moving slightly faster than the level

        static bool FollowFalls => EditorPrefs.GetBool(SeasonPref, true);   // seasons follow falls unless switched off

        // ------------------------------------------------------------------ menus
        [MenuItem("Fall Seven/Art/Install or Update Environment Art", false, 400)]
        public static void InstallMenu() => Install(true);

        [MenuItem("Fall Seven/Art/Check Supplied Art (no scene changes)", false, 401)]
        static void CheckMenu() => Debug.Log(CheckFiles(out _));

        [MenuItem("Fall Seven/Art/Remove Environment Art (restore placeholders)", false, 420)]
        static void RemoveMenu()
        {
            var scene = EditorSceneManager.GetActiveScene();
            Undo.IncrementCurrentGroup(); int g = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Remove Environment Art");
            Remove(scene);
            Undo.CollapseUndoOperations(g);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Fall Seven: environment art removed; placeholders restored. Save the scene to keep it.");
        }

        [MenuItem("Fall Seven/Art/Seasons Follow Falls (concept-art behaviour)", false, 440)]
        static void ToggleSeasons()
        {
            EditorPrefs.SetBool(SeasonPref, !FollowFalls);
            Debug.Log("Fall Seven: seasons " + (FollowFalls ? "now follow the fall count (spring → summer → autumn → winter; spring again on the lucky 8th attempt)." : "fixed to spring.")
                      + " Run Install or Update Environment Art to apply.");
        }
        [MenuItem("Fall Seven/Art/Seasons Follow Falls (concept-art behaviour)", true)]
        static bool ToggleSeasonsCheck() { Menu.SetChecked("Fall Seven/Art/Seasons Follow Falls (concept-art behaviour)", FollowFalls); return true; }

        /// <summary>Called by LevelInstaller after a rebuild so art that was installed before stays installed.</summary>
        public static void ReapplyIfInstalled(UnityEngine.SceneManagement.Scene scene)
        {
            if (LevelInstaller.FindRoot(scene, RootName) != null) Install(false);
        }

        // ------------------------------------------------------------------ install
        static void Install(bool interactive)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Fall Seven: leave Play mode before installing art."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            var shrine = LevelInstaller.FindRoot(scene, LevelInstaller.Shrine);
            if (shrine == null) { Debug.LogError("Fall Seven: install the full level first (Shrine_Ending not found)."); return; }

            string report = CheckFiles(out int found);
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Install Environment Art");
            Remove(scene);
            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Install Environment Art");
            var log = new StringBuilder();

            // ---- anchors from the existing level (read only)
            var torii = shrine.transform.Find(ToriiPh);
            var hall = shrine.transform.Find(HallPh);
            var bellPivot = shrine.transform.Find("BellPivot");
            var shrineGround = Ground("Ground_07_ShrineGround");
            float sy = shrineGround != null ? Top(shrineGround) : (hall != null ? hall.position.y : 0f);
            float toriiX = torii != null ? torii.position.x : 0f, hallX = hall != null ? hall.position.x : 0f;

            // ---- A: shrine
            if (hall != null && EnvironmentArtManifest.Load("Shrine_Main") != null)
            {
                Hide(hall);
                var grp = Child(root, "Shrine");
                foreach (var n in new[] { "Shrine_Main", "Shrine_Entrance", "Shrine_Glow", "Shrine_Steps", "Shrine_Roof" })
                    Place(grp, n, n, new Vector3(hallX, sy), 1f, log);
                Place(grp, "Shrine_Rope", "Shrine_Rope", new Vector3(hallX, sy + 2.75f), 1f, log);   // along the front beam, above the bell
            }
            else log.AppendLine("  shrine: keeping placeholder (Shrine_Main.png not supplied)");

            if (bellPivot != null && EnvironmentArtManifest.Load("Shrine_Bell") != null)
            {
                var ph = bellPivot.Find(BellPh); if (ph != null) Hide(ph);
                // children of BellPivot, so the ending's swing moves them exactly like the placeholder
                Place(bellPivot.gameObject, "EnvArt_Bell", "Shrine_Bell", bellPivot.position, 1f, log);
                Place(bellPivot.gameObject, "EnvArt_BellRope", "Shrine_BellRope", bellPivot.position + Vector3.down * BellRopeDrop, 1f, log);
            }
            else log.AppendLine("  bell: keeping placeholder (Shrine_Bell.png not supplied)");

            // ---- B: torii
            if (torii != null && EnvironmentArtManifest.Load("Torii_Gate") != null)
            {
                Hide(torii);
                var grp = Child(root, "Torii");
                foreach (var n in new[] { "Torii_Gate_Back", "Torii_Gate", "Torii_Gate_Details" })
                    Place(grp, n, n, new Vector3(toriiX, sy - 0.05f), 1f, log);
            }
            else log.AppendLine("  torii: keeping placeholder (Torii_Gate.png not supplied)");

            // ---- C: seasonal trees (midground) — positions along existing grounds, behind everything walkable
            var trees = Child(root, "Trees");
            var treeSpots = new List<Vector3>();
            void Spot(string groundName, float frac) { var gc = Ground(groundName); if (gc != null) treeSpots.Add(new Vector3(Mathf.Lerp(Left(gc), Right(gc), frac), Top(gc) - 0.05f)); }
            Spot("Ground_A", 0.15f); Spot("Ground_B", 0.30f); Spot("Ground_C", 0.45f); Spot("Ground_05_Landing", 0.55f); Spot("Ground_07_ShrineGround", 0.95f);
            int t = 0;
            foreach (var p in treeSpots) Seasonal(trees, "Tree_" + (++t), p, TreeScale, "Tree_Spring", "Tree_Summer", "Tree_Autumn", "Tree_Winter", true, log);

            // foreground branches at the top of the frame: one near the start, one at the shrine
            var fg = Child(root, "Foreground");
            var follow = Object.FindFirstObjectByType<CameraFollow2D>(FindObjectsInactive.Include);
            if (follow != null)
            {
                var cso = new SerializedObject(follow);
                float minX = cso.FindProperty("minX").floatValue, maxX = cso.FindProperty("maxX").floatValue, camY = follow.transform.position.y;
                ForegroundBranch(fg, "Branch_Start", minX + 2f, -3.5f, minX, camY, log);
                ForegroundBranch(fg, "Branch_Shrine", maxX, 4.0f, minX, camY, log);
            }

            // ---- D: props
            var props = Child(root, "Props");
            // shrine ground 105.4–117.4: stone lantern before the torii, wooden lanterns either side of the hall entrance
            if (torii != null) Lantern(props, "StoneLantern", "Lantern_Stone", new Vector3(toriiX - 2.3f, sy - 0.05f), 1.40f, log);
            if (hall != null)
            {
                bool wooden = EnvironmentArtManifest.Load("Lantern_Wooden") != null;     // otherwise the paper lantern on a post
                string post = wooden ? "Lantern_Wooden" : "Lantern_Paper"; float lightY = wooden ? 1.80f : 1.60f;
                Lantern(props, "PostLantern_L", post, new Vector3(hallX - 2.1f, sy - 0.05f), lightY, log);
                Lantern(props, "PostLantern_R", post, new Vector3(hallX + 2.1f, sy - 0.05f), lightY, log);
            }
            string[] cycle = { "Grass_Cluster", "Flower_Cluster", "Grass_Cluster", "Stone_Mossy" };
            int k = 0;
            foreach (var gname in new[] { "Ground_A", "Ground_B", "Ground_C", "Ground_03_Plateau", "Ground_04_Forest", "Ground_05_Landing", "Ground_06_UpperPath", "Ground_07_ShrineGround" })
            {
                var g = Ground(gname); if (g == null) continue;
                float y = Top(g) - 0.08f;
                for (float x = Left(g) + 1.0f; x <= Right(g) - 1.0f; x += 4.0f, k++)
                {
                    string n = cycle[k % cycle.Length];
                    var at = new Vector3(x, y);
                    if (n == "Flower_Cluster") Seasonal(props, "Flowers_" + k, at, 1f, "Flower_Cluster", "Flower_Cluster", null, null, false, log);
                    else Place(props, n.Split('_')[0] + "_" + k, n, at, 1f, log);
                    if (k % 2 == 0) Seasonal(props, "Leaves_" + k, at + Vector3.right * 1.3f, 1f, null, null, "Fallen_Leaves", null, false, log);
                    Seasonal(props, "Snow_" + k, at + Vector3.right * 0.7f, 1f, null, null, null, "Snow_Cluster", false, log);
                }
            }
            foreach (var p in treeSpots)
                Seasonal(props, "Petals_" + (++k), p + new Vector3(1.4f, 0.9f), 1f, "Sakura_Petals", null, null, null, false, log);

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            string msg = "Fall Seven: environment art installed (" + found + "/" + EnvironmentArtManifest.All.Count + " sprites supplied; seasons "
                         + (FollowFalls ? "follow falls" : "fixed to spring") + ").\n" + report + log;
            Debug.Log(msg);
            if (interactive && EditorUtility.DisplayDialog("Environment art installed",
                    found + " of " + EnvironmentArtManifest.All.Count + " sprites were found and placed; anything missing keeps its placeholder or is skipped.\n" +
                    "See the Console for the full report.\n\nSave the scene now?", "Save scene", "Not yet"))
                EditorSceneManager.SaveScene(scene);
        }

        static void Remove(UnityEngine.SceneManagement.Scene scene)
        {
            foreach (var go in scene.GetRootGameObjects()) if (go.name == RootName) Undo.DestroyObjectImmediate(go);
            var shrine = LevelInstaller.FindRoot(scene, LevelInstaller.Shrine);
            if (shrine == null) return;
            var bellPivot = shrine.transform.Find("BellPivot");
            if (bellPivot != null)
            {
                for (int i = bellPivot.childCount - 1; i >= 0; i--)
                    if (bellPivot.GetChild(i).name.StartsWith("EnvArt_")) Undo.DestroyObjectImmediate(bellPivot.GetChild(i).gameObject);
                Show(bellPivot.Find(BellPh));
            }
            Show(shrine.transform.Find(ToriiPh));
            Show(shrine.transform.Find(HallPh));
        }

        // ------------------------------------------------------------------ placing
        static GameObject Place(GameObject parent, string objName, string spriteName, Vector3 pos, float scale, StringBuilder log)
        {
            var sprite = EnvironmentArtManifest.Load(spriteName);
            if (sprite == null || !EnvironmentArtManifest.TryGet(spriteName, out var e)) return null;
            var go = new GameObject(objName);
            Undo.RegisterCreatedObjectUndo(go, "Environment Art");
            go.transform.SetParent(parent.transform, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite; sr.sortingOrder = e.order;
            return go;
        }

        static void Seasonal(GameObject parent, string objName, Vector3 pos, float scale, string spring, string summer, string autumn, string winter, bool fillMissing, StringBuilder log)
        {
            Sprite sp = Load(spring), su = Load(summer), au = Load(autumn), wi = Load(winter);
            if (sp == null && su == null && au == null && wi == null) return;
            if (fillMissing)                                         // a tree always shows something, even if a season is missing
            {
                var any = sp ?? su ?? au ?? wi;
                sp = sp ?? any; su = su ?? any; au = au ?? any; wi = wi ?? any;
            }
            string first = spring ?? summer ?? autumn ?? winter;
            EnvironmentArtManifest.TryGet(first, out var e);
            var go = new GameObject(objName);
            Undo.RegisterCreatedObjectUndo(go, "Environment Art");
            go.transform.SetParent(parent.transform, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = e.order;
            go.AddComponent<SeasonalSprite>().Configure(sr, sp, su, au, wi, FollowFalls, Season.Spring);
        }

        static Sprite Load(string name) => string.IsNullOrEmpty(name) ? null : EnvironmentArtManifest.Load(name);

        static void Lantern(GameObject parent, string objName, string spriteName, Vector3 pos, float lightHeight, StringBuilder log)
        {
            var l = Place(parent, objName, spriteName, pos, 1f, log);
            if (l == null) return;
            Place(l, "Glow", "Lantern_Glow", pos + Vector3.up * lightHeight, 1f, log);
        }

        /// <summary>A foreground branch hanging from the top of the frame, appearing <paramref name="screenOffset"/> units from the
        /// frame centre when the camera is at <paramref name="camX"/>. Uses ParallaxLayer (factor &gt; 1, locked to camera Y).</summary>
        static void ForegroundBranch(GameObject parent, string objName, float camX, float screenOffset, float camStartX, float camY, StringBuilder log)
        {
            if (Load("Tree_Foreground_Spring") == null && Load("Tree_Foreground_Summer") == null && Load("Tree_Foreground_Autumn") == null && Load("Tree_Foreground_Winter") == null) return;
            // ParallaxLayer: x = start + (1 − f)(cameraX − cameraStartX)  →  choose start so it sits at camX + offset then
            float startX = camX + screenOffset - (1f - FgParallax) * (camX - camStartX);
            Seasonal(parent, objName, new Vector3(startX, camY + 5.45f), 0.8f,
                     "Tree_Foreground_Spring", "Tree_Foreground_Summer", "Tree_Foreground_Autumn", "Tree_Foreground_Winter", true, log);
            var go = parent.transform.Find(objName);
            if (go == null) return;
            var px = go.gameObject.AddComponent<ParallaxLayer>();
            var so = new SerializedObject(px);
            so.FindProperty("scrollFactor").floatValue = FgParallax;
            so.FindProperty("lockToCameraY").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ helpers
        static void Hide(Transform t)
        {
            var sr = t != null ? t.GetComponent<SpriteRenderer>() : null;
            if (sr == null || !sr.enabled) return;
            Undo.RecordObject(sr, "Hide placeholder"); sr.enabled = false;
        }

        static void Show(Transform t)
        {
            var sr = t != null ? t.GetComponent<SpriteRenderer>() : null;
            if (sr == null || sr.enabled) return;
            Undo.RecordObject(sr, "Show placeholder"); sr.enabled = true;
        }

        static GameObject Child(GameObject parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        static BoxCollider2D Ground(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<BoxCollider2D>() : null;
        }
        static float Top(BoxCollider2D c) => c.transform.TransformPoint(c.offset + c.size / 2f).y;
        static float Left(BoxCollider2D c) => c.transform.TransformPoint(c.offset - c.size / 2f).x;
        static float Right(BoxCollider2D c) => c.transform.TransformPoint(c.offset + c.size / 2f).x;

        // ------------------------------------------------------------------ checking supplied PNGs
        /// <summary>Reports which manifest sprites exist and whether each meets the spec (canvas size, real transparency, clear padding).</summary>
        public static string CheckFiles(out int found)
        {
            found = 0;
            var sb = new StringBuilder("Fall Seven: environment art check\n");
            var missing = new List<string>();
            foreach (var e in EnvironmentArtManifest.All)
            {
                string full = Path.Combine(Directory.GetCurrentDirectory(), e.Path);
                if (!File.Exists(full)) { missing.Add(e.name + (e.required ? "" : " (optional)")); continue; }
                found++;
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                var problems = new List<string>();
                if (!tex.LoadImage(File.ReadAllBytes(full))) problems.Add("not a readable PNG");
                else
                {
                    if (tex.width != e.width || tex.height != e.height) problems.Add("canvas " + tex.width + "×" + tex.height + ", spec " + e.width + "×" + e.height);
                    var px = tex.GetPixels32();
                    int edge = 0, edgeOpaque = 0, transparent = 0;
                    for (int i = 0; i < px.Length; i++)
                    {
                        if (px[i].a < 8) transparent++;
                        int x = i % tex.width, y = i / tex.width;
                        if (x < 2 || y < 2 || x >= tex.width - 2 || y >= tex.height - 2) { edge++; if (px[i].a > 24) edgeOpaque++; }
                    }
                    bool opaqueByDesign = e.folder == "Sky";                                  // skies are full paintings
                    if (!opaqueByDesign && transparent < px.Length * 0.02f) problems.Add("no real transparency (solid background?)");
                    if (!opaqueByDesign && edgeOpaque > edge * 0.02f && e.name != "Shrine_Glow") problems.Add("art touches the canvas edge (" + (100 * edgeOpaque / Mathf.Max(1, edge)) + "% of border) — add padding");
                }
                Object.DestroyImmediate(tex);
                sb.AppendLine("  " + (problems.Count == 0 ? "ok    " : "CHECK ") + e.folder + "/" + e.name + ".png" + (problems.Count > 0 ? " — " + string.Join("; ", problems) : ""));
            }
            if (missing.Count > 0) sb.AppendLine("  not supplied yet: " + string.Join(", ", missing));
            return sb.ToString();
        }
    }
}
