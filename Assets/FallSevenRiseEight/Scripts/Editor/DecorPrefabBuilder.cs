using System.IO;
using UnityEditor;
using UnityEngine;

namespace FallSevenRiseEight.EditorTools
{
    /// <summary>
    /// Path decor (flowers, moss, stones): keeps one ready-to-place prefab per sprite in
    /// Assets/FallSevenRiseEight/Prefabs/Decor. Each prefab is just a SpriteRenderer drawn on top of the path
    /// (order 2: above the ground and the gold seams, behind the daruma) with no collider, so placing them never
    /// changes how the level plays. Drag a prefab onto the path: its pivot is the ground line, so snap the object's
    /// Y to the path top. Created automatically when Unity opens or when a Decor_*.png is imported; existing prefabs
    /// (and anything you changed on them) are left alone. Replacing a PNG with a sharper one updates every copy.
    /// Menu: Fall Seven ▸ Art ▸ Rebuild Decor Prefabs (normally not needed).
    /// </summary>
    [InitializeOnLoad]
    public class DecorPrefabBuilder : AssetPostprocessor
    {
        public const int DecorOrder = 2;
        const string PrefabFolder = "Assets/FallSevenRiseEight/Prefabs/Decor";
        public static readonly string[] Names =
        {
            "Decor_Flowers_White", "Decor_Flowers_Yellow", "Decor_Flowers_Blue",
            "Decor_Moss_Small", "Decor_Moss_Medium", "Decor_Moss_Large",
            "Decor_Stone_Small", "Decor_Stone_Medium", "Decor_Stone_Large",
        };
        static bool queued;

        static DecorPrefabBuilder() => Queue();

        static void Queue()
        {
            if (queued) return;
            queued = true;
            EditorApplication.delayCall += () => { queued = false; Build(false); };
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var p in imported)
                if (System.Array.IndexOf(Names, Path.GetFileNameWithoutExtension(p)) >= 0) { Queue(); return; }
        }

        [MenuItem("Fall Seven/Art/Rebuild Decor Prefabs", false, 460)]
        static void Menu() => Build(true);

        static void Build(bool log)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            { if (!EditorApplication.isPlayingOrWillChangePlaymode) Queue(); return; }

            int made = 0, missing = 0;
            foreach (var name in Names)
            {
                var sprite = FindSprite(name);
                if (sprite == null) { missing++; continue; }
                var path = PrefabFolder + "/" + name + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) continue;   // never overwrite your edits
                Directory.CreateDirectory(PrefabFolder);
                var go = new GameObject(name);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = DecorOrder;
                PrefabUtility.SaveAsPrefabAsset(go, path);
                Object.DestroyImmediate(go);
                made++;
            }
            if (made > 0 || log)
                Debug.Log("Fall Seven: decor prefabs in " + PrefabFolder + " — " + made + " new" + (missing > 0 ? ", " + missing + " sprites not found" : "") + ".");
        }

        static Sprite FindSprite(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets(name + " t:Sprite"))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<Sprite>(p);
            }
            return null;
        }
    }
}
