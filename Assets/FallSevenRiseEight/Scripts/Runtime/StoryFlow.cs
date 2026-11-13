using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FallSevenRiseEight
{
    /// <summary>
    /// The story around the level, added automatically to any scene with a daruma (nothing to set up):
    ///   Title (first launch only) → How to Play → opening dialogue (2 pages) → gameplay.
    ///   Restart (a scene reload) is a new game: it goes straight to the opening dialogue again.
    ///   Respawning after a fall never reloads the scene, so the opening never repeats mid-game.
    /// Also adds an "About the Daruma" page, reachable from the title and from the ending card.
    /// All panels live on the existing HUD canvas and use the existing EventSystem; buttons are copies of the
    /// ending card's Restart button so they share its look. The player can't move while any of it is open.
    /// </summary>
    public class StoryFlow : MonoBehaviour
    {
        public const string Speaker = "Daruma";
        static readonly string[] OpeningPages =
        {
            "I've made a wish! Now I need to reach the shrine to make it come true.",
            "The path looks tricky... but a daruma always gets back up!",
        };

        static bool titleSeen;                       // per app session; Restart skips the title

        /// <summary>True while the title, How to Play or About page is open (the ending uses it to ignore E / Enter).</summary>
        public static bool MenuOpen { get; private set; }

        /// <summary>True from scene load until the opening dialogue ends (the player is locked during it).</summary>
        public static bool IntroPlaying { get; private set; }

        PlayerController player;
        Canvas hud;
        Button template;
        GameObject title, howTo, about;
        Button startButton, beginButton, aboutFromTitle, closeAbout, aboutFromEnding;
        GameObject returnTo;                         // what to select after About closes
        bool begin;

        // ------------------------------------------------------------------ bootstrap
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { titleSeen = false; MenuOpen = false; IntroPlaying = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
            Ensure();
        }

        static void OnLoaded(Scene s, LoadSceneMode m) => Ensure();

        static void Ensure()
        {
            if (FindFirstObjectByType<StoryFlow>() != null) return;          // already running in this scene
            MenuOpen = false;
            IntroPlaying = false;
            if (FindFirstObjectByType<PlayerController>() == null) return;
            new GameObject("Story Flow (auto)").AddComponent<StoryFlow>();
        }

        void Awake()
        {
            player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.SetControlLocked(true);       // before the first frame of gameplay
            IntroPlaying = player != null;
        }

        // ------------------------------------------------------------------ flow
        IEnumerator Start()
        {
            FindHud();
            BuildPanels();
            AddEndingAboutButton();

            if (!titleSeen && title != null)
            {
                Open(title, startButton != null ? startButton.gameObject : null);
                begin = false;
                while (!begin) yield return null;                         // Start Game → How to Play → Begin
            }
            titleSeen = true;
            CloseAll();
            yield return new WaitForSeconds(0.25f);

            if (player != null)
            {
                var talk = DarumaDialogue.Show(player.transform, Speaker, OpeningPages);
                while (talk != null && !talk.Done) yield return null;
                yield return null;                                        // the closing key press doesn't become a jump
                player.SetControlLocked(false);
            }
            IntroPlaying = false;
        }

        void Update()
        {
            if (about != null && about.activeSelf && CancelPressed()) CloseAbout();
        }

        // ------------------------------------------------------------------ panels
        void FindHud()
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode != RenderMode.WorldSpace && (hud == null || c.name == "HUD")) hud = c;
            // the HUD canvas was built without a GraphicRaycaster, so its buttons ignored the mouse (Enter still worked)
            if (hud != null && hud.GetComponent<GraphicRaycaster>() == null) hud.gameObject.AddComponent<GraphicRaycaster>();
            var shrine = FindFirstObjectByType<ShrineEnding>(FindObjectsInactive.Include);
            if (shrine != null) template = shrine.RestartButtonRef;
            if (template == null && hud != null)
                foreach (var b in hud.GetComponentsInChildren<Button>(true)) if (b.name == "RestartButton") { template = b; break; }
        }

        void BuildPanels()
        {
            if (hud == null) return;
            Sprite titleArt = null;
            foreach (var img in hud.GetComponentsInChildren<Image>(true)) if (img.name == "Title_JP") { titleArt = img.sprite; break; }

            // ---- title
            RectTransform card;
            title = Panel("Story_Title", new Vector2(900f, 640f), out card);
            if (titleArt != null) { var t = StoryUI.Img("Title_JP", card, titleArt, Color.white, new Vector2(0f, 170f), new Vector2(660f, 150f)); t.preserveAspect = true; }
            StoryUI.Label("Subtitle", card, "Fall Seven, Rise Eight", 42, FontStyle.Bold, StoryUI.Ink, new Vector2(0f, 60f), new Vector2(800f, 60f));
            startButton = MakeButton(card, "StartGame", "Start Game", new Vector2(0f, -55f), new Vector2(340f, 78f), 34, () => Open(howTo, beginButton.gameObject));
            aboutFromTitle = MakeButton(card, "AboutTheDaruma", "About the Daruma", new Vector2(0f, -155f), new Vector2(340f, 70f), 28, () => OpenAbout(aboutFromTitle.gameObject));
            StoryUI.Label("Hint", card, "Click, or use the arrow keys and Enter", 22, FontStyle.Normal, StoryUI.InkSoft, new Vector2(0f, -250f), new Vector2(800f, 36f));

            // ---- how to play
            howTo = Panel("Story_HowToPlay", new Vector2(900f, 640f), out card);
            StoryUI.Label("Heading", card, "How to Play", 46, FontStyle.Bold, StoryUI.Ink, new Vector2(0f, 235f), new Vector2(800f, 64f));
            StoryUI.Label("Controls", card,
                "Move:   A / D  or  ← →\nJump:   Space,  W  or  ↑\nRing the bell:   E  or  ↓",
                32, FontStyle.Normal, StoryUI.Ink, new Vector2(0f, 95f), new Vector2(720f, 170f));
            StoryUI.Label("Goal", card,
                "Follow the path to the shrine.\nIf you fall, you'll get back up at the last checkpoint.",
                28, FontStyle.Italic, StoryUI.DarumaRed, new Vector2(0f, -55f), new Vector2(760f, 100f));
            beginButton = MakeButton(card, "Begin", "Begin", new Vector2(0f, -200f), new Vector2(300f, 78f), 34, () => begin = true);

            // ---- about the daruma
            about = Panel("Story_AboutTheDaruma", new Vector2(980f, 800f), out card);
            StoryUI.Label("Heading", card, "About the Daruma", 46, FontStyle.Bold, StoryUI.Ink, new Vector2(0f, 340f), new Vector2(880f, 64f));
            const string p1 = "Daruma dolls are Japanese symbols of perseverance and good fortune.";
            const string p2 = "Traditionally, you paint one eye when making a wish or setting a goal, and the second when that wish or goal is fulfilled.";
            const string p4 = "It's a reminder to keep going, no matter how many times you fall.";
            if (StoryUI.FontHasJapanese)
            {
                StoryUI.Label("Text", card, p1 + "\n\n" + p2 + "\n\nThe saying 七転び八起き (nanakorobi yaoki) means 'Fall seven times, rise eight.'\n\n" + p4,
                    30, FontStyle.Normal, StoryUI.Ink, new Vector2(0f, 20f), new Vector2(860f, 560f));
            }
            else
            {
                // the built-in font has no kanji in a web build, so the saying is shown with the game's title lettering
                StoryUI.Label("Text", card, p1 + "\n\n" + p2, 30, FontStyle.Normal, StoryUI.Ink, new Vector2(0f, 175f), new Vector2(860f, 240f));
                if (titleArt != null) { var t = StoryUI.Img("Saying_JP", card, titleArt, Color.white, new Vector2(0f, 10f), new Vector2(520f, 86f)); t.preserveAspect = true; }
                StoryUI.Label("Saying", card, "The saying above (nanakorobi yaoki) means 'Fall seven times, rise eight.'\n\n" + p4,
                    30, FontStyle.Normal, StoryUI.Ink, new Vector2(0f, -140f), new Vector2(860f, 200f));
            }
            closeAbout = MakeButton(card, "Close", "Close", new Vector2(0f, -320f), new Vector2(260f, 70f), 30, CloseAbout);

            CloseAll();
        }

        /// <summary>Adds "About the Daruma" next to Restart on the ending card (Restart itself is unchanged).</summary>
        void AddEndingAboutButton()
        {
            if (template == null || about == null) return;
            var restartRT = (RectTransform)template.transform;
            var pos = restartRT.anchoredPosition;
            restartRT.anchoredPosition = new Vector2(pos.x - 165f, pos.y);
            aboutFromEnding = MakeButton(restartRT.parent, "AboutTheDaruma", "About the Daruma", new Vector2(pos.x + 165f, pos.y), new Vector2(300f, restartRT.sizeDelta.y), 28,
                () => OpenAbout(aboutFromEnding.gameObject));
        }

        GameObject Panel(string name, Vector2 size, out RectTransform card)
        {
            var root = StoryUI.Stretch(name, hud.transform);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = StoryUI.Dim;                                       // also blocks clicks on anything behind
            var cardImg = StoryUI.Img("Card", root, StoryUI.Rounded(26, 3), StoryUI.Card, Vector2.zero, size, true);
            StoryUI.Img("GoldLine", cardImg.rectTransform, StoryUI.Rounded(22, 2, true), StoryUI.Gold, Vector2.zero, size - new Vector2(26f, 26f), true);
            card = cardImg.rectTransform;
            return root.gameObject;
        }

        Button MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            Button b;
            if (template != null)
            {
                b = Instantiate(template, parent);
                b.gameObject.SetActive(true);
            }
            else
            {
                var img = StoryUI.Img(name, parent, StoryUI.Rounded(18, 3), new Color32(0xC4, 0x46, 0x30, 0xFF), pos, size, true);
                img.raycastTarget = true;
                b = img.gameObject.AddComponent<Button>();
                b.targetGraphic = img;
                StoryUI.Label("Text", img.rectTransform, label, fontSize, FontStyle.Bold, StoryUI.PaperText, Vector2.zero, size);
            }
            b.name = name;
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var text = b.GetComponentInChildren<Text>(true);
            if (text != null) { text.text = label; text.fontSize = fontSize; text.rectTransform.sizeDelta = size - new Vector2(10f, 8f); }
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(onClick);
            return b;
        }

        // ------------------------------------------------------------------ open / close
        void Open(GameObject panel, GameObject select)
        {
            CloseAll();
            if (panel == null) return;
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            MenuOpen = true;
            Select(select);
        }

        void CloseAll()
        {
            foreach (var p in new[] { title, howTo, about }) if (p != null) p.SetActive(false);
            MenuOpen = false;
        }

        void OpenAbout(GameObject from)
        {
            returnTo = from;
            bool fromTitle = title != null && title.activeSelf;
            about.SetActive(true);
            about.transform.SetAsLastSibling();
            if (fromTitle) title.SetActive(false);
            MenuOpen = true;
            Select(closeAbout.gameObject);
        }

        void CloseAbout()
        {
            if (about == null || !about.activeSelf) return;
            about.SetActive(false);
            bool backToTitle = returnTo == (aboutFromTitle != null ? aboutFromTitle.gameObject : null);
            if (backToTitle) { title.SetActive(true); MenuOpen = true; }
            else MenuOpen = false;                                          // back on the ending card
            Select(backToTitle ? aboutFromTitle.gameObject : (template != null ? template.gameObject : returnTo));
        }

        static void Select(GameObject go)
        {
            if (EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            if (go != null) EventSystem.current.SetSelectedGameObject(go);
        }

        static bool CancelPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame)) || (g != null && g.buttonEast.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace);
#endif
        }
    }
}
