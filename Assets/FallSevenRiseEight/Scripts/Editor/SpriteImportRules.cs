using UnityEditor;
using UnityEngine;

namespace FallSevenRiseEight.EditorTools
{
    /// <summary>
    /// Applies the Frame 07 production spec to every PNG under Assets/FallSevenRiseEight/Art:
    /// Sprite, 100 PPU, Full Rect, bilinear, no mipmaps, and the agreed pivot / 9-slice border per file name.
    /// Re-runs on every import, so the spec can't drift. Edit the table below if a pivot ever changes.
    /// </summary>
    public class SpriteImportRules : AssetPostprocessor
    {
        const string ArtRoot = "Assets/FallSevenRiseEight/Art/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot) || !assetPath.EndsWith(".png")) return;
            var ti = (TextureImporter)assetImporter;
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100f;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.alphaIsTransparency = true;
            ti.wrapMode = file.StartsWith("spr_plat_underfill") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.maxTextureSize = file.StartsWith("bg_far") ? 4096 : 2048;
            ti.crunchedCompression = file.StartsWith("bg_");

            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = PivotFor(file);
            s.spriteBorder = BorderFor(file);
            ti.SetTextureSettings(s);
        }

        static Vector2 PivotFor(string f)
        {
            if (EnvironmentArtManifest.TryGet(f, out var env)) return env.pivot;            // Art/Environment: see ENVIRONMENT_ART_SPEC.md
            if (f.StartsWith("spr_char_daruma")) return new Vector2(0.5f, 0f);        // base of the doll
            if (f.StartsWith("spr_plat_stone")) return new Vector2(0f, 0.95f);         // left end of the walk surface
            if (f.StartsWith("spr_plat_floating")) return new Vector2(0.5f, 0.85f);    // centre of the walk surface
            if (f.StartsWith("spr_plat_underfill")) return new Vector2(0f, 1f);
            if (f.StartsWith("spr_obs_bridge")) return new Vector2(0f, 0.573f);        // deck height at the posts
            if (f.StartsWith("spr_obs_stepstone")) return new Vector2(0.5f, 0.865f);
            if (f.StartsWith("spr_haz_pitshade")) return new Vector2(0.5f, 0f);
            if (f.StartsWith("spr_prop_shrine_hall")) return new Vector2(0.5f, 0.077f);
            if (f.StartsWith("spr_prop_bell")) return new Vector2(0.5f, 1f);
            return new Vector2(0.5f, 0.5f);
        }

        // Vector4 = (left, bottom, right, top) in pixels
        static Vector4 BorderFor(string f)
        {
            if (f == "ui_panel_hud") return new Vector4(48, 0, 48, 0);
            if (f.StartsWith("spr_haz_pitshade")) return new Vector4(0, 60, 0, 60);
            return Vector4.zero;
        }
    }
}
