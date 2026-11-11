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
        [SerializeField] Material goldenMaterial;                  // optional: lucky-attempt motes
        [SerializeField, Tooltip("Tiles per side when a weather texture is a sprite sheet (Weather_*.png are 2×2); 1 = single image")]
        int weatherTiles = 1;
        [SerializeField] float fadeSeconds = 1.0f;

        [Tooltip("On: the original background painting never changes (no sky swaps, no colour grading on it). Off: it follows the season.")]
        [SerializeField] bool keepOriginalBackground = true;

        [Header("Seasonal skies (optional): replace the far backdrop painting, same size and pivot")]
        [SerializeField] Sprite skySpring, skyRain, skyAutumn, skyWinter, skyGolden;

        [Header("Seasonal trees (optional): any sprite named Tree_Spring/Summer/Autumn/Winter switches with the season")]
        [SerializeField] Sprite treeSpring, treeSummer, treeAutumn, treeWinter;

        [Header("Colour grades (multiply each sprite's own colour)")]
        [SerializeField] Grade spring = new Grade { sky = new Color(1.00f, 0.97f, 0.99f), backdrop = new Color(1.00f, 0.95f, 0.98f), terrain = Color.white, trees = Color.white };
        [SerializeField] Grade rain   = new Grade { sky = new Color(0.72f, 0.80f, 0.86f), backdrop = new Color(0.70f, 0.77f, 0.86f), terrain = new Color(0.84f, 0.88f, 0.93f), trees = new Color(0.80f, 0.88f, 0.86f) };
        [SerializeField] Grade autumn = new Grade { sky = new Color(1.00f, 0.88f, 0.76f), backdrop = new Color(1.00f, 0.84f, 0.70f), terrain = new Color(1.00f, 0.93f, 0.84f), trees = new Color(1.00f, 0.66f, 0.40f) };
        [SerializeField] Grade winter = new Grade { sky = new Color(0.90f, 0.94f, 1.00f), backdrop = new Color(0.84f, 0.89f, 1.00f), terrain = new Color(0.88f, 0.92f, 1.00f), trees = new Color(0.78f, 0.86f, 0.95f) };
        [SerializeField] Grade lucky  = new Grade { sky = new Color(1.00f, 0.86f, 0.80f), backdrop = new Color(1.00f, 0.86f, 0.80f), terrain = new Color(1.00f, 0.95f, 0.88f), trees = new Color(1.00f, 0.92f, 0.92f) };

        enum Group { Backdrop, Terrain, Trees }
        struct Tinted { public SpriteRenderer sr; public Color original; public Group group; }

        readonly List<Tinted> tinted = new List<Tinted>();
        readonly List<SpriteRenderer> skies = new List<SpriteRenderer>();   // the far painting and its extension tiles
        readonly List<SpriteRenderer> seasonalTrees = new List<SpriteRenderer>();
        readonly List<(SpriteRenderer sr, float t)> fading = new List<(SpriteRenderer, float)>();
        bool HasSkies => skySpring != null || skyRain != null || skyAutumn != null || skyWinter != null || skyGolden != null;
        Camera cam;
        Color skyOriginal;
        Grade from, to;
        float blend = 1f;
        ParticleSystem petals, rainPS, leaves, snow, golden;

        public static Look ForFalls(int falls)
            => falls >= GameState.LuckyFalls ? Look.Lucky : (Look)(falls % 4);

        public void Configure(Material petal, Material rainMat, Material leaf, Material snowMat)
        {
            petalMaterial = petal; rainMaterial = rainMat; leafMaterial = leaf; snowMaterial = snowMat;
        }

        /// <summary>Sprites the seasonal trees switch between (same canvas and pivot, so nothing shifts).</summary>
        public void ConfigureTrees(Sprite spring, Sprite summer, Sprite autumn, Sprite winter)
        {
            treeSpring = spring; treeSummer = summer; treeAutumn = autumn; treeWinter = winter;
        }

        /// <summary>Used by the installer once the generated art is approved and installed.</summary>
        public void ConfigureArt(Material goldenMat, int tiles, Sprite spring, Sprite rainSky, Sprite autumn, Sprite winter, Sprite goldenSky)
        {
            goldenMaterial = goldenMat; weatherTiles = Mathf.Max(1, tiles);
            skySpring = spring; skyRain = rainSky; skyAutumn = autumn; skyWinter = winter; skyGolden = goldenSky;
        }

        void Start()
        {
            cam = Camera.main;
            if (cam != null) skyOriginal = cam.backgroundColor;
            CollectSprites();

            bool painted = weatherTiles > 1;                       // painted sheets carry their own colours
            Color w1 = Color.white, w2 = new Color(1f, 1f, 1f, 0.85f);
            petals = MakeWeather("Weather_Petals", petalMaterial, rate: 9f, life: 9f, speed: 1.1f, size: painted ? 0.24f : 0.16f, sway: 0.6f, spin: true,
                                 colA: painted ? w1 : new Color(1f, 0.84f, 0.90f, 0.95f), colB: painted ? w2 : new Color(0.95f, 0.66f, 0.80f, 0.9f));
            rainPS = MakeWeather("Weather_Rain", rainMaterial, rate: 140f, life: 1.1f, speed: 17f, size: painted ? 0.6f : 0.5f, sway: 0f, spin: false,
                                 colA: new Color(0.85f, 0.90f, 1f, 0.45f), colB: new Color(0.75f, 0.82f, 0.95f, 0.30f), stretch: !painted);
            leaves = MakeWeather("Weather_Leaves", leafMaterial, rate: 7f, life: 9f, speed: 1.4f, size: painted ? 0.32f : 0.22f, sway: 0.9f, spin: true,
                                 colA: painted ? w1 : new Color(0.95f, 0.45f, 0.20f, 1f), colB: painted ? w2 : new Color(0.98f, 0.76f, 0.30f, 1f));
            snow = MakeWeather("Weather_Snow", snowMaterial, rate: 26f, life: 10f, speed: 0.9f, size: painted ? 0.18f : 0.12f, sway: 0.5f, spin: painted,
                               colA: new Color(1f, 1f, 1f, 0.95f), colB: new Color(0.88f, 0.93f, 1f, 0.8f));
            golden = MakeWeather("Weather_Golden", goldenMaterial, rate: 6f, life: 9f, speed: 0.5f, size: 0.26f, sway: 0.8f, spin: true,
                                 colA: new Color(1f, 1f, 1f, 0.9f), colB: new Color(1f, 0.95f, 0.85f, 0.6f));

            var look = GameState.Instance != null ? ForFalls(GameState.Instance.Falls) : Look.Spring;
            to = from = GradeFor(look); blend = 1f; ApplyGrade(to);
            SetSky(look, crossfade: false);
            SetTrees(look, crossfade: false);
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
            SetSky(look, crossfade: true);
            SetTrees(look, crossfade: true);
            SetWeather(look);
        }

        void Update()
        {
            if (blend < 1f)
            {
                blend = Mathf.Min(1f, blend + Time.deltaTime / Mathf.Max(0.05f, fadeSeconds));
                ApplyGrade(Current());
            }
            for (int i = fading.Count - 1; i >= 0; i--)        // old sky paintings fade out over the new one
            {
                var (sr, t) = fading[i];
                t += Time.deltaTime / Mathf.Max(0.05f, fadeSeconds);
                if (sr == null || t >= 1f) { if (sr != null) Destroy(sr.gameObject); fading.RemoveAt(i); continue; }
                var c = sr.color; c.a = 1f - Mathf.SmoothStep(0f, 1f, t); sr.color = c;
                fading[i] = (sr, t);
            }
        }

        void LateUpdate() => PositionEmitters();

        void PositionEmitters()
        {
            if (cam == null) return;
            // emitters ride along just above the top of the view; particles fall in world space
            var p = cam.transform.position;
            var top = new Vector3(p.x, p.y + cam.orthographicSize + 0.8f, 0f);
            foreach (var ps in new[] { petals, rainPS, leaves, snow, golden }) if (ps != null) ps.transform.position = top;
        }

        // ------------------------------------------------------------------ seasonal skies
        Sprite SkyFor(Look l) => l switch { Look.Rain => skyRain, Look.Autumn => skyAutumn, Look.Winter => skyWinter, Look.Lucky => skyGolden != null ? skyGolden : skySpring, _ => skySpring };

        void SetSky(Look look, bool crossfade)
        {
            if (keepOriginalBackground) return;
            var sky = SkyFor(look);
            if (sky == null) return;
            foreach (var sr in skies) Swap(sr, sky, crossfade);
        }

        bool HasTrees => treeSpring != null || treeSummer != null || treeAutumn != null || treeWinter != null;

        Sprite TreeFor(Look l)
        {
            var s = l switch { Look.Rain => treeSummer, Look.Autumn => treeAutumn, Look.Winter => treeWinter, _ => treeSpring };   // rain = lush summer leaves
            if (s != null) return s;
            return treeSpring != null ? treeSpring : treeSummer != null ? treeSummer : treeAutumn != null ? treeAutumn : treeWinter;
        }

        void SetTrees(Look look, bool crossfade)
        {
            if (!HasTrees) return;
            var tree = TreeFor(look);
            foreach (var sr in seasonalTrees) Swap(sr, tree, crossfade);
        }

        /// <summary>Changes a renderer's sprite; with crossfade the old sprite fades out on a temporary copy on top.</summary>
        void Swap(SpriteRenderer sr, Sprite to, bool crossfade)
        {
            if (sr == null || to == null || sr.sprite == to) return;
            if (crossfade && sr.sprite != null && sr.enabled)
            {
                var ghost = new GameObject("SeasonFadeOut");
                ghost.transform.SetParent(sr.transform, false);
                var g = ghost.AddComponent<SpriteRenderer>();
                g.sprite = sr.sprite; g.flipX = sr.flipX; g.flipY = sr.flipY; g.color = sr.color;   // extension tiles are mirrored
                g.sortingLayerID = sr.sortingLayerID; g.sortingOrder = sr.sortingOrder + 1;
                fading.Add((g, 0f));
            }
            sr.sprite = to;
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
                if (sr.sprite != null && IsSeasonalTreeSprite(sr.sprite.name)) { seasonalTrees.Add(sr); continue; }   // switches sprite, no tint
                bool bark = sr.sprite != null && (sr.sprite.name == "Tree_Trunk" || sr.sprite.name == "Tree_Log");   // bare wood: graded like terrain, not like leaves
                var group = sr.sortingOrder <= -20 ? Group.Backdrop : IsTree(sr.transform) && !bark ? Group.Trees : Group.Terrain;
                tinted.Add(new Tinted { sr = sr, original = sr.color, group = group });
                if (sr.GetComponent<ParallaxLayer>() != null && sr.sortingOrder <= -25) skies.Add(sr);   // BG_Far and its extensions
            }
        }

        static bool IsSeasonalTreeSprite(string n) => n == "Tree_Spring" || n == "Tree_Summer" || n == "Tree_Autumn" || n == "Tree_Winter";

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
            if (cam != null) cam.backgroundColor = keepOriginalBackground ? skyOriginal : Mul(skyOriginal, g.sky);
            foreach (var t in tinted)
            {
                if (t.sr == null) continue;
                var tint = t.group == Group.Backdrop ? (keepOriginalBackground || HasSkies ? Color.white : g.backdrop)   // painted skies already carry the season
                         : t.group == Group.Trees ? g.trees : g.terrain;
                t.sr.color = Mul(t.original, tint);
            }
        }

        static Color Mul(Color c, Color tint) => new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);

        // ------------------------------------------------------------------ weather
        void SetWeather(Look look)
        {
            Toggle(petals, look == Look.Spring || look == Look.Lucky);
            Toggle(golden, look == Look.Lucky);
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

            if (weatherTiles > 1)                                  // 2×2 painted sheet: each particle shows one of four variants
            {
                var sheet = ps.textureSheetAnimation;
                sheet.enabled = true;
                sheet.mode = ParticleSystemAnimationMode.Grid;
                sheet.numTilesX = weatherTiles; sheet.numTilesY = weatherTiles;
                sheet.animation = ParticleSystemAnimationType.WholeSheet;
                sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, weatherTiles * weatherTiles - 0.01f);
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.sortingOrder = 20;                                   // in front of the level and the daruma, behind foreground branches (30)
            r.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }
    }
}
