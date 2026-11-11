using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FallSevenRiseEight.EditorTools
{
    /// <summary>
    /// Section 04 fallen tree, in the editor:
    ///  • If Art/Terrain/Trees/Tree_Log.png exists, Tree_Fallen shows that log, laid exactly along the walkable
    ///    path (LogWalkSurface): its top edge is the surface you walk on, its roots sit behind the cliff edge and
    ///    the far end tucks behind the far ledge. Done once automatically; after that your own tweaks are kept.
    ///    Fall Seven ▸ Art ▸ Lay Fallen Log Along Walk Path re-fits it on purpose.
    ///  • Without Tree_Log, Tree_Fallen copies Tree_Standing's art (when a scene opens and right before Play).
    /// Changes are undoable and mark the scene as modified; save the scene to keep them.
    /// </summary>
    [InitializeOnLoad]
    static class FallenTreeArtSyncEditor
    {
        const float RootsBehindEdge = 0.45f;   // the log's pivot (trunk base, top edge) sits this far behind the cliff edge

        static FallenTreeArtSyncEditor()
        {
            EditorSceneManager.sceneOpened += (s, m) => Run(false, false);
            EditorApplication.playModeStateChanged += st => { if (st == PlayModeStateChange.ExitingEditMode) Run(false, false); };
            EditorApplication.delayCall += () => Run(false, false);
        }

        [MenuItem("Fall Seven/Art/Lay Fallen Log Along Walk Path", false, 451)]
        static void LogMenu() => Run(true, true);

        [MenuItem("Fall Seven/Art/Match Fallen Tree to Standing Tree", false, 452)]
        static void MatchMenu()
        {
            int n = FallenTreeArtSync.SyncAll(o => Undo.RecordObject(o, "Match Fallen Tree"));
            if (n > 0) EditorSceneManager.MarkAllScenesDirty();
            Debug.Log(n > 0 ? "Fall Seven: the fallen tree now uses the same art as the standing tree. Save the scene to keep it."
                            : "Fall Seven: nothing to match (already matching, or the fallen tree uses Tree_Log).");
        }

        static void Run(bool log, bool refit)
        {
            if (EditorApplication.isPlaying) return;
            var logSprite = FindLogSprite();
            int laid = logSprite != null ? LayLogs(logSprite, refit) : 0;
            int matched = FallenTreeArtSync.SyncAll(o => Undo.RecordObject(o, "Match Fallen Tree"));
            if (laid + matched > 0) EditorSceneManager.MarkAllScenesDirty();
            if (laid > 0) Debug.Log("Fall Seven: the fallen tree is now the Tree_Log, laid along the walk path. Save the scene to keep it.");
            if (matched > 0) Debug.Log("Fall Seven: the fallen tree now uses the same art as the standing tree. Save the scene to keep it.");
            if (log && logSprite == null) Debug.LogWarning("Fall Seven: Tree_Log.png not found under Assets — nothing to lay out.");
        }

        static Sprite FindLogSprite()
        {
            foreach (var guid in AssetDatabase.FindAssets(FallenTreeArtSync.LogSpriteName + " t:Sprite"))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == FallenTreeArtSync.LogSpriteName)
                    return AssetDatabase.LoadAssetAtPath<Sprite>(p);
            }
            return null;
        }

        /// <summary>Puts the log on every Tree_Fallen that has a LogWalkSurface next to it. Only re-fits an existing log when asked.</summary>
        static int LayLogs(Sprite logSprite, bool refit)
        {
            int n = 0;
            foreach (var ob in Object.FindObjectsByType<RepairableObstacle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var fallen = FallenTreeArtSync.FindDeep(ob.transform, FallenTreeArtSync.FallenName);
                var walk = FallenTreeArtSync.FindDeep(ob.transform, "LogWalkSurface");
                var edge = walk != null ? walk.GetComponent<EdgeCollider2D>() : null;
                if (fallen == null || edge == null || edge.pointCount < 3) continue;
                var art = FallenTreeArtSync.ArtOf(fallen);
                if (art == null) continue;
                bool alreadyLog = art.sprite == logSprite;
                if (alreadyLog && !refit) continue;

                // the walkable top line: from the cliff edge (point 1) to where the log meets the far ledge (point 2)
                var a = (Vector2)walk.TransformPoint(edge.points[1] + edge.offset) + Vector2.up * edge.edgeRadius;
                var b = (Vector2)walk.TransformPoint(edge.points[2] + edge.offset) + Vector2.up * edge.edgeRadius;
                var dir = (b - a).normalized;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

                Undo.RecordObject(art, "Lay Fallen Log");
                Undo.RecordObject(art.transform, "Lay Fallen Log");
                art.sprite = logSprite;
                art.flipX = false; art.flipY = false;
                art.transform.position = (Vector3)(a - dir * RootsBehindEdge) + Vector3.forward * art.transform.position.z;
                art.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                var ps = fallen.lossyScale;                                  // keep the log at its painted size (100 px per unit)
                art.transform.localScale = new Vector3(1f / Mathf.Max(0.0001f, ps.x), 1f / Mathf.Max(0.0001f, ps.y), 1f);
                n++;
            }
            return n;
        }
    }
}
