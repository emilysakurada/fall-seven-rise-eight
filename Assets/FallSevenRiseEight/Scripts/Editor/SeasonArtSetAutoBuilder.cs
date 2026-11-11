using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FallSevenRiseEight.EditorTools
{
    /// <summary>
    /// Keeps Assets/FallSevenRiseEight/Resources/SeasonArtSet.asset up to date by itself:
    /// when Unity opens, whenever a matching file is imported, moved or deleted, and before every build.
    /// Files are found by name anywhere under Assets (e.g. Tree_Spring.png in Art/Terrain/Trees is fine).
    /// Menu: Fall Seven ▸ Art ▸ Refresh Season Art (normally not needed).
    /// </summary>
    [InitializeOnLoad]
    public class SeasonArtSetAutoBuilder : AssetPostprocessor, IPreprocessBuildWithReport
    {
        const string AssetPath = "Assets/FallSevenRiseEight/Resources/SeasonArtSet.asset";
        static readonly string[] Watched =
        {
            "Weather_Petals", "Weather_Rain", "Weather_Leaves", "Weather_Snow", "Weather_Golden",
            "fx_weather_petal", "fx_weather_rain", "fx_weather_leaf", "fx_weather_snow",
            "BG_Sky_Spring", "BG_Sky_Rain", "BG_Sky_Autumn", "BG_Sky_Winter", "BG_Sky_Golden",
            "Tree_Spring", "Tree_Summer", "Tree_Autumn", "Tree_Winter",
        };
        static bool queued;

        static SeasonArtSetAutoBuilder() => Queue();

        static void Queue()
        {
            if (queued) return;
            queued = true;
            EditorApplication.delayCall += () => { queued = false; Rebuild(false); };
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var list in new[] { imported, deleted, moved, movedFrom })
                foreach (var p in list)
                    if (System.Array.IndexOf(Watched, Path.GetFileNameWithoutExtension(p)) >= 0) { Queue(); return; }
        }

        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report) => Rebuild(false);

        [MenuItem("Fall Seven/Art/Refresh Season Art", false, 450)]
        static void RefreshMenu() => Rebuild(true);

        /// <summary>Finds every season file by name and writes the asset only if something changed.</summary>
        public static void Rebuild(bool log)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            { if (!EditorApplication.isPlayingOrWillChangePlaymode) Queue(); return; }

            var set = AssetDatabase.LoadAssetAtPath<SeasonArtSet>(AssetPath);
            bool created = false;
            if (set == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
                set = ScriptableObject.CreateInstance<SeasonArtSet>();
                AssetDatabase.CreateAsset(set, AssetPath);
                created = true;
            }

            var so = new SerializedObject(set);
            bool changed = false;
            void Tex(string field, string file) => changed |= Assign(so, field, Find<Texture2D>(file));
            void Spr(string field, string file) => changed |= Assign(so, field, Find<Sprite>(file));

            Tex("weatherPetals", "Weather_Petals"); Tex("weatherRain", "Weather_Rain"); Tex("weatherLeaves", "Weather_Leaves");
            Tex("weatherSnow", "Weather_Snow"); Tex("weatherGolden", "Weather_Golden");
            Tex("fxPetal", "fx_weather_petal"); Tex("fxRain", "fx_weather_rain"); Tex("fxLeaf", "fx_weather_leaf"); Tex("fxSnow", "fx_weather_snow");
            Spr("skySpring", "BG_Sky_Spring"); Spr("skyRain", "BG_Sky_Rain"); Spr("skyAutumn", "BG_Sky_Autumn");
            Spr("skyWinter", "BG_Sky_Winter"); Spr("skyGolden", "BG_Sky_Golden");
            Spr("treeSpring", "Tree_Spring"); Spr("treeSummer", "Tree_Summer"); Spr("treeAutumn", "Tree_Autumn"); Spr("treeWinter", "Tree_Winter");
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            changed |= Assign(so, "particleShader", shader);

            if (changed || created)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(set);
                AssetDatabase.SaveAssets();
            }
            if (log || created)
                Debug.Log("Fall Seven: season art " + (created ? "set up" : "refreshed") + " — " + Summary(set));
        }

        static bool Assign(SerializedObject so, string field, Object value)
        {
            var p = so.FindProperty(field);
            if (p == null || p.objectReferenceValue == value) return false;
            p.objectReferenceValue = value;
            return true;
        }

        /// <summary>The asset whose file name is exactly <paramref name="name"/>.png; prefers Art/Environment if there are copies.</summary>
        static T Find<T>(string name) where T : Object
        {
            string best = null;
            foreach (var guid in AssetDatabase.FindAssets(name + " t:Texture2D"))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(p) != name || !p.StartsWith("Assets/")) continue;
                if (best == null || (p.Contains("/Environment/") && !best.Contains("/Environment/")) || (p.Length < best.Length && p.Contains("/Environment/") == best.Contains("/Environment/")))
                    best = p;
            }
            return best == null ? null : AssetDatabase.LoadAssetAtPath<T>(best);
        }

        static string Summary(SeasonArtSet s)
        {
            int Count(params Object[] o) { int n = 0; foreach (var x in o) if (x != null) n++; return n; }
            return (s.HasPaintedWeather ? "painted weather" : "simple weather") + (s.weatherGolden != null ? " + golden motes" : "")
                   + ", skies " + Count(s.skySpring, s.skyRain, s.skyAutumn, s.skyWinter, s.skyGolden) + "/5"
                   + ", trees " + Count(s.treeSpring, s.treeSummer, s.treeAutumn, s.treeWinter) + "/4"
                   + (s.particleShader != null ? "" : " (no particle shader found)");
        }
    }
}
