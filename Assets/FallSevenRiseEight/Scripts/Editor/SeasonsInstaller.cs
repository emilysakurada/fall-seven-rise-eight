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
        const string Dir = "Assets/FallSevenRiseEight/Art/FX/Weather/";                 // simple fallback particles
        const string ArtWeather = "Assets/FallSevenRiseEight/Art/Environment/Weather/";   // painted 2×2 sheets (Weather_*.png)
        const string ArtSky = "Assets/FallSevenRiseEight/Art/Environment/Sky/";           // painted seasonal skies (BG_Sky_*.png)

        [MenuItem("Fall Seven/Art/Install or Update Seasons", false, 410)]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Fall Seven: leave Play mode before installing seasons."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (Object.FindFirstObjectByType<GameState>(FindObjectsInactive.Include) == null)
            { Debug.LogError("Fall Seven: open the level scene first (no GameState found)."); return; }

            // painted sheets when all four are installed, otherwise the simple particles
            bool painted = System.Array.TrueForAll(new[] { "Petals", "Rain", "Leaves", "Snow" },
                                                   n => AssetDatabase.LoadAssetAtPath<Texture2D>(ArtWeather + "Weather_" + n + ".png") != null);
            Material petal, rain, leaf, snow;
            if (painted)
            {
                petal = WeatherMaterial(ArtWeather + "Weather_Petals.png", "petals_painted"); rain = WeatherMaterial(ArtWeather + "Weather_Rain.png", "rain_painted");
                leaf = WeatherMaterial(ArtWeather + "Weather_Leaves.png", "leaves_painted"); snow = WeatherMaterial(ArtWeather + "Weather_Snow.png", "snow_painted");
            }
            else
            {
                petal = WeatherMaterial(Dir + "fx_weather_petal.png", "petal"); rain = WeatherMaterial(Dir + "fx_weather_rain.png", "rain");
                leaf = WeatherMaterial(Dir + "fx_weather_leaf.png", "leaf"); snow = WeatherMaterial(Dir + "fx_weather_snow.png", "snow");
            }
            var golden = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtWeather + "Weather_Golden.png") != null
                ? WeatherMaterial(ArtWeather + "Weather_Golden.png", "golden_painted") : null;
            Sprite Sky(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtSky + "BG_Sky_" + n + ".png");
            Sprite skySpring = Sky("Spring"), skyRain = Sky("Rain"), skyAutumn = Sky("Autumn"), skyWinter = Sky("Winter"), skyGolden = Sky("Golden");
            int skyCount = (skySpring ? 1 : 0) + (skyRain ? 1 : 0) + (skyAutumn ? 1 : 0) + (skyWinter ? 1 : 0) + (skyGolden ? 1 : 0);

            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Install Seasons");
            foreach (var go in scene.GetRootGameObjects()) if (go.name == RootName) Undo.DestroyObjectImmediate(go);
            var root = new GameObject(RootName);
            var atmosphere = root.AddComponent<SeasonAtmosphere>();
            atmosphere.Configure(petal, rain, leaf, snow);
            atmosphere.ConfigureArt(golden, painted ? 2 : 1, skySpring, skyRain, skyAutumn, skyWinter, skyGolden);
            Undo.RegisterCreatedObjectUndo(root, "Install Seasons");
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root;

            bool ok = petal != null && rain != null && leaf != null && snow != null;
            string msg = "Fall Seven: seasons installed with " + (painted ? "painted weather" : "simple weather") + ", " + skyCount + "/5 painted skies"
                         + (golden != null ? ", golden motes" : "") + (ok ? "" : " (some weather textures are missing)") +
                         ". In Play mode: 0 falls spring · 1 rain · 2 autumn · 3 winter · repeating · golden spring from the 7th fall.";
            if (ok) Debug.Log(msg); else Debug.LogWarning(msg);
            if (EditorUtility.DisplayDialog("Seasons installed", msg.Replace("Fall Seven: ", "") + "\n\nSave the scene now?", "Save scene", "Not yet"))
                EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Creates or updates Art/FX/Weather/mat_weather_&lt;name&gt;.mat using <paramref name="texturePath"/> and an unlit sprite shader.</summary>
        static Material WeatherMaterial(string texturePath, string name)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex == null) { Debug.LogWarning("Fall Seven: missing " + texturePath); return null; }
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
