using System.Collections.Generic;
using UnityEngine;

namespace FallSevenRiseEight
{
    /// <summary>
    /// Visual only: the world shifts with each attempt, as on the concept board.
    ///   falls 0 → spring (petals) · 1 → rain · 2 → autumn (leaves) · 3 → winter (snow) · then repeating,
    ///   and from the 7th fall (the lucky 8th attempt) → a warm golden spring with petals.
    /// The fall count changes while the daruma is tumbling, so the new season is in place when it respawns.
    /// It colour-grades the existing sky, backdrop, terrain and trees (multiplying their own colours, crossfading
    /// over <see cref="fadeSeconds"/>) and runs one camera-following weather particle system per season.
    /// The daruma, glows, wind streaks and sprites that have their own <see cref="SeasonalSprite"/> are never touched.
    /// Restart reloads the scene, so it starts in spring again.
    /// </summary>
    public class SeasonAtmosphere : MonoBehaviour
    {
        public enum Look { Spring, Rain, Autumn, Winter, Lucky }

        [System.Serializable]
        public struct Grade
        {
            public Color sky;          // camera background
            public Color backdrop;     // far painting + haze
            public Color terrain;      // stone, platforms, props
            public Color trees;        // tree placeholders
        }

        [Header("Particle materials (created by the installer)")]
        [SerializeField] Material petalMaterial, rainMaterial, leafMaterial, snowMaterial;
        [SerializeField] float fadeSeconds = 1.0f;

        [Header("Colour grades (multiply each sprite's own colour)")]
        [SerializeField] Grade spring = new Grade { sky = new Color(1.00f, 0.97f, 0.99f), backdrop = new Color(1.00f, 0.95f, 0.98f), terrain = Color.white, trees = Color.white };
        [SerializeField] Grade rain   = new Grade { sky = new Color(0.72f, 0.80f, 0.86f), backdrop = new Color(0.70f, 0.77f, 0.86f), terrain = new Color(0.84f, 0.88f, 0.93f), trees = new Color(0.80f, 0.88f, 0.86f) };
        [SerializeField] Grade autumn = new Grade { sky = new Color(1.00f, 0.88f, 0.76f), backdrop = new Color(1.00f, 0.84f, 0.70f), terrain = new Color(1.00f, 0.93f, 0.84f), trees = new Color(1.00f, 0.66f, 0.40f) };
        [SerializeField] Grade winter = new Grade { sky = new Color(0.90f, 0.94f, 1.00f), backdrop = new Color(0.84f, 0.89f, 1.00f), terrain = new Color(0.88f, 0.92f, 1.00f), trees = new Color(0.78f, 0.86f, 0.95f) };
        [SerializeField] Grade lucky  = new Grade { sky = new Color(1.00f, 0.86f, 0.80f), backdrop = new Color(1.00f, 0.86f, 0.80f), terrain = new Color(1.00f, 0.95f, 0.88f), trees = new Color(1.00f, 0.92f, 0.92f) };

        enum Group { Backdrop, Terrain, Trees }
        struct Tinted { public SpriteRenderer sr; public Color original; public Group group; }

        readonly List<Tinted> tinted = new List<Tinted>();
        Camera cam;
        Color skyOriginal;
        Grade from, to;
        float blend = 1f;
        ParticleSystem petals, rainPS, leaves, snow;

        public static Look ForFalls(int falls)
            => falls >= GameState.LuckyFalls ? Look.Lucky : (Look)(falls % 4);

        public void Configure(Material petal, Material rainMat, Material leaf, Material snowMat)
        {
            petalMaterial = petal; rainMaterial = rainMat; leafMaterial = leaf; snowMaterial = snowMat;
        }

        void Start()
        {
            cam = Camera.main;
            if (cam != null) skyOriginal = cam.backgroundColor;
            CollectSprites();

            petals = MakeWeather("Weather_Petals", petalMaterial, rate: 9f, life: 9f, speed: 1.1f, size: 0.16f, sway: 0.6f, spin: true,
                                 colA: new Color(1f, 0.84f, 0.90f, 0.95f), colB: new Color(0.95f, 0.66f, 0.80f, 0.9f));
            rainPS = MakeWeather("Weather_Rain", rainMaterial, rate: 140f, life: 1.1f, speed: 17f, size: 0.5f, sway: 0f, spin: false,
                                 colA: new Color(0.85f, 0.90f, 1f, 0.45f), colB: new Color(0.75f, 0.82f, 0.95f, 0.30f), stretch: true);
            leaves = MakeWeather("Weather_Leaves", leafMaterial, rate: 7f, life: 9f, speed: 1.4f, size: 0.22f, sway: 0.9f, spin: true,
                                 colA: new Color(0.95f, 0.45f, 0.20f, 1f), colB: new Color(0.98f, 0.76f, 0.30f, 1f));
            snow = MakeWeather("Weather_Snow", snowMaterial, rate: 26f, life: 10f, speed: 0.9f, size: 0.12f, sway: 0.5f, spin: false,
                               colA: new Color(1f, 1f, 1f, 0.95f), colB: new Color(0.88f, 0.93f, 1f, 0.8f));

            var look = GameState.Instance != null ? ForFalls(GameState.Instance.Falls) : Look.Spring;
            to = from = GradeFor(look); blend = 1f; ApplyGrade(to);
            PositionEmitters();                                    // before the first Play, so pre-warming fills the camera's sky
            SetWeather(look);
            if (GameState.Instance != null) GameState.Instance.FallsChanged += OnFallsChanged;
        }

        void OnDestroy()
        {
            if (GameState.Instance != null) GameState.Instance.FallsChanged -= OnFallsChanged;
        }

        void OnFallsChanged(int falls)
        {
            var look = ForFalls(falls);
            from = Current(); to = GradeFor(look); blend = 0f;
            SetWeather(look);
        }

        void Update()
        {
            if (blend < 1f)
            {
                blend = Mathf.Min(1f, blend + Time.deltaTime / Mathf.Max(0.05f, fadeSeconds));
                ApplyGrade(Current());
            }
        }

        void LateUpdate() => PositionEmitters();

        void PositionEmitters()
        {
            if (cam == null) return;
            // emitters ride along just above the top of the view; particles fall in world space
            var p = cam.transform.position;
            var top = new Vector3(p.x, p.y + cam.orthographicSize + 0.8f, 0f);
            foreach (var ps in new[] { petals, rainPS, leaves, snow }) if (ps != null) ps.transform.position = top;
        }

        // ------------------------------------------------------------------ colour grading
        void CollectSprites()
        {
            var player = FindFirstObjectByType<PlayerController>();
            foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (sr.sortingOrder >= 15) continue;                                         // FX above the player
                if (player != null && sr.transform.IsChildOf(player.transform)) continue;   // the daruma
                if (sr.GetComponent<GlowPulse>() != null) continue;                           // animated glows
                if (sr.GetComponentInParent<WindPassage>(true) != null) continue;           // wind streaks
                if (sr.GetComponent<SeasonalSprite>() != null) continue;                      // real seasonal art
                var group = sr.sortingOrder <= -20 ? Group.Backdrop : IsTree(sr.transform) ? Group.Trees : Group.Terrain;
                tinted.Add(new Tinted { sr = sr, original = sr.color, group = group });
            }
        }

        static bool IsTree(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith("Tree_") || t.name.StartsWith("BackTree_")) return true;
            return false;
        }

        Grade GradeFor(Look l) => l switch { Look.Rain => rain, Look.Autumn => autumn, Look.Winter => winter, Look.Lucky => lucky, _ => spring };

        Grade Current()
        {
            float k = Mathf.SmoothStep(0f, 1f, blend);
            return new Grade
            {
                sky = Color.Lerp(from.sky, to.sky, k), backdrop = Color.Lerp(from.backdrop, to.backdrop, k),
                terrain = Color.Lerp(from.terrain, to.terrain, k), trees = Color.Lerp(from.trees, to.trees, k),
            };
        }

        void ApplyGrade(Grade g)
        {
            if (cam != null) cam.backgroundColor = Mul(skyOriginal, g.sky);
            foreach (var t in tinted)
            {
                if (t.sr == null) continue;
                var tint = t.group == Group.Backdrop ? g.backdrop : t.group == Group.Trees ? g.trees : g.terrain;
                t.sr.color = Mul(t.original, tint);
            }
        }

        static Color Mul(Color c, Color tint) => new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);

        // ------------------------------------------------------------------ weather
        void SetWeather(Look look)
        {
            Toggle(petals, look == Look.Spring || look == Look.Lucky);
            Toggle(rainPS, look == Look.Rain);
            Toggle(leaves, look == Look.Autumn);
            Toggle(snow, look == Look.Winter);
        }

        static void Toggle(ParticleSystem ps, bool on)
        {
            if (ps == null) return;
            if (on && !ps.isPlaying) ps.Play();
            else if (!on && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);   // existing particles drift away
        }

        ParticleSystem MakeWeather(string name, Material mat, float rate, float life, float speed, float size, float sway, bool spin,
                                   Color colA, Color colB, bool stretch = false)
        {
            if (mat == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;                                   // the sky is already full when a season starts
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = life;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.8f, speed * 1.2f);
            if (stretch)                                           // rain: tall thin drops (texture is a vertical streak)
            {
                main.startSize3D = true;
                main.startSizeX = new ParticleSystem.MinMaxCurve(size * 0.10f, size * 0.14f);
                main.startSizeY = new ParticleSystem.MinMaxCurve(size * 1.0f, size * 1.4f);
                main.startSizeZ = new ParticleSystem.MinMaxCurve(1f);
            }
            else main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.3f);
            main.startColor = new ParticleSystem.MinMaxGradient(colA, colB);
            main.startRotation = spin ? new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f) : new ParticleSystem.MinMaxCurve(0f);
            main.maxParticles = Mathf.CeilToInt(rate * life * 1.3f);

            var emission = ps.emission; emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 0.4f, 0.1f);            // wider than the 19.2-unit view, so walking never outruns it
            shape.rotation = new Vector3(90f, 0f, 0f);             // emit straight down (−Y)

            var vel = ps.velocityOverLifetime;                     // a light breeze to the left, like the wind passage
            vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(stretch ? -1.5f : -0.6f, stretch ? -1.0f : 0.2f);
            vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);   // all axes must share one curve mode

            if (sway > 0f)
            {
                var noise = ps.noise; noise.enabled = true; noise.strength = sway; noise.frequency = 0.35f; noise.scrollSpeed = 0.2f;
            }
            if (spin)
            {
                var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            }
            var fade = ps.colorOverLifetime; fade.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
            fade.color = grad;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.sortingOrder = 20;                                   // in front of the level and the daruma, behind foreground branches (30)
            r.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }
    }
}
