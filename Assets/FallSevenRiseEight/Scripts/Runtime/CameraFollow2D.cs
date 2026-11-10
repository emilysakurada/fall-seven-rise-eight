using UnityEngine;

namespace FallSevenRiseEight
{
    /// <summary>
    /// Smooth side-scrolling follow. The camera never drops below <see cref="minY"/>,
    /// so a falling daruma leaves the frame instead of dragging the view into the pit.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] Vector2 offset = new Vector2(2f, 2.2f);   // look a little ahead; ground sits low in frame
        [SerializeField] float smoothTime = 0.25f;
        [SerializeField] float minX = -100f, maxX = 100f;
        [SerializeField] float minY = 2.2f, maxY = 50f;

        Vector3 velocity;

        public void Configure(Transform t, float xMin, float xMax, float yMin)
        {
            target = t; minX = xMin; maxX = xMax; minY = yMin;
        }

        void LateUpdate()
        {
            if (target == null) return;
            var want = new Vector3(
                Mathf.Clamp(target.position.x + offset.x, minX, maxX),
                Mathf.Clamp(target.position.y + offset.y, minY, maxY),
                transform.position.z);
            transform.position = Vector3.SmoothDamp(transform.position, want, ref velocity, smoothTime);
        }
    }
}
