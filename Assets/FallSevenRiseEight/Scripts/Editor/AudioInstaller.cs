using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FallSevenRiseEight.EditorTools
{
    /// <summary>
    /// Menu: Fall Seven ▸ Audio ▸ Install or Update Game Audio.
    /// Adds (or replaces) one root object, <c>Game_Audio</c>, with a <see cref="GameAudio"/> component wired to:
    ///   music   – Assets/Issho__Together__source_3264238.wav
    ///   jump    – Assets/Casual_Game_Jumps_source_2795776/*.wav (all six, picked at random)
    ///   fall    – Magical Game Fall 1, 3, 4 (the short ones)
    ///   respawn – Assets/FallSevenRiseEight/Audio/sfx_respawn_rise.wav (Magical Game Fall 5, reversed so it rises)
    /// It also sets WebGL-friendly import settings on those files (compressed music; small mono effects).
    /// Idempotent and undoable; no other scene object is changed.
    /// </summary>
    public static class AudioInstaller
    {
        const string RootName = "Game_Audio";
        // located by file name anywhere under Assets, so the files can be moved (e.g. into Assets/Audio)
        const string MusicFile = "Issho__Together__source_3264238.wav";
        const string JumpPrefix = "MA_Stockboom_Casual Game Jump_";
        const string RespawnFile = "sfx_respawn_rise.wav";
        static readonly string[] FallFiles = { "Magical Game Fall 1.wav", "Magical Game Fall 3.wav", "Magical Game Fall 4.wav" };

        static string Locate(string fileName)
        {
            foreach (var guid in AssetDatabase.FindAssets(System.IO.Path.GetFileNameWithoutExtension(fileName) + " t:AudioClip"))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileName(p) == fileName) return p;
            }
            return null;
        }

        [MenuItem("Fall Seven/Audio/Install or Update Game Audio", false, 300)]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Fall Seven: leave Play mode before installing audio."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include) == null)
            { Debug.LogError("Fall Seven: open the level scene first (no daruma found)."); return; }

            // import settings first, so the clips load with them
            string musicPath = Locate(MusicFile), respawnPath = Locate(RespawnFile);
            var jumpPaths = new List<string>();
            for (int i = 1; i <= 6; i++) { var p = Locate(JumpPrefix + i + ".wav"); if (p != null) jumpPaths.Add(p); }
            var fallPaths = new List<string>();
            foreach (var f in FallFiles) { var p = Locate(f); if (p != null) fallPaths.Add(p); }

            if (musicPath != null) SetImport(musicPath, music: true);
            foreach (var p in jumpPaths) SetImport(p, music: false);
            foreach (var p in fallPaths) SetImport(p, music: false);
            if (respawnPath != null) SetImport(respawnPath, music: false);

            var music = musicPath != null ? Load(musicPath) : null;
            var jumps = new List<AudioClip>(); foreach (var p in jumpPaths) { var c = Load(p); if (c != null) jumps.Add(c); }
            var falls = new List<AudioClip>(); foreach (var p in fallPaths) { var c = Load(p); if (c != null) falls.Add(c); }
            var respawn = respawnPath != null ? Load(respawnPath) : null;

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Install Game Audio");
            foreach (var go in scene.GetRootGameObjects()) if (go.name == RootName) Undo.DestroyObjectImmediate(go);
            var root = new GameObject(RootName);
            root.AddComponent<GameAudio>().Configure(music, jumps.ToArray(), falls.ToArray(), respawn);
            Undo.RegisterCreatedObjectUndo(root, "Install Game Audio");

            if (Object.FindFirstObjectByType<AudioListener>(FindObjectsInactive.Include) == null)
            {
                var cam = Object.FindFirstObjectByType<CameraFollow2D>(FindObjectsInactive.Include);
                if (cam != null) Undo.AddComponent<AudioListener>(cam.gameObject);
            }
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root;

            bool ok = music != null && jumps.Count == 6 && falls.Count == 3 && respawn != null;
            string msg = "Fall Seven: game audio " + (ok ? "installed" : "installed with missing clips") +
                         " — music: " + (music != null ? music.name : "MISSING") +
                         ", jumps: " + jumps.Count + "/6, falls: " + falls.Count + "/3, respawn: " + (respawn != null ? respawn.name : "MISSING");
            if (ok) Debug.Log(msg); else Debug.LogError(msg);

            if (EditorUtility.DisplayDialog("Game audio " + (ok ? "installed" : "installed with missing clips"),
                    msg.Replace("Fall Seven: ", "") + "\n\nSave the scene now?", "Save scene", "Not yet"))
                EditorSceneManager.SaveScene(scene);
        }

        static AudioClip Load(string path)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (c == null) Debug.LogWarning("Fall Seven: audio clip not found at " + path);
            return c;
        }

        /// <summary>WebGL-friendly settings: music compressed in memory and loaded in the background; effects small, mono, decoded on load.</summary>
        static void SetImport(string path, bool music)
        {
            var imp = AssetImporter.GetAtPath(path) as AudioImporter;
            if (imp == null) return;
            var s = imp.defaultSampleSettings;
            var want = s;
            want.compressionFormat = AudioCompressionFormat.Vorbis;
            want.quality = music ? 0.5f : 0.7f;
            want.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            bool mono = !music;
            bool background = music;
            if (s.compressionFormat == want.compressionFormat && Mathf.Approximately(s.quality, want.quality) && s.loadType == want.loadType
                && imp.forceToMono == mono && imp.loadInBackground == background) return;
            imp.defaultSampleSettings = want;
            imp.forceToMono = mono;
            imp.loadInBackground = background;
            imp.SaveAndReimport();
        }
    }
}
