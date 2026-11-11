using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FallSevenRiseEight.EditorTools
{
    /// <summary>
    /// Menu: Fall Seven ▸ Art ▸ Install or Update Seasons.
    /// Adds (or replaces) one root object, <c>Seasons</c>, with a <see cref="SeasonAtmosphere"/>: each fall moves the world
    /// to the next season (spring → rain → autumn → winter …, golden spring from the 7th fall). Visual only.
    /// Creates the weather particle materials as assets (so WebGL builds include them). Idempotent and undoable.
    /// </summary>
    public static class SeasonsInstaller
    {
        const string RootName = "Seasons";
        const string Dir = "Assets/FallSevenRiseEight/Art/FX/Weather/";

        [MenuItem("Fall Seven/Art/Install or Update Seasons", false, 410)]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Fall Seven: leave Play mode before installing seasons."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (Object.FindFirstObjectByType<GameState>(FindObjectsInactive.Include) == null)
            { Debug.LogError("Fall Seven: open the level scene first (no GameState found)."); return; }

            var petal = WeatherMaterial("petal"); var rain = WeatherMaterial("rain"); var leaf = WeatherMaterial("leaf"); var snow = WeatherMaterial("snow");

            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Install Seasons");
            foreach (var go in scene.GetRootGameObjects()) if (go.name == RootName) Undo.DestroyObjectImmediate(go);
            var root = new GameObject(RootName);
            root.AddComponent<SeasonAtmosphere>().Configure(petal, rain, leaf, snow);
            Undo.RegisterCreatedObjectUndo(root, "Install Seasons");
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root;

            bool ok = petal != null && rain != null && leaf != null && snow != null;
            string msg = "Fall Seven: seasons installed" + (ok ? "" : " (some weather textures are missing — check Art/FX/Weather)") +
                         ". In Play mode: 0 falls spring · 1 rain · 2 autumn · 3 winter · repeating · golden spring from the 7th fall.";
            if (ok) Debug.Log(msg); else Debug.LogWarning(msg);
            if (EditorUtility.DisplayDialog("Seasons installed", msg.Replace("Fall Seven: ", "") + "\n\nSave the scene now?", "Save scene", "Not yet"))
                EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Creates or updates mat_weather_&lt;name&gt;.mat using fx_weather_&lt;name&gt;.png and an unlit sprite shader.</summary>
        static Material WeatherMaterial(string name)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "fx_weather_" + name + ".png");
            if (tex == null) { Debug.LogWarning("Fall Seven: missing " + Dir + "fx_weather_" + name + ".png"); return null; }
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            string path = Dir + "mat_weather_" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = "mat_weather_" + name };
                mat.mainTexture = tex;
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.mainTexture != tex || mat.shader != shader)
            {
                mat.shader = shader; mat.mainTexture = tex;
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
            return mat;
        }
    }
}
