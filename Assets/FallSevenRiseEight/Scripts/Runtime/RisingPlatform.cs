using System.Collections;
using UnityEngine;

namespace FallSevenRiseEight
{
    /// <summary>
    /// Put on the moving part of a repaired state. Each time it becomes active (i.e. when its
    /// <see cref="RepairableObstacle"/> is repaired) it starts <see cref="riseDistance"/> below its
    /// placed position and rises into place with an ease-out, carrying its colliders on a kinematic body.
    /// The position saved in the scene is the finished, walkable position.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class RisingPlatform : MonoBehaviour
    {
        [SerializeField] float riseDistance = 3.6f;
        [SerializeField] float duration = 0.6f;    // finishes before the daruma has respawned and walked back

        Rigidbody2D rb;
        Vector2 target;
        bool initialised;

        void Init()
        {
            if (initialised) return;
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            target = transform.position;               // the placed (risen) position
            initialised = true;
        }

        void OnEnable()
        {
            Init();
            StopAllCoroutines();
            StartCoroutine(Rise());
        }

        IEnumerator Rise()
        {
            var start = target + Vector2.down * riseDistance;
            transform.position = start;
            rb.position = start;
            for (float t = 0f; t < duration; t += Time.fixedDeltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / duration, 3f);   // ease-out cubic: fast start, gentle settle
                rb.MovePosition(Vector2.LerpUnclamped(start, target, k));
                yield return new WaitForFixedUpdate();
            }
            rb.MovePosition(target);
            yield return new WaitForFixedUpdate();
            transform.position = target;                // exact final alignment with the terrain
            rb.position = target;
        }
    }
}
