using System.Collections;
using UnityEngine;

namespace FallSevenRiseEight
{
    /// <summary>
    /// Daruma movement: run, variable-height jump with coyote time and jump buffering,
    /// fall → counted → respawn at the last respawn point.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Run")]
        [SerializeField] float moveSpeed = 5.5f;
        [SerializeField] float groundAccel = 45f;
        [SerializeField] float groundDecel = 55f;
        [SerializeField] float airAccel = 28f;

        [Header("Jump")]
        [SerializeField] float jumpHeight = 2.4f;     // units (≈ 2 daruma heights)
        [SerializeField] float gravityScale = 3.2f;
        [SerializeField] float fallGravityMultiplier = 1.4f;
        [SerializeField] float maxFallSpeed = 18f;
        [SerializeField] float coyoteTime = 0.1f;
        [SerializeField] float jumpBuffer = 0.12f;
        [SerializeField, Range(0f, 1f)] float jumpCut = 0.5f;

        [Header("Fall & respawn")]
        [SerializeField] float fallDelay = 0.8f;      // time spent tumbling before the respawn
        [SerializeField] float killY = -9f;           // safety net if no FallZone catches the daruma

        [Header("References")]
        [SerializeField] DarumaVisual visual;

        Rigidbody2D rb;
        Collider2D col;
        readonly RaycastHit2D[] hits = new RaycastHit2D[6];
        ContactFilter2D groundFilter;

        float moveInput;
        float coyoteTimer, bufferTimer;
        bool grounded, wasGrounded, jumping, dead;
        Vector3 respawnPosition;

        public void Configure(DarumaVisual v) => visual = v;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<Collider2D>();
            rb.gravityScale = gravityScale;
            rb.freezeRotation = true;
            groundFilter = new ContactFilter2D { useTriggers = false };
            respawnPosition = transform.position;
        }

        Vector2 Velocity
        {
#if UNITY_6000_0_OR_NEWER
            get => rb.linearVelocity;
            set => rb.linearVelocity = value;
#else
            get => rb.velocity;
            set => rb.velocity = value;
#endif
        }

        public void SetRespawn(Vector3 position) => respawnPosition = position;
        public Vector3 RespawnPosition => respawnPosition;

        /// <summary>Raised when the daruma leaves the ground with a jump, starts a fall, and reappears at a checkpoint (used by GameAudio).</summary>
        public event System.Action Jumped, Fell, Respawned;

        /// <summary>Horizontal wind (units/s) added to the daruma's target speed while airborne. 0 = no wind.</summary>
        public float AirWind { get; set; }

        /// <summary>While locked (e.g. during the shrine ending) input is ignored and the daruma stands still.</summary>
        public bool ControlLocked { get; private set; }
        public void SetControlLocked(bool locked)
        {
            ControlLocked = locked;
            moveInput = 0f;
            bufferTimer = 0f;
        }

        void Update()
        {
            if (dead) return;
            if (ControlLocked) { moveInput = 0f; bufferTimer = 0f; return; }
            moveInput = InputReader.MoveX();
            if (InputReader.JumpPressed()) bufferTimer = jumpBuffer;
            else bufferTimer -= Time.deltaTime;

            // variable jump height: releasing early cuts the rise
            if (jumping && !InputReader.JumpHeld() && Velocity.y > 0f)
            {
                Velocity = new Vector2(Velocity.x, Velocity.y * jumpCut);
                jumping = false;
            }

            if (transform.position.y < killY) Fall(null);
        }

        void FixedUpdate()
        {
            if (dead) return;

            wasGrounded = grounded;
            grounded = CheckGrounded();
            if (grounded) { coyoteTimer = coyoteTime; if (Velocity.y <= 0f) jumping = false; }
            else coyoteTimer -= Time.fixedDeltaTime;
            if (grounded && !wasGrounded && visual != null) visual.OnLand();

            // horizontal
            float target = moveInput * moveSpeed + (grounded ? 0f : AirWind);
            float rate = grounded ? (Mathf.Abs(target) > 0.01f ? groundAccel : groundDecel) : airAccel;
            var v = Velocity;
            v.x = Mathf.MoveTowards(v.x, target, rate * Time.fixedDeltaTime);

            // jump
            if (bufferTimer > 0f && coyoteTimer > 0f)
            {
                float g = Mathf.Abs(Physics2D.gravity.y) * gravityScale;
                v.y = Mathf.Sqrt(2f * g * jumpHeight);
                bufferTimer = 0f; coyoteTimer = 0f; jumping = true; grounded = false;
                if (visual != null) visual.OnJump();
                Jumped?.Invoke();
            }

            // heavier fall, capped speed
            rb.gravityScale = v.y < 0f ? gravityScale * fallGravityMultiplier : gravityScale;
            v.y = Mathf.Max(v.y, -maxFallSpeed);
            Velocity = v;

            if (visual != null) visual.SetMotion(v, grounded);
        }

        bool CheckGrounded()
        {
            int n = col.Cast(Vector2.down, groundFilter, hits, 0.06f);
            for (int i = 0; i < n; i++)
                if (hits[i].normal.y > 0.5f) return true;
            return false;
        }

        /// <summary>Called by a FallZone (or the kill height). Counts the fall, repairs, then respawns.</summary>
        public void Fall(RepairableObstacle cause)
        {
            if (dead) return;
            StartCoroutine(FallRoutine(cause));
        }

        IEnumerator FallRoutine(RepairableObstacle cause)
        {
            dead = true;
            jumping = false;
            moveInput = 0f;
            if (visual != null) visual.OnFall();
            Fell?.Invoke();

            yield return new WaitForSeconds(fallDelay);

            Velocity = Vector2.zero;
            rb.simulated = false;
            if (GameState.Instance != null) GameState.Instance.RegisterFall(cause);   // repair happens here
            yield return new WaitForSeconds(0.35f);                                   // let the repair glow read

            transform.position = respawnPosition;
            rb.gravityScale = gravityScale;
            rb.simulated = true;
            grounded = false;
            if (visual != null) visual.OnRise();
            Respawned?.Invoke();
            dead = false;
        }
    }
}
