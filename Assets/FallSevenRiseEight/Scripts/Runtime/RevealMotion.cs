using System.Collections;
using UnityEngine;

namespace FallSevenRiseEight
{
    public enum RevealMode { Rise, Grow, Topple }

    /// <summary>
    /// Plays a repair animation every time its GameObject becomes active (i.e. when the parent
    /// <see cref="RepairableObstacle"/> switches to its repaired state). The transform saved in the scene is the
    /// finished, walkable pose; the animation starts from an offset of it and settles exactly on it.
    ///   Rise   – starts <see cref="distance"/> lower and eases up (stones, steps, a path).
    ///   Grow   – starts at <see cref="startScaleX"/> of its width and widens (an expanding ledge).
    ///   Topple – starts rotated by <see cref="startAngle"/> degrees and falls over (a tree).
    /// Colliders in <see cref="enableWhenDone"/> stay off until the motion has finished.
    /// </summary>
    public class RevealMotion : MonoBehaviour
    {
        [SerializeField] RevealMode mode = RevealMode.Rise;
        [SerializeField] float distance = 3.5f;
        [SerializeField, Range(0.05f, 1f)] float startScaleX = 0.25f;
        [SerializeField] float startAngle = 90f;
        [SerializeField] float delay = 0f;
        [SerializeField] float duration = 0.6f;
        [SerializeField] Collider2D[] enableWhenDone;

        Vector3 finalPos, finalScale;
        Quaternion finalRot;
        bool initialised;

        public void Configure(RevealMode m, float amount, float delaySeconds, float durationSeconds, params Collider2D[] lateColliders)
        {
            mode = m; delay = delaySeconds; duration = durationSeconds; enableWhenDone = lateColliders;
            if (m == RevealMode.Rise) distance = amount;
            else if (m == RevealMode.Grow) startScaleX = amount;
            else startAngle = amount;
        }

        void Init()
        {
            if (initialised) return;
            finalPos = transform.localPosition;
            finalScale = transform.localScale;
            finalRot = transform.localRotation;
            initialised = true;
        }

        void OnEnable()
        {
            Init();
            StopAllCoroutines();
            StartCoroutine(Play());
        }

        IEnumerator Play()
        {
            SetLate(false);
            Apply(0f);
            if (delay > 0f) yield return new WaitForSeconds(delay);
            for (float t = 0f; t < duration; t += Time.fixedDeltaTime)
            {
                Apply(Ease(t / duration));
                yield return new WaitForFixedUpdate();
            }
            Apply(1f);                    // exact final pose, aligned with the terrain
            SetLate(true);
        }

        float Ease(float t)
        {
            if (mode == RevealMode.Topple)
            {
                // accelerate like a falling trunk, then a small bounce as it lands
                if (t < 0.8f) { float u = t / 0.8f; return u * u; }
                float b = (t - 0.8f) / 0.2f;
                return 1f + 0.035f * Mathf.Sin(b * Mathf.PI);
            }
            return 1f - Mathf.Pow(1f - t, 3f);   // ease-out: quick start, gentle settle
        }

        void Apply(float k)
        {
            switch (mode)
            {
                case RevealMode.Rise:
                    transform.localPosition = finalPos + Vector3.down * distance * (1f - k);
                    break;
                case RevealMode.Grow:
                    transform.localScale = new Vector3(finalScale.x * Mathf.LerpUnclamped(startScaleX, 1f, k), finalScale.y, finalScale.z);
                    break;
                case RevealMode.Topple:
                    transform.localRotation = finalRot * Quaternion.Euler(0f, 0f, startAngle * (1f - k));
                    break;
            }
        }

        void SetLate(bool on)
        {
            if (enableWhenDone == null) return;
            foreach (var c in enableWhenDone) if (c != null) c.enabled = on;
        }
    }
}
