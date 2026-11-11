using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FallSevenRiseEight.EditorTools
{
    /// <summary>
    /// Menu: Fall Seven ▸ Level ▸ Validate Full Level.
    /// Edit-mode checks of the whole level (it temporarily switches every obstacle between its states and restores them):
    ///   • exactly one of each shared object; one root per section; unique repair ids S01–S07
    ///   • every section's fall zones credit that section's own obstacle
    ///   • checkpoints run left → right, stand on solid ground and have room for the daruma, in both states
    ///   • all repaired: one walkable surface from start to bell, no holes, no step taller than an easy hop
    ///   • unrepaired: every hole is covered by a fall zone, and every gap is within the daruma's jump
    ///   • the camera reaches the shrine.
    /// It reports geometry; play-testing still has to confirm feel and timing.
    /// </summary>
    public static class LevelValidator
    {
        const float EasyHop = 0.8f;          // tallest step allowed when everything is repaired
        const float Grace = 0.3f;            // the rounded capsule stays supported ~0.3 past an edge

        [MenuItem("Fall Seven/Level/Validate Full Level", false, 120)]
        static void Menu() => Run(EditorSceneManager.GetActiveScene());

        public static bool Run(UnityEngine.SceneManagement.Scene scene)
        {
            var log = new StringBuilder();
            bool ok = true;
            Physics2D.SyncTransforms();
            void Check(bool pass, string what) { if (!pass) ok = false; log.AppendLine((pass ? "  ok    " : "  FAIL  ") + what); }
            void Info(string what) => log.AppendLine("        " + what);

            // ---- one of everything
            Check(Count<PlayerController>(scene) == 1, "one daruma (" + Count<PlayerController>(scene) + ")");
            Check(Count<GameState>(scene) == 1, "one GameState (" + Count<GameState>(scene) + ")");
            Check(Count<Camera>(scene) == 1, "one camera (" + Count<Camera>(scene) + ")");
            Check(Count<FallHUD>(scene) == 1, "one HUD (" + Count<FallHUD>(scene) + ")");
            Check(Count<EventSystem>(scene) == 1, "one EventSystem (" + Count<EventSystem>(scene) + ")");
            Check(Count<AudioListener>(scene) == 1, "one AudioListener (" + Count<AudioListener>(scene) + ")");
            Check(Count<ShrineEnding>(scene) == 1, "one shrine ending (" + Count<ShrineEnding>(scene) + ")");
            foreach (var name in LevelInstaller.SectionRoots)
            {
                int n = 0; foreach (var r in scene.GetRootGameObjects()) if (r.name == name) n++;
                Check(n == 1, "one " + name + " (" + n + ")");
            }
            if (!ok) { Report(log, false); return false; }

            // ---- obstacles and ids
            var obstacles = new List<RepairableObstacle>();
            foreach (var r in scene.GetRootGameObjects()) obstacles.AddRange(r.GetComponentsInChildren<RepairableObstacle>(true));
            var ids = new HashSet<string>(); bool unique = true;
            foreach (var o in obstacles) if (string.IsNullOrEmpty(o.RepairId) || !ids.Add(o.RepairId)) unique = false;
            Check(unique && obstacles.Count == 7, obstacles.Count + " obstacles with unique ids: " + string.Join(", ", ids));
            string[] expected = { "S01_Bridge", "S02_RisingStone", "S03_CrumblingSteps", "S04_FallenTree", "S05_WindyPassage", "S06_NarrowLedge", "S07_ShrineApproach" };
            foreach (var id in expected) Check(ids.Contains(id), "repair id " + id + " present");

            // ---- fall zones credit their own section
            var creditedZones = new List<(Bounds b, RepairableObstacle cause)>();
            foreach (var name in LevelInstaller.SectionRoots)
            {
                var root = LevelInstaller.FindRoot(scene, name);
                var own = new HashSet<RepairableObstacle>(root.GetComponentsInChildren<RepairableObstacle>(true));
                foreach (var z in root.GetComponentsInChildren<FallZone>(true))
                {
                    var cause = new SerializedObject(z).FindProperty("cause").objectReferenceValue as RepairableObstacle;
                    Check(cause != null && own.Contains(cause), name + "/" + z.name + " repairs " + (cause != null ? cause.RepairId : "nothing"));
                    if (cause != null) creditedZones.Add((z.GetComponent<Collider2D>().bounds, cause));
                }
            }

            // ---- states: remember, then probe all-original and all-repaired
            var saved = new List<(GameObject o, GameObject r, bool oa, bool ra)>();
            foreach (var ob in obstacles)
            {
                var so = new SerializedObject(ob);
                var o = so.FindProperty("originalState").objectReferenceValue as GameObject;
                var r = so.FindProperty("repairedState").objectReferenceValue as GameObject;
                saved.Add((o, r, o != null && o.activeSelf, r != null && r.activeSelf));
            }
            void SetAll(bool repaired)
            {
                foreach (var s in saved) { if (s.o != null) s.o.SetActive(!repaired); if (s.r != null) s.r.SetActive(repaired); }
                Physics2D.SyncTransforms();
            }

            // level span: from Ground_A's left edge to the shrine end wall
            var groundA = GameObject.Find("Ground_A").GetComponent<BoxCollider2D>().bounds;
            var endWall = LevelInstaller.FindRoot(scene, LevelInstaller.Shrine).transform.Find("EndWall").GetComponent<BoxCollider2D>().bounds;
            float startX = groundA.min.x + 0.3f, endX = endWall.min.x - 0.3f;

            // checkpoints, in section order
            var checkpoints = new List<RespawnPoint>();
            foreach (var name in LevelInstaller.SectionRoots)
            {
                var list = new List<RespawnPoint>(LevelInstaller.FindRoot(scene, name).GetComponentsInChildren<RespawnPoint>(true));
                list.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
                checkpoints.AddRange(list);
            }
            bool forward = true;
            for (int i = 1; i < checkpoints.Count; i++) if (checkpoints[i].transform.position.x <= checkpoints[i - 1].transform.position.x) forward = false;
            Check(forward, checkpoints.Count + " checkpoints run left → right in section order");

            var player = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            var capsule = player.GetComponent<CapsuleCollider2D>();
            var solid = new ContactFilter2D { useTriggers = false };
            var hits = new RaycastHit2D[8];
            var overlaps = new Collider2D[8];

            try
            {
                foreach (bool repaired in new[] { false, true })
                {
                    SetAll(repaired);
                    string state = repaired ? "repaired" : "unrepaired";
                    int bad = 0; var badNames = new List<string>();
                    foreach (var cp in checkpoints)
                    {
                        var p = (Vector2)cp.transform.position;
                        int n = Physics2D.Raycast(p + Vector2.up * 0.5f, Vector2.down, solid, hits, 1f);
                        bool onGround = n > 0 && hits[0].point.y <= p.y + 0.01f && hits[0].point.y >= p.y - 0.15f;
                        var centre = p + capsule.offset * (Vector2)player.transform.lossyScale;
                        int m = Physics2D.OverlapCapsule(centre + Vector2.up * 0.02f, capsule.size, capsule.direction, 0f, solid, overlaps);
                        int blockers = 0; for (int k = 0; k < m; k++) if (overlaps[k].attachedRigidbody == null || overlaps[k].attachedRigidbody.gameObject != player.gameObject) blockers++;
                        if (!onGround || blockers > 0) { bad++; badNames.Add(cp.name + (onGround ? " (blocked)" : " (no ground)")); }
                    }
                    Check(bad == 0, "every checkpoint stands on ground with room for the daruma (" + state + ")" + (bad > 0 ? ": " + string.Join(", ", badNames) : ""));

                    // surface profile across the whole level
                    var profile = new List<(float x, float y)>();
                    for (float x = startX; x <= endX; x += 0.02f)
                    {
                        int n = Physics2D.Raycast(new Vector2(x, 20f), Vector2.down, solid, hits, 40f);
                        float y = float.NaN;
                        for (int k = 0; k < n; k++)                      // nearest hit that is not the daruma itself
                        {
                            if (hits[k].collider.attachedRigidbody != null && hits[k].collider.attachedRigidbody.gameObject == player.gameObject) continue;
                            if (hits[k].point.y > -0.6f) y = hits[k].point.y;
                            break;
                        }
                        profile.Add((x, y));
                    }

                    if (repaired)
                    {
                        int holes = 0; float worstStep = 0f, worstX = 0f, firstHole = float.NaN;
                        for (int i = 0; i < profile.Count; i++)
                        {
                            if (float.IsNaN(profile[i].y)) { holes++; if (float.IsNaN(firstHole)) firstHole = profile[i].x; continue; }
                            if (i > 0 && !float.IsNaN(profile[i - 1].y))
                            {
                                float rise = profile[i].y - profile[i - 1].y;
                                if (rise > worstStep) { worstStep = rise; worstX = profile[i].x; }
                            }
                        }
                        Check(holes == 0, "all repaired: one continuous walk surface from start to shrine" + (holes > 0 ? " — hole at x " + firstHole.ToString("F2") : ""));
                        Check(worstStep <= EasyHop, "all repaired: tallest step " + worstStep.ToString("F2") + " (≤ " + EasyHop + ", at x " + worstX.ToString("F1") + ") — no difficult jumps");
                    }
                    else
                    {
                        // every hole must be credited to an obstacle, and every gap must be jumpable
                        int uncovered = 0; float firstUncovered = float.NaN;
                        var ps = new SerializedObject(player);
                        float speed = ps.FindProperty("moveSpeed").floatValue, h = ps.FindProperty("jumpHeight").floatValue;
                        float g = Mathf.Abs(Physics2D.gravity.y) * ps.FindProperty("gravityScale").floatValue;
                        float gFall = g * ps.FindProperty("fallGravityMultiplier").floatValue;
                        float tUp = Mathf.Sqrt(2f * h / g);
                        float worstRatio = 0f; string worstGap = "";
                        Info("unrepaired gaps (needed run ÷ running-jump reach; < 92 % passes):");
                        for (int i = 0; i < profile.Count; i++)
                        {
                            if (!float.IsNaN(profile[i].y)) continue;
                            bool covered = false;
                            foreach (var z in creditedZones) if (profile[i].x >= z.b.min.x - 0.05f && profile[i].x <= z.b.max.x + 0.05f) { covered = true; break; }
                            if (!covered) { uncovered++; if (float.IsNaN(firstUncovered)) firstUncovered = profile[i].x; }

                            if (i > 0 && !float.IsNaN(profile[i - 1].y))      // start of a gap: measure it
                            {
                                int j = i; while (j < profile.Count && float.IsNaN(profile[j].y)) j++;
                                if (j >= profile.Count) break;
                                float gap = profile[j].x - profile[i - 1].x, dh = profile[j].y - profile[i - 1].y;
                                float fallTo = h - dh;
                                float reach = fallTo > 0f ? speed * (tUp + Mathf.Sqrt(2f * fallTo / gFall)) : 0f;
                                float ratio = reach > 0f ? Mathf.Max(0f, gap - 2f * Grace) / reach : 99f;
                                string label = "x " + profile[i - 1].x.ToString("F1") + " → " + profile[j].x.ToString("F1") + ": gap " + gap.ToString("F2")
                                               + ", height " + (dh >= 0 ? "+" : "") + dh.ToString("F2") + ", " + (ratio * 100f).ToString("F0") + " %";
                                Info("  " + label);
                                if (ratio > worstRatio) { worstRatio = ratio; worstGap = label; }
                            }
                        }
                        Check(uncovered == 0, "unrepaired: every hole lies over a fall zone that repairs its obstacle" + (uncovered > 0 ? " — uncovered at x " + firstUncovered.ToString("F2") : ""));
                        Check(worstRatio < 0.92f, "unrepaired: every gap is within the daruma's jump (hardest " + worstGap + ")");

                        // steps up without a gap (e.g. a riser) must be jumpable too
                        float worstRiser = 0f;
                        for (int i = 1; i < profile.Count; i++)
                            if (!float.IsNaN(profile[i].y) && !float.IsNaN(profile[i - 1].y)) worstRiser = Mathf.Max(worstRiser, profile[i].y - profile[i - 1].y);
                        Check(worstRiser < h - 0.6f, "unrepaired: tallest wall to climb " + worstRiser.ToString("F2") + " (jump height " + h.ToString("F1") + ")");
                    }
                }
            }
            finally
            {
                foreach (var s in saved) { if (s.o != null) s.o.SetActive(s.oa); if (s.r != null) s.r.SetActive(s.ra); }
                Physics2D.SyncTransforms();
            }

            // ---- saved state and camera
            bool allClosed = true;
            foreach (var s in saved) if (s.ra) allClosed = false;
            Check(allClosed, "every obstacle is saved in its unrepaired state");
            var follow = Object.FindFirstObjectByType<CameraFollow2D>(FindObjectsInactive.Include);
            float maxX = new SerializedObject(follow).FindProperty("maxX").floatValue;
            Check(maxX + 9.6f >= endWall.min.x - 0.05f, "camera reaches the shrine (maxX " + maxX.ToString("F2") + ")");

            Report(log, ok);
            return ok;
        }

        static void Report(StringBuilder log, bool ok)
        {
            string msg = "Fall Seven: level check " + (ok ? "PASSED" : "FAILED") + "\n" + log;
            if (ok) Debug.Log(msg); else Debug.LogError(msg);
        }

        static int Count<T>(UnityEngine.SceneManagement.Scene scene) where T : Component
        {
            int n = 0;
            foreach (var r in scene.GetRootGameObjects()) n += r.GetComponentsInChildren<T>(true).Length;
            return n;
        }
    }

    /// <summary>Play-mode helpers for testing: Fall Seven ▸ Debug ▸ …  (editor only; not in builds).</summary>
    public static class LevelDebugMenu
    {
        static void GoTo(string checkpointName)
        {
            var cp = GameObject.Find(checkpointName);
            var player = Object.FindFirstObjectByType<PlayerController>();
            if (cp == null || player == null) { Debug.LogWarning("Fall Seven: " + checkpointName + " not found."); return; }
            player.SetRespawn(cp.transform.position);
            player.transform.position = cp.transform.position;
            var rb = player.GetComponent<Rigidbody2D>();
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector2.zero;
#else
            rb.velocity = Vector2.zero;
#endif
        }

        [MenuItem("Fall Seven/Debug/Go To Section 02", false, 200)] static void G2() => GoTo("RespawnPoint_BeforePit");
        [MenuItem("Fall Seven/Debug/Go To Section 03", false, 201)] static void G3() => GoTo("Checkpoint_03");
        [MenuItem("Fall Seven/Debug/Go To Section 04", false, 202)] static void G4() => GoTo("Checkpoint_04");
        [MenuItem("Fall Seven/Debug/Go To Section 05", false, 203)] static void G5() => GoTo("Checkpoint_05");
        [MenuItem("Fall Seven/Debug/Go To Section 06", false, 204)] static void G6() => GoTo("Checkpoint_06");
        [MenuItem("Fall Seven/Debug/Go To Section 07", false, 205)] static void G7() => GoTo("Checkpoint_07");
        [MenuItem("Fall Seven/Debug/Go To Shrine", false, 206)] static void G8() => GoTo("Checkpoint_Shrine");

        [MenuItem("Fall Seven/Debug/Count A Fall (repairs nothing)", false, 220)]
        static void CountFall() { if (GameState.Instance != null) GameState.Instance.RegisterFall(null); }

        [MenuItem("Fall Seven/Debug/Go To Section 02", true)] [MenuItem("Fall Seven/Debug/Go To Section 03", true)]
        [MenuItem("Fall Seven/Debug/Go To Section 04", true)] [MenuItem("Fall Seven/Debug/Go To Section 05", true)]
        [MenuItem("Fall Seven/Debug/Go To Section 06", true)] [MenuItem("Fall Seven/Debug/Go To Section 07", true)]
        [MenuItem("Fall Seven/Debug/Go To Shrine", true)] [MenuItem("Fall Seven/Debug/Count A Fall (repairs nothing)", true)]
        static bool PlayingOnly() => EditorApplication.isPlaying;
    }
}
