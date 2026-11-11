using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FallSevenRiseEight
{
    /// <summary>
    /// Keyboard + gamepad input that works with either Unity input backend.
    /// Move: A/D or ←/→ (left stick). Jump: Space, W or ↑ (south button).
    /// </summary>
    public static class InputReader
    {
        public static float MoveX()
        {
#if ENABLE_INPUT_SYSTEM
            float x = 0f;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
            }
            var g = Gamepad.current;
            if (g != null && Mathf.Abs(g.leftStick.x.ReadValue()) > 0.2f) x = g.leftStick.x.ReadValue();
            return Mathf.Clamp(x, -1f, 1f);
#else
            return Input.GetAxisRaw("Horizontal");
#endif
        }

        public static bool JumpPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && (k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame))
                || (g != null && g.buttonSouth.wasPressedThisFrame);
#else
            return Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
#endif
        }

        /// <summary>Interact (ring the bell, restart): E, S, ↓ or Enter; gamepad west / north button.</summary>
        public static bool InteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && (k.eKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame
                                  || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
                || (g != null && (g.buttonWest.wasPressedThisFrame || g.buttonNorth.wasPressedThisFrame));
#else
            return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)
                || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
        }

        public static bool JumpHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && (k.spaceKey.isPressed || k.wKey.isPressed || k.upArrowKey.isPressed))
                || (g != null && g.buttonSouth.isPressed);
#else
            return Input.GetButton("Jump") || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
#endif
        }
    }
}
