using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FallSevenRiseEight
{
    /// <summary>
    /// The shrine bell. Standing under it and pressing Interact (E / S / ↓ / Enter) plays the ending:
    /// movement locks, the bell swings and rings eight times, the daruma's second eye is painted,
    /// then the ending card shows the fall count and a Restart button (Restart reloads the scene,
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
            if (eyeGlow != null)
            {
                eyeGlow.transform.position = player.transform.position + new Vector3(0.1f, 0.75f, 0f);
                eyeGlow.Play();
            }
            yield return new WaitForSeconds(1.5f);

            int falls = GameState.Instance != null ? GameState.Instance.Falls : 0;
            if (fallsText != null) fallsText.text = "Falls taken: " + falls;
            if (endingPanel != null) endingPanel.SetActive(true);
            if (restartButton != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
            finished = true;
        }

        public void Restart()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }
    }
}
