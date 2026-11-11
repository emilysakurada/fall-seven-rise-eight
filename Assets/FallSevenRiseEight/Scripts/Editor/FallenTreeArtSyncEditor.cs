using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FallSevenRiseEight.EditorTools
{
    /// <summary>
    /// Keeps Tree_Fallen's art matching Tree_Standing's in the editor: when a scene opens, right before Play,
    /// and from Fall Seven ▸ Art ▸ Match Fallen Tree to Standing Tree. Changes are undoable and mark the scene
    /// as modified; save the scene to keep them.
    /// </summary>
    [InitializeOnLoad]
    static class FallenTreeArtSyncEditor
    {
        static FallenTreeArtSyncEditor()
        {
            EditorSceneManager.sceneOpened += (s, m) => Run(false);
            EditorApplication.playModeStateChanged += st => { if (st == PlayModeStateChange.ExitingEditMode) Run(false); };
            EditorApplication.delayCall += () => Run(false);
        }

        [MenuItem("Fall Seven/Art/Match Fallen Tree to Standing Tree", false, 451)]
        static void Menu() => Run(true);

        static void Run(bool log)
        {
            if (EditorApplication.isPlaying) return;
            int n = FallenTreeArtSync.SyncAll(o => Undo.RecordObject(o, "Match Fallen Tree"));
            if (n > 0)
            {
                EditorSceneManager.MarkAllScenesDirty();
                Debug.Log("Fall Seven: the fallen tree now uses the same art as the standing tree. Save the scene to keep it.");
            }
            else if (log) Debug.Log("Fall Seven: the fallen tree already matches the standing tree.");
        }
    }
}
