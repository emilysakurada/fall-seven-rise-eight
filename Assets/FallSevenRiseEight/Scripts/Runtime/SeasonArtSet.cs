using UnityEngine;

namespace FallSevenRiseEight
{
    /// <summary>
    /// The art the seasons use, kept in Resources/SeasonArtSet.asset so the game can find it on its own.
    /// You never fill this in by hand: SeasonArtSetAutoBuilder (editor) finds the files by name wherever they are
    /// in the project and updates it whenever art is imported, and again before every build.
    /// Every field is optional; anything missing just falls back to the simpler effect.
    /// </summary>
    public class SeasonArtSet : ScriptableObject
    {
        public const string ResourcePath = "SeasonArtSet";

        [Header("Painted weather sheets (2×2, Weather_*.png)")]
        public Texture2D weatherPetals, weatherRain, weatherLeaves, weatherSnow, weatherGolden;

        [Header("Simple fallback particles (fx_weather_*.png)")]
        public Texture2D fxPetal, fxRain, fxLeaf, fxSnow;

        [Header("Seasonal skies (BG_Sky_*.png)")]
        public Sprite skySpring, skyRain, skyAutumn, skyWinter, skyGolden;

        [Header("Seasonal trees (Tree_*.png, identical trunks)")]
        public Sprite treeSpring, treeSummer, treeAutumn, treeWinter;

        [Header("Particle shader (kept here so builds include it)")]
        public Shader particleShader;

        public bool HasPaintedWeather => weatherPetals != null && weatherRain != null && weatherLeaves != null && weatherSnow != null;
    }
}
