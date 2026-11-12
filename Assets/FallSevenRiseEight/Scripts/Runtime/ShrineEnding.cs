using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FallSevenRiseEight
{
    /// <summary>
    /// The shrine bell. Standing under it and pressing Interact (E / S / ↓ / Enter) plays the ending:
    /// movement locks, the bell swings and rings eight times, the daruma's second eye is painted with a burst of
    /// golden sparks, a floating dialogue box explains the win (falls, 七転び八起き, the lucky seven), then the ending card shows the fall count and a Restart button (Restart reloads the scene,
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
                if (InputReader.InteractPressed()) Restart();      // keyboard / gamepad restart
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

            if (visual != null) visual.CompleteSecondEye(faceBothEyes);
            var eye = player.transform.position + new Vector3(0.1f, 0.75f, 0f);
            if (eyeGlow != null)
            {
                eyeGlow.transform.position = eye;
                eyeGlow.Play();
            }
            if (goldenSparks) GoldenSparks.Burst(eye);
            yield return new WaitForSeconds(1.1f);

            int falls = GameState.Instance != null ? GameState.Instance.Falls : 0;
            if (showDialogue)
            {
                var talk = CompletionDialogue.Show(player.transform, speakerName, DialoguePages(falls));
                while (talk != null && !talk.Done) yield return null;
                yield return new WaitForSeconds(0.2f);
            }
            if (fallsText != null) fallsText.text = "Falls taken: " + falls;
            if (endingPanel != null) endingPanel.SetActive(true);
            if (restartButton != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
            finished = true;
        }

        /// <summary>What the daruma says at the shrine. {falls} is the run's fall count.</summary>
        static string[] DialoguePages(int falls)
        {
            string first = falls == 0
                ? "I made it to the shrine without falling once! I rang the bell and filled in my other eye. My wish came true!"
                : "Even though I fell " + falls + (falls == 1 ? " time" : " times") + ", I got back up every time. I made it to the shrine and filled in my other eye!";
            string meaning = "Nana korobi ya oki: fall seven times, rise eight. A daruma always stands back up. You paint one eye when you make a wish, and the other when it comes true.";
            string lucky = falls >= GameState.LuckyFalls
                ? "Seven is a lucky number. My seventh fall mended every broken path, so my eighth try was the lucky one!"
                : "Every fall mended the path that tripped me, and seven falls would have mended them all. Seven is lucky, so falling was never failing!";
            return new[] { first, meaning, lucky };
        }

        public void Restart()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }
    }
}
