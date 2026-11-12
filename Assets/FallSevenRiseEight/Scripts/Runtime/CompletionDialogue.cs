using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FallSevenRiseEight
{
    /// <summary>
    /// A small paper dialogue box that floats above the daruma in the world (built in code, nothing to set up).
    /// Pops in, bobs gently, types each page out; Interact / Space / click finishes the line or turns the page.
    /// After the last page it fades away and <see cref="Done"/> becomes true.
    /// </summary>
    public class CompletionDialogue : MonoBehaviour
    {
        const float PixelsToUnits = 0.01f;            // 100 canvas px = 1 world unit
        const float BoxW = 720f, BoxH = 230f;
        const float CharsPerSecond = 42f;
        const int SortingOrder = 50;                   // above sparks, foreground and the daruma

        static readonly Color Paper = new Color32(0xF8, 0xF0, 0xDE, 0xF5);
        static readonly Color Ink = new Color32(0x3A, 0x2C, 0x2E, 0xFF);
        static readonly Color Gold = new Color32(0xC9, 0x9A, 0x3C, 0xFF);
        static readonly Color DarumaRed = new Color32(0xB0, 0x3A, 0x2A, 0xFF);

        public bool Done { get; private set; }

        Transform target;
        Vector3 offset;
        string[] pages;
        RectTransform box;
        CanvasGroup group;
        Text body, more;
        Camera cam;

        /// <summary>Shows the pages above <paramref name="follow"/>.</summary>
        public static CompletionDialogue Show(Transform follow, string speaker, params string[] pages)
        {
            var go = new GameObject("CompletionDialogue");
            var d = go.AddComponent<CompletionDialogue>();
            d.target = follow; d.pages = pages; d.offset = new Vector3(0f, 2.75f, 0f);
            d.Build(speaker);
            return d;
        }

        void Build(string speaker)
        {
            cam = Camera.main;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 3f;                   // sharp text at world scale
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var rt = (RectTransform)transform;
            rt.sizeDelta = new Vector2(BoxW, BoxH + 60f);
            rt.localScale = Vector3.one * PixelsToUnits;

            var font = LoadFont();
            var panel = MakeSprite(128, 22, 3);                    // rounded paper card with an ink edge
            box = Img("Box", rt, panel, Paper, Vector2.zero, new Vector2(BoxW, BoxH));
            box.GetComponent<Image>().type = Image.Type.Sliced;
            var inner = Img("GoldLine", box, MakeSprite(128, 18, 2, true), Gold, Vector2.zero, new Vector2(BoxW - 22f, BoxH - 22f));
            inner.GetComponent<Image>().type = Image.Type.Sliced;
            inner.GetComponent<Image>().raycastTarget = false;

            // speech tail pointing down at the daruma
            Img("Tail", box, MakeTail(), Paper, new Vector2(-BoxW * 0.18f, -BoxH / 2f - 15f), new Vector2(56f, 40f));

            // name tab
            var tab = Img("NameTab", box, panel, DarumaRed, new Vector2(-BoxW / 2f + 120f, BoxH / 2f), new Vector2(190f, 52f));
            tab.GetComponent<Image>().type = Image.Type.Sliced;
            Label("Name", tab, speaker, 28, FontStyle.Bold, new Color32(0xFB, 0xF3, 0xE4, 0xFF), Vector2.zero, new Vector2(190f, 52f), TextAnchor.MiddleCenter, font);

            body = Label("Body", box, "", 30, FontStyle.Normal, Ink, new Vector2(0f, 4f), new Vector2(BoxW - 90f, BoxH - 70f), TextAnchor.MiddleLeft, font);
            body.lineSpacing = 1.1f;
            more = Label("Next", box, "E ▸", 22, FontStyle.Bold, Gold, new Vector2(BoxW / 2f - 52f, -BoxH / 2f + 24f), new Vector2(80f, 30f), TextAnchor.MiddleRight, font);
            more.enabled = false;

            Place(0f);
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            // pop in
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                float k = t / 0.35f;
                group.alpha = k;
                box.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, BackOut(k));
                yield return null;
            }
            group.alpha = 1f; box.localScale = Vector3.one;

            foreach (var page in pages)
            {
                more.enabled = false;
                yield return null;                               // a fresh frame so one key press never counts twice
                float shown = 0f;
                while (shown < page.Length)
                {
                    shown += CharsPerSecond * Time.deltaTime;
                    body.text = page.Substring(0, Mathf.Min(page.Length, Mathf.FloorToInt(shown)));
                    if (Advance()) break;                        // skip to the full line
                    yield return null;
                }
                body.text = page;
                more.enabled = true;
                yield return null;
                while (!Advance()) { more.color = new Color(Gold.r, Gold.g, Gold.b, 0.55f + 0.45f * Mathf.Sin(Time.time * 5f)); yield return null; }
            }

            // fade out
            more.enabled = false;
            for (float t = 0f; t < 0.3f; t += Time.deltaTime) { group.alpha = 1f - t / 0.3f; yield return null; }
            Done = true;
            Destroy(gameObject);
        }

        void LateUpdate() => Place(Time.time);

        /// <summary>Above the daruma with a gentle bob, kept inside the camera view.</summary>
        void Place(float time)
        {
            if (target == null) return;
            var p = target.position + offset + Vector3.up * (Mathf.Sin(time * 1.8f) * 0.06f);
            if (cam != null && cam.orthographic)
            {
                float halfW = cam.orthographicSize * cam.aspect, w = BoxW * PixelsToUnits / 2f + 0.3f;
                float top = cam.transform.position.y + cam.orthographicSize - (BoxH * PixelsToUnits / 2f + 0.5f);
                p.x = Mathf.Clamp(p.x, cam.transform.position.x - halfW + w, cam.transform.position.x + halfW - w);
                p.y = Mathf.Min(p.y, top);
            }
            p.z = 0f;
            transform.position = p;
        }

        static bool Advance()
        {
            if (InputReader.InteractPressed() || InputReader.JumpPressed()) return true;
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame) return true;
            var t = Touchscreen.current;
            if (t != null && t.primaryTouch.press.wasPressedThisFrame) return true;
#endif
            return false;
        }

        static float BackOut(float k) { const float s = 1.6f; k -= 1f; return k * k * ((s + 1f) * k + s) + 1f; }

        // ------------------------------------------------------------------ building blocks
        static Font LoadFont()
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
            return f;
        }

        static RectTransform Img(string name, RectTransform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite; img.color = color; img.raycastTarget = false;
            return rt;
        }

        static Text Label(string name, RectTransform parent, string text, int size, FontStyle style, Color color, Vector2 pos, Vector2 box, TextAnchor align, Font font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchoredPosition = pos; rt.sizeDelta = box;
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style; t.color = color; t.text = text; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>White rounded rectangle (9-sliced). Filled with a darker ink edge, or outline-only for the gold line.</summary>
        static Sprite MakeSprite(int n, int radius, int edge, bool outlineOnly = false)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float h = n / 2f;                                              // rounded-box distance field
                    float qx = Mathf.Abs(x + 0.5f - h) - (h - radius), qy = Mathf.Abs(y + 0.5f - h) - (h - radius);
                    float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float d = -outside;                                            // distance inside the rounded edge
                    float a = Mathf.Clamp01(d + 0.5f);
                    float rim = Mathf.Clamp01(edge + 0.5f - d);                   // 1 on the edge band
                    Color c;
                    if (outlineOnly) c = new Color(1f, 1f, 1f, a * rim * 0.9f);
                    else c = Color.Lerp(Color.white, new Color(0.3f, 0.24f, 0.24f), rim * 0.85f) * new Color(1f, 1f, 1f, a);
                    px[y * n + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            float b = radius + edge + 2;
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        /// <summary>Downward speech tail with an ink edge on its two slanted sides.</summary>
        static Sprite MakeTail()
        {
            const int w = 56, h = 40;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            Vector2 tip = new Vector2(w * 0.3f, 0f), l = new Vector2(0f, h), r = new Vector2(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float dl = Side(tip, l, p), dr = Side(r, tip, p);
                    float inside = Mathf.Min(dl, dr);
                    float a = Mathf.Clamp01(inside + 0.5f);
                    float rim = Mathf.Clamp01(3.5f - inside) * (y < h - 3 ? 1f : 0f);
                    px[y * w + x] = Color.Lerp(Color.white, new Color(0.3f, 0.24f, 0.24f), rim * 0.85f) * new Color(1f, 1f, 1f, a);
                }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        static float Side(Vector2 a, Vector2 b, Vector2 p)   // signed distance, positive to the right of a→b
        {
            var e = (b - a).normalized;
            return -(e.x * (p.y - a.y) - e.y * (p.x - a.x));
        }
    }
}
