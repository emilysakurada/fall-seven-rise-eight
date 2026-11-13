using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FallSevenRiseEight
{
    /// <summary>
    /// The daruma's speech box: a paper card floating above the daruma in the world (built in code, nothing to set up).
    /// A round portrait on the left shows the daruma's current face (so it smiles, and shows both eyes once painted).
    /// Each page types out; the Next button, a click on it, or E / Enter / Space / ↓ finishes the line or turns the page.
    /// After the last page the box fades and <see cref="Done"/> becomes true. Used for the opening and the ending.
    /// </summary>
    public class DarumaDialogue : MonoBehaviour
    {
        const float PixelsToUnits = 0.01f;                  // 100 canvas px = 1 world unit
        const float BoxW = 800f, BoxH = 210f;
        const float CharsPerSecond = 40f;
        const int SortingOrder = 50;                         // above sparks, foreground and the daruma

        public bool Done { get; private set; }

        Transform target;
        Vector3 offset = new Vector3(0f, 2.65f, 0f);
        string[] pages;
        RectTransform box;
        CanvasGroup group;
        Text body;
        Button next;
        Image portraitBody, portraitFace;
        SpriteRenderer srBody, srFace;
        Camera cam;
        bool clicked;

        /// <summary>Shows the pages above <paramref name="follow"/> (the daruma).</summary>
        public static DarumaDialogue Show(Transform follow, string speaker, params string[] pages)
        {
            var go = new GameObject("DarumaDialogue");
            var d = go.AddComponent<DarumaDialogue>();
            d.target = follow; d.pages = pages;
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
            gameObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;   // crisp text at world scale
            gameObject.AddComponent<GraphicRaycaster>();                           // so the Next button can be clicked
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var rt = (RectTransform)transform;
            rt.sizeDelta = new Vector2(BoxW + 40f, BoxH + 80f);
            rt.localScale = Vector3.one * PixelsToUnits;

            var paper = StoryUI.Rounded(22, 3);
            var boxImg = StoryUI.Img("Box", rt, paper, StoryUI.Paper, Vector2.zero, new Vector2(BoxW, BoxH), true);
            box = boxImg.rectTransform;
            StoryUI.Img("GoldLine", box, StoryUI.Rounded(18, 2, true), StoryUI.Gold, Vector2.zero, new Vector2(BoxW - 22f, BoxH - 22f), true);
            StoryUI.Img("Tail", box, StoryUI.Tail(), StoryUI.Paper, new Vector2(-BoxW / 2f + 120f, -BoxH / 2f - 15f), new Vector2(56f, 40f));

            // portrait: the daruma's own body + face sprites in a round paper frame
            float px = -BoxW / 2f + 105f;
            StoryUI.Img("PortraitFrame", box, StoryUI.Rounded(64, 4), new Color32(0xF1, 0xE3, 0xC6, 0xFF), new Vector2(px, 0f), new Vector2(150f, 150f));
            FindDarumaRenderers();
            portraitBody = StoryUI.Img("PortraitBody", box, srBody != null ? srBody.sprite : null, Color.white, new Vector2(px, -4f), new Vector2(118f, 126f));
            portraitFace = StoryUI.Img("PortraitFace", box, srFace != null ? srFace.sprite : null, Color.white, new Vector2(px, -4f), new Vector2(118f, 126f));
            portraitBody.preserveAspect = portraitFace.preserveAspect = true;
            portraitBody.enabled = portraitBody.sprite != null;
            portraitFace.enabled = portraitFace.sprite != null;

            // name tab
            var tab = StoryUI.Img("NameTab", box, paper, StoryUI.DarumaRed, new Vector2(-BoxW / 2f + 105f, BoxH / 2f + 2f), new Vector2(170f, 48f), true);
            StoryUI.Label("Name", tab.rectTransform, speaker, 26, FontStyle.Bold, StoryUI.PaperText, Vector2.zero, new Vector2(170f, 48f));

            float textL = -BoxW / 2f + 200f, textR = BoxW / 2f - 40f;
            body = StoryUI.Label("Body", box, "", 30, FontStyle.Normal, StoryUI.Ink, new Vector2((textL + textR) / 2f, 12f), new Vector2(textR - textL, BoxH - 80f), TextAnchor.MiddleLeft);
            body.lineSpacing = 1.1f;

            // Next button
            var nextImg = StoryUI.Img("Next", box, paper, StoryUI.DarumaRed, new Vector2(BoxW / 2f - 92f, -BoxH / 2f + 30f), new Vector2(140f, 44f), true);
            nextImg.raycastTarget = true;
            next = nextImg.gameObject.AddComponent<Button>();
            next.targetGraphic = nextImg;
            var nav = next.navigation; nav.mode = Navigation.Mode.None; next.navigation = nav;
            next.onClick.AddListener(() => clicked = true);
            StoryUI.Label("Text", nextImg.rectTransform, "Next ▸", 24, FontStyle.Bold, StoryUI.PaperText, Vector2.zero, new Vector2(140f, 44f));
            next.gameObject.SetActive(false);

            Place(0f);
            StartCoroutine(Run());
        }

        void FindDarumaRenderers()
        {
            if (target == null) return;
            foreach (var sr in target.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.name == "Body" && srBody == null) srBody = sr;
                else if (sr.name == "Face" && srFace == null) srFace = sr;
            }
        }

        IEnumerator Run()
        {
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)           // pop in
            {
                float k = t / 0.35f;
                group.alpha = k;
                box.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, BackOut(k));
                yield return null;
            }
            group.alpha = 1f; box.localScale = Vector3.one;

            foreach (var page in pages)
            {
                next.gameObject.SetActive(false);
                clicked = false;
                yield return null;                                        // a fresh frame: one press never counts twice
                float shown = 0f;
                while (shown < page.Length)
                {
                    shown += CharsPerSecond * Time.deltaTime;
                    body.text = page.Substring(0, Mathf.Min(page.Length, Mathf.FloorToInt(shown)));
                    if (KeyAdvance()) break;                              // show the whole line at once
                    yield return null;
                }
                body.text = page;
                next.gameObject.SetActive(true);
                clicked = false;
                yield return null;
                while (!clicked && !KeyAdvance()) yield return null;
            }

            next.gameObject.SetActive(false);
            for (float t = 0f; t < 0.3f; t += Time.deltaTime) { group.alpha = 1f - t / 0.3f; yield return null; }
            Done = true;
            Destroy(gameObject);
        }

        void LateUpdate()
        {
            Place(Time.time);
            if (srFace != null && portraitFace != null && portraitFace.sprite != srFace.sprite) { portraitFace.sprite = srFace.sprite; portraitFace.enabled = srFace.sprite != null; }
        }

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

        static bool KeyAdvance() => InputReader.InteractPressed() || InputReader.JumpPressed();

        static float BackOut(float k) { const float s = 1.6f; k -= 1f; return k * k * ((s + 1f) * k + s) + 1f; }
    }
}
