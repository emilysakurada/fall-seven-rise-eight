using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FallSevenRiseEight
{
    /// <summary>
    /// The shrine bell. Standing under it and pressing Interact (E / S / ↓ / Enter) plays the ending:
    /// movement locks, the bell swings and rings eight times, the daruma speaks (page 1, from the fall count), its second
    /// eye gently fills in with a glow and golden sparks, it speaks again (page 2), then the ending card shows the fall count and a Restart button (Restart reloads the scene,
    /// which resets every obstacle, checkpoint and the fall counter).
    /// Works with any number of falls.
    /// </summary>
    public class ShrineEnding : MonoBehaviour
    {
        [Header("Bell")]
        [SerializeField] Transform bell;                  // pivot at the top of the rope
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip[] bellClips = new AudioClip[8];
        [SerializeField] float ringInterval = 0.6f;
        [SerializeField] float swingImpulse = 95f;        // deg/s added per ring
        [Header("Interaction area (world units)")]
        [SerializeField] float zoneMinX, zoneMaxX, zoneMinY, zoneMaxY;
        [Header("UI (children of the existing HUD canvas)")]
        [SerializeField] GameObject prompt;
        [SerializeField] GameObject endingPanel;
        [SerializeField] Text fallsText;
        [SerializeField] Button restartButton;
        [Header("Daruma")]
        [SerializeField] Sprite faceBothEyes;
        [SerializeField] GlowPulse eyeGlow;
        [Header("Completion celebration")]
        [SerializeField] bool goldenSparks = true;
        [SerializeField] bool showDialogue = true;
        [SerializeField] string speakerName = "Daruma";

        PlayerController player;
        DarumaVisual visual;
        bool started, finished;
        float angle, angularVelocity;

        public bool Finished => finished;
        public Button RestartButtonRef => restartButton;

        public void Configure(Transform bellPivot, AudioSource source, AudioClip[] clips, Rect zone,
                              GameObject promptUI, GameObject panel, Text falls, Button restart, Sprite bothEyes, GlowPulse glow)
        {
            bell = bellPivot; audioSource = source; bellClips = clips;
            zoneMinX = zone.xMin; zoneMaxX = zone.xMax; zoneMinY = zone.yMin; zoneMaxY = zone.yMax;
            prompt = promptUI; endingPanel = panel; fallsText = falls; restartButton = restart;
            faceBothEyes = bothEyes; eyeGlow = glow;
        }

        void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            visual = player != null ? player.GetComponentInChildren<DarumaVisual>() : null;
            if (prompt != null) prompt.SetActive(false);
            if (endingPanel != null) endingPanel.SetActive(false);
            if (restartButton != null) restartButton.onClick.AddListener(Restart);
        }

        void Update()
        {
            // damped swing of the bell rope
            float dt = Time.deltaTime;
            angularVelocity += (-55f * angle - 1.8f * angularVelocity) * dt;
            angle += angularVelocity * dt;
            if (bell != null) bell.localRotation = Quaternion.Euler(0f, 0f, angle);

            if (finished)
            {
                if (InputReader.InteractPressed() && !StoryFlow.MenuOpen && !OtherButtonSelected()) Restart();   // keyboard / gamepad restart
                return;
            }
            if (started || player == null) return;

            var p = player.transform.position;
            bool inZone = p.x >= zoneMinX && p.x <= zoneMaxX && p.y >= zoneMinY && p.y <= zoneMaxY && !player.ControlLocked;
            if (prompt != null && prompt.activeSelf != inZone) prompt.SetActive(inZone);
            if (inZone && InputReader.InteractPressed()) StartCoroutine(Sequence());
        }

        IEnumerator Sequence()
        {
            started = true;
            if (prompt != null) prompt.SetActive(false);
            player.SetControlLocked(true);
            yield return new WaitForSeconds(0.35f);

            for (int i = 0; i < 8; i++)
            {
                angularVelocity += (i % 2 == 0 ? 1f : -1f) * swingImpulse;
                var clip = bellClips != null && i < bellClips.Length ? bellClips[i] : null;
                if (clip != null && audioSource != null) audioSource.PlayOneShot(clip);
                yield return new WaitForSeconds(ringInterval);
            }
            yield return new WaitForSeconds(0.7f);

            int falls = GameState.Instance != null ? GameState.Instance.Falls : 0;

            // page 1 — celebrate the journey
            if (showDialogue)
            {
                var talk = DarumaDialogue.Show(player.transform, speakerName, EndingPageOne(falls));
                while (talk != null && !talk.Done) yield return null;
                yield return new WaitForSeconds(0.15f);
            }

            // the second eye fills in (gentle fade, glow and golden sparks)
            var eye = player.transform.position + new Vector3(0.1f, 0.75f, 0f);
            if (visual != null) StartCoroutine(visual.PaintSecondEye(faceBothEyes, EyePaintSeconds));
            yield return new WaitForSeconds(EyePaintSeconds * 0.55f);
            if (eyeGlow != null)
            {
                eyeGlow.transform.position = eye;
                eyeGlow.Play();
            }
            if (goldenSparks) GoldenSparks.Burst(eye);
            yield return new WaitForSeconds(EyePaintSeconds * 0.45f + 0.9f);

            // page 2 — reinforce the message
            if (showDialogue)
            {
                var talk = DarumaDialogue.Show(player.transform, speakerName, EndingPageTwo(falls));
                while (talk != null && !talk.Done) yield return null;
                yield return new WaitForSeconds(0.2f);
            }

            if (fallsText != null) fallsText.text = "Falls taken: " + falls;
            if (endingPanel != null) endingPanel.SetActive(true);
            if (restartButton != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
            finished = true;
        }

        const float EyePaintSeconds = 1.4f;

        /// <summary>Ending page 1, from the real fall count (0 / 1 / many).</summary>
        public static string EndingPageOne(int falls)
        {
            if (falls <= 0) return "I made it without falling! My wish came true, and now I can paint my other eye!";
            if (falls == 1) return "I fell 1 time, but I kept getting back up. I made it! My wish came true!";
            return "I fell " + falls + " times, but I kept getting back up. I made it! My wish came true!";
        }

        /// <summary>Ending page 2: seven or more falls means every path was mended.</summary>
        public static string EndingPageTwo(int falls)
        {
            return falls >= GameState.LuckyFalls
                ? "Seven falls, eight rises. Every broken path is whole again. I'm glad I kept going!"
                : "Every fall helped me find a new way forward. I'm glad I kept going!";
        }

        bool OtherButtonSelected()
        {
            var sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return sel != null && sel.GetComponent<Button>() != null && (restartButton == null || sel != restartButton.gameObject);
        }

        public void Restart()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }
    }
}
