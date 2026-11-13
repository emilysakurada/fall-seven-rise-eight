using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FallSevenRiseEight
{
    /// <summary>
    /// Shared look for the story UI (dialogue box, title, How to Play, About the Daruma): the paper-and-ink colours
    /// of the existing ending card, rounded paper sprites drawn once in code, and small builders for images and text.
    /// Font: Resources/Fonts/StoryFont (.ttf/.otf) if the project has one, otherwise Unity's built-in font.
    /// </summary>
    public static class StoryUI
    {
        public static readonly Color Paper = new Color32(0xF8, 0xF0, 0xDE, 0xF5);
        public static readonly Color Card = new Color(0.97f, 0.93f, 0.84f, 0.97f);      // same as the ending card
        public static readonly Color Dim = new Color(0.12f, 0.09f, 0.11f, 0.55f);       // same as the ending backdrop
        public static readonly Color Ink = new Color32(0x3A, 0x2C, 0x2E, 0xFF);
        public static readonly Color InkSoft = new Color32(0x3A, 0x2C, 0x2E, 0xAA);
        public static readonly Color Gold = new Color32(0xC9, 0x9A, 0x3C, 0xFF);
        public static readonly Color DarumaRed = new Color32(0xB0, 0x3A, 0x2A, 0xFF);
        public static readonly Color PaperText = new Color32(0xFB, 0xF3, 0xE4, 0xFF);

        static Font font;
        static bool fontLoaded, japanese;
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        public static Font Font { get { LoadFont(); return font; } }

        /// <summary>True only when Resources/Fonts/StoryFont exists and contains kanji (the built-in font has none in WebGL).</summary>
        public static bool FontHasJapanese { get { LoadFont(); return japanese; } }

        static void LoadFont()
        {
            if (fontLoaded) return;
            fontLoaded = true;
            var custom = Resources.Load<Font>("Fonts/StoryFont");
            if (custom != null)
            {
                font = custom;
                japanese = custom.HasCharacter('転') && custom.HasCharacter('起');
                return;
            }
            try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (font == null) { try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            return rt;
        }

        public static Image Img(string name, Transform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size, bool sliced = false)
        {
            var rt = Rect(name, parent, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = color; img.raycastTarget = false;
            if (sliced) img.type = Image.Type.Sliced;
            return img;
        }

        public static Text Label(string name, Transform parent, string text, int size, FontStyle style, Color color, Vector2 pos, Vector2 box, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect(name, parent, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font; t.fontSize = size; t.fontStyle = style; t.color = color; t.text = text; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>White rounded box with an ink rim (9-sliced); outlineOnly gives just the rim (for the gold inner line).</summary>
        public static Sprite Rounded(int radius, int edge, bool outlineOnly = false)
        {
            string key = "r" + radius + "_" + edge + "_" + outlineOnly;
            if (sprites.TryGetValue(key, out var cached) && cached != null) return cached;
            const int n = 128;
            var tex = NewTex(n, n);
            var px = new Color[n * n];
            float h = n / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - h) - (h - radius), qy = Mathf.Abs(y + 0.5f - h) - (h - radius);
                    float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float d = -outside;                                                   // distance inside the edge
                    float a = Mathf.Clamp01(d + 0.5f);
                    float rim = Mathf.Clamp01(edge + 0.5f - d);
                    px[y * n + x] = outlineOnly ? new Color(1f, 1f, 1f, a * rim * 0.9f) : Shade(rim, a);
                }
            tex.SetPixels(px); tex.Apply();
            float b = Mathf.Min(radius + edge + 2, n / 2 - 1);
            var s = Sprite.Create(tex, new UnityEngine.Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            sprites[key] = s;
            return s;
        }

        /// <summary>Downward speech tail with an ink edge on its slanted sides (top edge open to join the box).</summary>
        public static Sprite Tail()
        {
            if (sprites.TryGetValue("tail", out var cached) && cached != null) return cached;
            const int w = 56, h = 40;
            var tex = NewTex(w, h);
            var px = new Color[w * h];
            Vector2 tip = new Vector2(w * 0.3f, 0f), l = new Vector2(0f, h), r = new Vector2(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float inside = Mathf.Min(Side(tip, l, p), Side(r, tip, p));
                    float a = Mathf.Clamp01(inside + 0.5f);
                    float rim = Mathf.Clamp01(3.5f - inside) * (y < h - 3 ? 1f : 0f);
                    px[y * w + x] = Shade(rim, a);
                }
            tex.SetPixels(px); tex.Apply();
            var s = Sprite.Create(tex, new UnityEngine.Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            sprites["tail"] = s;
            return s;
        }

        static Texture2D NewTex(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        static Color Shade(float rim, float a) => Color.Lerp(Color.white, new Color(0.3f, 0.24f, 0.24f), rim * 0.85f) * new Color(1f, 1f, 1f, a);
        static float Side(Vector2 a, Vector2 b, Vector2 p)   // signed distance, positive inside (to the right of a→b)
        {
            var e = (b - a).normalized;
            return -(e.x * (p.y - a.y) - e.y * (p.x - a.x));
        }
    }
}
