using UnityEngine;

namespace FallSevenRiseEight
{
    /// <summary>
    /// Scrolls a background layer slower than the gameplay layer.
    /// scrollFactor 0.1 = far background (barely moves), 0.4 = mid-ground, 1 = moves with gameplay.
    /// </summary>
    public class ParallaxLayer : MonoBehaviour
    {
        [SerializeField, Range(0f, 1.5f)] float scrollFactor = 0.1f;
        [SerializeField] bool lockToCameraY = true;

        Transform cam;
        Vector3 startPos, camStart;

        public void Configure(float factor) => scrollFactor = factor;

        void Start()
        {
            cam = Camera.main != null ? Camera.main.transform : null;
            startPos = transform.position;
            if (cam != null) camStart = cam.position;
        }

        void LateUpdate()
        {
            if (cam == null) return;
            var d = cam.position - camStart;
            transform.position = new Vector3(
                startPos.x + d.x * (1f - scrollFactor),
                lockToCameraY ? startPos.y + d.y : startPos.y + d.y * (1f - scrollFactor),
                startPos.z);
        }
    }
}
