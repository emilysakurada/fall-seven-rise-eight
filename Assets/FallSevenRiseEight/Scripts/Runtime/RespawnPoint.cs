using UnityEngine;

namespace FallSevenRiseEight
{
    /// <summary>
    /// Walking through this trigger makes it the daruma's respawn position.
    /// Checkpoints only ever move forward: one to the left of the current respawn position is ignored.
    /// </summary>
    public class RespawnPoint : MonoBehaviour
    {
        void Reset()
        {
            var c = GetComponent<Collider2D>(); if (c != null) c.isTrigger = true;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponentInParent<PlayerController>();
            if (player != null && transform.position.x > player.RespawnPosition.x + 0.01f)
                player.SetRespawn(transform.position);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.85f, 0.65f, 0.3f, 0.8f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.6f, 0.4f);
        }
    }
}
