using UnityEngine;

namespace FallSevenRiseEight
{
    /// <summary>
    /// A one-off burst of golden sparks (built in code, nothing to set up): a fast ring of sparks that arc out
    /// and fall with a little gravity, plus slow glitter that drifts upward for a moment. Destroys itself.
    /// </summary>
    public static class GoldenSparks
    {
        const int SortingOrder = 40;   // above the daruma (10) and the foreground (30)
        static Material material;

        public static void Burst(Vector3 position)
        {
            var root = new GameObject("GoldenSparks");
            root.transform.position = position;

            var gold = new Gradient();
            gold.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.98f, 0.86f), 0f), new GradientColorKey(new Color(1f, 0.84f, 0.38f), 0.35f), new GradientColorKey(new Color(0.96f, 0.6f, 0.18f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });

            // 1) the burst
            var burst = Make(root.transform, "Burst", gold);
            var main = burst.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.2f);
            main.gravityModifier = 0.55f;
            main.maxParticles = 120;
            var em = burst.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 70), new ParticleSystem.Burst(0.12f, 30) });
            var shape = burst.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.15f;
            var drag = burst.limitVelocityOverLifetime;
            drag.enabled = true; drag.drag = 2.2f;
            var size = burst.sizeOverLifetime;
            size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f));

            // 2) glitter drifting up
            var glitter = Make(root.transform, "Glitter", gold);
            var gm = glitter.main;
            gm.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            gm.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.9f);
            gm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            gm.gravityModifier = -0.08f;
            gm.duration = 1.4f;
            gm.maxParticles = 80;
            var ge = glitter.emission;
            ge.rateOverTime = 34f;
            var gs = glitter.shape;
            gs.shapeType = ParticleSystemShapeType.Circle;
            gs.radius = 1.1f;
            var twinkle = glitter.sizeOverLifetime;
            twinkle.enabled = true;
            twinkle.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.3f, 0.45f), new Keyframe(0.5f, 1f), new Keyframe(0.7f, 0.4f), new Keyframe(1f, 0f)));

            burst.Play();
            glitter.Play();
            Object.Destroy(root, 4f);
        }

        static ParticleSystem Make(Transform parent, string name, Gradient colour)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(colour);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = SparkMaterial();
            r.sortingOrder = SortingOrder;
            return ps;
        }

        /// <summary>A soft four-point star, drawn once in code.</summary>
        static Material SparkMaterial()
        {
            if (material != null) return material;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "spark" };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    float core = Mathf.Clamp01(1f - d / 0.45f);
                    float rays = Mathf.Clamp01(1f - Mathf.Abs(u) / 0.09f) * Mathf.Clamp01(1f - Mathf.Abs(v)) + Mathf.Clamp01(1f - Mathf.Abs(v) / 0.09f) * Mathf.Clamp01(1f - Mathf.Abs(u));
                    float a = Mathf.Clamp01(core * core + rays * 0.9f);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            tex.SetPixels(px);
            tex.Apply();

            Shader shader = null;
            var art = Resources.Load<SeasonArtSet>(SeasonArtSet.ResourcePath);   // holds a shader reference so builds include it
            if (art != null) shader = art.particleShader;
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            material = new Material(shader) { mainTexture = tex, name = "GoldenSparks" };
            return material;
        }
    }
}
