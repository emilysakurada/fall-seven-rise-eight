using System.Collections;
using UnityEngine;

namespace FallSevenRiseEight
{
    public enum DarumaExpression { Idle, Jump, Fall, Happy }

    /// <summary>
    /// All of the daruma's animation, done with transforms and a face-sprite swap (no rig, no clips):
    /// idle wobble, lean while moving, stretch on jump, squash on land, tip over on fall, pop up on respawn.
    /// Lives on the "Visual" child whose origin is at the daruma's base, so rotations rock it like a real daruma.
    /// </summary>
    public class DarumaVisual : MonoBehaviour
    {
        [Header("Renderers")]
        [SerializeField] SpriteRenderer face;

        [Header("Face sprites (¾ view, same canvas as the body)")]
        [SerializeField] Sprite faceIdle;
        [SerializeField] Sprite faceJump;
        [SerializeField] Sprite faceFall;
        [SerializeField] Sprite faceHappy;

        [Header("Motion")]
        [SerializeField] float wobbleDegrees = 4f;
        [SerializeField] float wobbleSpeed = 2.2f;
        [SerializeField] float leanPerUnitSpeed = 1.8f;
        [SerializeField] float maxLean = 10f;
        [SerializeField] float squashRecovery = 10f;

        Vector2 scale = Vector2.one;
        float facing = 1f;
        float happyTimer;
        float tip;                 // extra rotation while falling
        bool grounded = true;
        bool falling;
        Vector2 velocity;
        DarumaExpression current;

        public void Configure(SpriteRenderer faceRenderer, Sprite idle, Sprite jump, Sprite fall, Sprite happy)
        {
            face = faceRenderer; faceIdle = idle; faceJump = jump; faceFall = fall; faceHappy = happy;
        }

        public void SetMotion(Vector2 vel, bool isGrounded)
        {
            velocity = vel;
            grounded = isGrounded;
            if (Mathf.Abs(vel.x) > 0.05f) facing = Mathf.Sign(vel.x);
        }

        /// <summary>Ending: paint the second eye. Replaces the idle face for the rest of the run.</summary>
        public void CompleteSecondEye(Sprite idleWithBothEyes)
        {
            if (idleWithBothEyes != null) faceIdle = idleWithBothEyes;
            happyTimer = 0f;
            scale = new Vector2(1.15f, 0.85f);
            SetExpression(DarumaExpression.Idle);
        }

        /// <summary>
        /// Ending: the second eye gently fills in. A temporary copy of the face with both eyes fades in on top of the
        /// current face, then it becomes the idle face (with a small happy squash). Sprite assets are never changed;
        /// reloading the scene (Restart) brings back the one-eyed face.
        /// </summary>
        public IEnumerator PaintSecondEye(Sprite idleWithBothEyes, float seconds)
        {
            happyTimer = 0f;
            SetExpression(DarumaExpression.Idle);
            if (face == null || idleWithBothEyes == null || seconds <= 0f) { CompleteSecondEye(idleWithBothEyes); yield break; }

            var go = new GameObject("SecondEye (painting)");
            go.transform.SetParent(face.transform, false);
            var ink = go.AddComponent<SpriteRenderer>();
            ink.sprite = idleWithBothEyes;
            ink.flipX = face.flipX; ink.flipY = face.flipY;
            ink.sortingLayerID = face.sortingLayerID;
            ink.sortingOrder = face.sortingOrder + 1;
            var c = face.color;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                ink.color = new Color(c.r, c.g, c.b, c.a * k);
                if (current != DarumaExpression.Idle) SetExpression(DarumaExpression.Idle);
                yield return null;
            }
            CompleteSecondEye(idleWithBothEyes);
            Destroy(go);
        }

        public void OnJump() { scale = new Vector2(0.88f, 1.12f); }
        public void OnLand() { scale = new Vector2(1.12f, 0.88f); }

        public void OnFall()
        {
            falling = true;
            SetExpression(DarumaExpression.Fall);
        }

        public void OnRise()
        {
            falling = false;
            tip = 0f;
            scale = new Vector2(1.25f, 0.7f);
            happyTimer = 0.7f;
            SetExpression(DarumaExpression.Happy);
        }

        void SetExpression(DarumaExpression e)
        {
            current = e;
            if (face == null) return;
            face.sprite = e switch
            {
                DarumaExpression.Jump => faceJump,
                DarumaExpression.Fall => faceFall,
                DarumaExpression.Happy => faceHappy,
                _ => faceIdle,
            };
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (happyTimer > 0f) happyTimer -= dt;

            if (!falling)
            {
                var want = happyTimer > 0f ? DarumaExpression.Happy
                         : grounded ? DarumaExpression.Idle : DarumaExpression.Jump;
                if (want != current) SetExpression(want);
            }

            // rotation: idle wobble + lean into movement, or a slow tumble while falling
            float rot;
            if (falling)
            {
                tip += 160f * dt * facing;
                rot = -tip;
            }
            else
            {
                float wobble = grounded ? Mathf.Sin(Time.time * wobbleSpeed * Mathf.PI) * wobbleDegrees * (Mathf.Abs(velocity.x) < 0.1f ? 1f : 0.4f) : 0f;
                float lean = Mathf.Clamp(-velocity.x * leanPerUnitSpeed, -maxLean, maxLean);
                rot = wobble + lean;
            }
            transform.localRotation = Quaternion.Euler(0f, 0f, rot);

            // squash & stretch recover to 1, mirrored by facing
            scale = Vector2.Lerp(scale, Vector2.one, 1f - Mathf.Exp(-squashRecovery * dt));
            transform.localScale = new Vector3(scale.x * facing, scale.y, 1f);
        }
    }
}
