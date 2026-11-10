using System.Collections;
using UnityEngine;

namespace FallSevenRiseEight
{
    /// <summary>One gold glow pulse: scale 0.8 → 1.3 while fading in and out over 0.6 s.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class GlowPulse : MonoBehaviour
    {
        [SerializeField] float duration = 0.6f;
        [SerializeField] float baseScale = 1f;

        SpriteRenderer sr;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            SetAlpha(0f);
        }

        public void Play()
        {
            StopAllCoroutines();
            StartCoroutine(Pulse());
        }

        IEnumerator Pulse()
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                transform.localScale = Vector3.one * baseScale * Mathf.Lerp(0.8f, 1.3f, k);
                SetAlpha(Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            SetAlpha(0f);
        }

        void SetAlpha(float a)
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            var c = sr.color; c.a = a; sr.color = c;
        }
    }
}
