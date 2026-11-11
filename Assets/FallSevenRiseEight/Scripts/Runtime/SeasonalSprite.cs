using UnityEngine;

namespace FallSevenRiseEight
{
    public enum Season { Spring, Summer, Autumn, Winter }

    /// <summary>
    /// Visual only. Shows one sprite per season on a SpriteRenderer; a season left empty hides the renderer
    /// (e.g. fallen leaves only in autumn). The seasonal tree sprites share one canvas and pivot, so swapping never shifts them.
    ///
    /// Fixed mode (default) always shows <see cref="fixedSeason"/>.
    /// Follow-falls mode matches the concept art's "the world shifts with each attempt":
    ///   falls 0 → spring, 1 → summer, 2 → autumn, 3 → winter, then repeating, and from the 7th fall (the lucky 8th attempt) → spring.
    /// </summary>
    public class SeasonalSprite : MonoBehaviour
    {
        [SerializeField] SpriteRenderer target;
        [SerializeField] Sprite spring, summer, autumn, winter;
        [SerializeField] bool followFalls;
        [SerializeField] Season fixedSeason = Season.Spring;

        public void Configure(SpriteRenderer renderer, Sprite sp, Sprite su, Sprite au, Sprite wi, bool follow, Season fixedS)
        {
            target = renderer; spring = sp; summer = su; autumn = au; winter = wi; followFalls = follow; fixedSeason = fixedS;
            Apply(fixedSeason);
        }

        public static Season ForFalls(int falls) => falls >= GameState.LuckyFalls ? Season.Spring : (Season)(falls % 4);

        void Start()
        {
            if (followFalls && GameState.Instance != null)
            {
                GameState.Instance.FallsChanged += OnFallsChanged;
                Apply(ForFalls(GameState.Instance.Falls));
            }
            else Apply(fixedSeason);
        }

        void OnDestroy()
        {
            if (followFalls && GameState.Instance != null) GameState.Instance.FallsChanged -= OnFallsChanged;
        }

        void OnFallsChanged(int falls) => Apply(ForFalls(falls));

        void Apply(Season s)
        {
            if (target == null) return;
            var sprite = s switch { Season.Summer => summer, Season.Autumn => autumn, Season.Winter => winter, _ => spring };
            target.enabled = sprite != null;
            if (sprite != null) target.sprite = sprite;
        }
    }
}
