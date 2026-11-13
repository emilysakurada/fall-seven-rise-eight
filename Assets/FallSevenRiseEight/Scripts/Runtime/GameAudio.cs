using UnityEngine;

namespace FallSevenRiseEight
{
    /// <summary>
    /// Background music and the daruma's sound effects.
    ///   Music   – loops for the whole run, fades in at the start, ducks while the shrine ending plays (bell stays clear).
    ///   Jump    – a random clip from <see cref="jumpClips"/> (never the same twice in a row), slight pitch variation.
    ///   Fall    – a random clip from <see cref="fallClips"/> when the daruma starts tumbling.
    ///   Respawn – <see cref="respawnClip"/> when the daruma reappears at its checkpoint.
    /// Listens to PlayerController's Jumped / Fell / Respawned events; it changes nothing about gameplay.
    /// Restart reloads the scene, which restarts the music.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        [Header("Music")]
        [SerializeField] AudioClip music;
        [SerializeField, Range(0f, 1f)] float musicVolume = 0.35f;
        [SerializeField] float musicFadeSeconds = 1.5f;
        [SerializeField, Range(0f, 1f)] float duckDuringEnding = 0.3f;    // fraction of musicVolume while the bell rings

        [Header("Effects")]
        [SerializeField] AudioClip[] jumpClips;
        [SerializeField] AudioClip[] fallClips;
        [SerializeField] AudioClip respawnClip;
        [SerializeField, Range(0f, 1f)] float jumpVolume = 0.45f;
        [SerializeField, Range(0f, 1f)] float fallVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] float respawnVolume = 0.65f;
        [SerializeField, Range(0f, 0.2f)] float jumpPitchJitter = 0.05f;

        AudioSource musicSource, jumpSource, sfxSource;
        PlayerController player;
        int lastJump = -1, lastFall = -1;

        public void Configure(AudioClip musicClip, AudioClip[] jumps, AudioClip[] falls, AudioClip respawn)
        {
            music = musicClip; jumpClips = jumps; fallClips = falls; respawnClip = respawn;
        }

        void Awake()
        {
            musicSource = NewSource(loop: true);
            jumpSource = NewSource(loop: false);     // its own source, so pitch variation never bends the other effects
            sfxSource = NewSource(loop: false);
        }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f;
            return s;
        }

        void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                player.Jumped += OnJumped;
                player.Fell += OnFell;
                player.Respawned += OnRespawned;
            }
            if (music != null)
            {
                musicSource.clip = music;
                musicSource.volume = 0f;
                musicSource.Play();
            }
        }

        void OnDestroy()
        {
            if (player == null) return;
            player.Jumped -= OnJumped;
            player.Fell -= OnFell;
            player.Respawned -= OnRespawned;
        }

        void Update()
        {
            if (music == null) return;
            bool ending = player != null && player.ControlLocked && !StoryFlow.IntroPlaying;   // the shrine ending locks the daruma (the title / opening do too, but keep the music up)
            float target = musicVolume * (ending ? duckDuringEnding : 1f);
            float rate = musicVolume / Mathf.Max(0.05f, musicFadeSeconds);
            musicSource.volume = Mathf.MoveTowards(musicSource.volume, target, rate * Time.unscaledDeltaTime);
        }

        void OnJumped()
        {
            var clip = Pick(jumpClips, ref lastJump);
            if (clip == null) return;
            jumpSource.pitch = 1f + Random.Range(-jumpPitchJitter, jumpPitchJitter);
            jumpSource.PlayOneShot(clip, jumpVolume);
        }

        void OnFell()
        {
            var clip = Pick(fallClips, ref lastFall);
            if (clip != null) sfxSource.PlayOneShot(clip, fallVolume);
        }

        void OnRespawned()
        {
            if (respawnClip != null) sfxSource.PlayOneShot(respawnClip, respawnVolume);
        }

        static AudioClip Pick(AudioClip[] clips, ref int last)
        {
            if (clips == null || clips.Length == 0) return null;
            int i = Random.Range(0, clips.Length);
            if (clips.Length > 1 && i == last) i = (i + 1) % clips.Length;
            last = i;
            return clips[i];
        }
    }
}
