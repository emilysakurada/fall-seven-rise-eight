using UnityEngine;

namespace FallSevenRiseEight
{
    /// <summary>
    /// Trigger volume below a gap. When the daruma enters it, the fall is credited to <see cref="cause"/>
    /// (leave empty for the level-wide safety net).
    /// </summary>
    public class FallZone : MonoBehaviour
    {
        [SerializeField] RepairableObstacle cause;

        public void Configure(RepairableObstacle obstacle) => cause = obstacle;

        void Reset()
        {
            var c = GetComponent<Collider2D>(); if (c != null) c.isTrigger = true;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponentInParent<PlayerController>();
            if (player != null) player.Fall(cause);
        }
    }
}
