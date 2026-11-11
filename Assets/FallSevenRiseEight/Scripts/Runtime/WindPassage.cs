using UnityEngine;

namespace FallSevenRiseEight
{
    /// <summary>
    /// Section 05. A steady, readable gust cycle — calm → warning → gust → calm — that pushes the daruma back
    /// (to the left) while it is in the air inside the passage. It never pushes a daruma that is standing on
    /// ground, so it can only shorten jumps, never slide anyone off a platform.
    /// Once the passage's obstacle is repaired the wind drops to <see cref="repairedFactor"/> of its strength.
    /// The streak sprites are a placeholder wind visual.
    /// </summary>
    public class WindPassage : MonoBehaviour
    {
        [SerializeField] RepairableObstacle obstacle;
        [Header("Area (world units)")]
        [SerializeField] float minX, maxX, minY, maxY;
        [Header("Gusts")]
        [SerializeField] float gustSpeed = 3.5f;        // units/s of push-back while airborne
        [SerializeField] float repairedFactor = 0.2f;
        [SerializeField] float calmTime = 2.4f, warnTime = 0.7f, gustTime = 1.3f, rampTime = 0.15f;
        [Header("Placeholder visual")]
        [SerializeField] SpriteRenderer[] streaks;
        [SerializeField] float streakSpeed = 9f;

        PlayerController player;
        bool applied;
        float[] streakOffsets;

        public void Configure(RepairableObstacle o, Rect area, SpriteRenderer[] streakRenderers)
        {
            obstacle = o; minX = area.xMin; maxX = area.xMax; minY = area.yMin; maxY = area.yMax; streaks = streakRenderers;
        }

        float Cycle => calmTime + warnTime + gustTime;
        float Strength => obstacle != null && obstacle.IsRepaired ? repairedFactor : 1f;

        /// <summary>0 = calm, 1 = full gust.</summary>
        public float GustLevel
        {
            get
            {
                float p = Time.timeSinceLevelLoad % Cycle - (calmTime + warnTime);
                if (p < 0f) return 0f;
                return Mathf.Clamp01(Mathf.Min(p, gustTime - p) / rampTime);
            }
        }

        /// <summary>0..1 during the warning before a gust.</summary>
        public float WarnLevel
        {
            get
            {
                float p = Time.timeSinceLevelLoad % Cycle - calmTime;
                return p >= 0f && p < warnTime ? p / warnTime : 0f;
            }
        }

        void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            if (streaks != null)
            {
                streakOffsets = new float[streaks.Length];
                for (int i = 0; i < streaks.Length; i++) streakOffsets[i] = Random.value * (maxX - minX);
            }
        }

        void FixedUpdate()
        {
            if (player == null) return;
            var p = player.transform.position;
            bool inside = p.x >= minX && p.x <= maxX && p.y >= minY && p.y <= maxY;
            if (inside) { player.AirWind = -gustSpeed * GustLevel * Strength; applied = true; }
            else if (applied) { player.AirWind = 0f; applied = false; }
        }

        void OnDisable()
        {
            if (player != null && applied) player.AirWind = 0f;
            applied = false;
        }

        void Update()
        {
            if (streaks == null) return;
            float level = Mathf.Max(GustLevel, WarnLevel * 0.35f) * Strength;
            float width = maxX - minX;
            for (int i = 0; i < streaks.Length; i++)
            {
                var s = streaks[i]; if (s == null) continue;
                streakOffsets[i] = (streakOffsets[i] + streakSpeed * (0.6f + 0.4f * level) * Time.deltaTime) % width;
                var pos = s.transform.position;
                pos.x = maxX - streakOffsets[i];
                s.transform.position = pos;
                var c = s.color; c.a = level * 0.75f; s.color = c;
            }
        }
    }
}
