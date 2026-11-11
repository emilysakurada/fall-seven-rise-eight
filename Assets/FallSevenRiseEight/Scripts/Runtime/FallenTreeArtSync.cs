using UnityEngine;
using UnityEngine.SceneManagement;

namespace FallSevenRiseEight
{
    /// <summary>
    /// The Section 04 tree has two copies: Tree_Standing (before the repair) and Tree_Fallen (after).
    /// Both pivot on the same point and differ only by rotation, so the fallen tree must use exactly the same
    /// art child as the standing one — unless it uses the dedicated fallen log (Tree_Log), which is left as it is. This copies the standing tree's art (sprite, flip, local position,
    /// rotation and scale) onto the fallen tree, so whatever you set up on Tree_Standing is what falls over.
    /// Runs by itself when a scene loads (play mode and builds); the editor helper also runs it in the scene view.
    /// </summary>
    public static class FallenTreeArtSync
    {
        public const string StandingName = "Tree_Standing", FallenName = "Tree_Fallen", LogSpriteName = "Tree_Log";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
            SyncAll(null);
        }

        static void OnLoaded(Scene s, LoadSceneMode m) => SyncAll(null);

        /// <summary>Syncs every repairable that holds both trees. <paramref name="beforeChange"/> is called on each object about to change (for Undo).</summary>
        public static int SyncAll(System.Action<Object> beforeChange)
        {
            int changed = 0;
            foreach (var ob in Object.FindObjectsByType<RepairableObstacle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var standing = FindDeep(ob.transform, StandingName);
                var fallen = FindDeep(ob.transform, FallenName);
                if (standing == null || fallen == null) continue;
                var from = ArtOf(standing);
                var to = ArtOf(fallen);
                if (from == null || to == null || Same(from, to)) continue;
                if (to.sprite != null && to.sprite.name == LogSpriteName) continue;   // a dedicated fallen log is laid out on its own
                beforeChange?.Invoke(to.transform);
                beforeChange?.Invoke(to);
                to.transform.localPosition = from.transform.localPosition;
                to.transform.localRotation = from.transform.localRotation;
                to.transform.localScale = from.transform.localScale;
                to.sprite = from.sprite;
                to.flipX = from.flipX;
                to.flipY = from.flipY;
                changed++;
            }
            return changed;
        }

        static bool Same(SpriteRenderer a, SpriteRenderer b)
        {
            Transform ta = a.transform, tb = b.transform;
            return a.sprite == b.sprite && a.flipX == b.flipX && a.flipY == b.flipY
                   && (ta.localPosition - tb.localPosition).sqrMagnitude < 1e-8f
                   && Quaternion.Angle(ta.localRotation, tb.localRotation) < 0.01f
                   && (ta.localScale - tb.localScale).sqrMagnitude < 1e-8f;
        }

        /// <summary>The tree's art: its first sprite child (not the tree object itself, not a season crossfade copy).</summary>
        public static SpriteRenderer ArtOf(Transform tree)
        {
            foreach (var sr in tree.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.transform != tree && sr.transform.parent == tree && sr.gameObject.name != "SeasonFadeOut") return sr;
            return null;
        }

        public static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }
}
