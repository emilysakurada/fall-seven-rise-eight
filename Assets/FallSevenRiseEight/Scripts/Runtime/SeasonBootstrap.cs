using UnityEngine;
using UnityEngine.SceneManagement;

namespace FallSevenRiseEight
{
    /// <summary>
    /// Makes the seasons run on their own. Whenever a scene with the game in it loads (including after Restart),
    /// this adds a "Seasons (auto)" object with a <see cref="SeasonAtmosphere"/>, set up from Resources/SeasonArtSet:
    /// each fall moves the world to the next season (spring → rain → autumn → winter …, golden spring from the 7th fall),
    /// swapping the sky painting, the weather and the seasonal trees.
    /// Nothing to place or click. If the scene already has a SeasonAtmosphere (e.g. from the Seasons installer), it does nothing.
    /// Visual only: movement, repairs and checkpoints are untouched.
    /// </summary>
    public static class SeasonBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure();                                   // the first scene is already loaded when this runs
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure();

        static void Ensure()
        {
            if (Object.FindFirstObjectByType<GameState>() == null) return;              // not the game scene
            if (Object.FindFirstObjectByType<SeasonAtmosphere>() != null) return;       // already set up

            var art = Resources.Load<SeasonArtSet>(SeasonArtSet.ResourcePath);
            if (art == null) { Debug.LogWarning("Fall Seven: Resources/SeasonArtSet not found; seasons are off. Open the project in Unity once so it is created."); return; }

            var shader = art.particleShader != null ? art.particleShader : Shader.Find("Sprites/Default");
            Material Mat(Texture2D painted, Texture2D simple)
            {
                var tex = art.HasPaintedWeather ? painted : simple;
                if (tex == null || shader == null) return null;
                return new Material(shader) { name = "Weather_" + tex.name, mainTexture = tex };
            }

            var go = new GameObject("Seasons (auto)");
            var atmosphere = go.AddComponent<SeasonAtmosphere>();              // Start() runs next frame, after this setup
            atmosphere.Configure(Mat(art.weatherPetals, art.fxPetal), Mat(art.weatherRain, art.fxRain),
                                 Mat(art.weatherLeaves, art.fxLeaf), Mat(art.weatherSnow, art.fxSnow));
            atmosphere.ConfigureArt(art.weatherGolden != null && shader != null ? new Material(shader) { name = "Weather_Golden", mainTexture = art.weatherGolden } : null,
                                    art.HasPaintedWeather ? 2 : 1,
                                    art.skySpring, art.skyRain, art.skyAutumn, art.skyWinter, art.skyGolden);
            atmosphere.ConfigureTrees(art.treeSpring, art.treeSummer, art.treeAutumn, art.treeWinter);
        }
    }
}
