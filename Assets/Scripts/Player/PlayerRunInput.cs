using UnityEngine;
using UnityEngine.InputSystem;

namespace StuckShift.Player
{
    /// <summary>
    /// Dev 2 local input. A/D (or arrows) run, Space jump.
    /// Shift is NOT handled here — gamble only (Dev 4 / Dev 6).
    /// </summary>
    public sealed class PlayerRunInput : MonoBehaviour
    {
        public float MoveAxis { get; private set; }
        public bool JumpPressedThisFrame { get; private set; }
        public bool JumpHeld { get; private set; }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null)
            {
                MoveAxis = 0f;
                JumpPressedThisFrame = false;
                JumpHeld = false;
                return;
            }

            float axis = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) axis -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) axis += 1f;
            MoveAxis = axis;

            JumpPressedThisFrame = kb.spaceKey.wasPressedThisFrame;
            JumpHeld = kb.spaceKey.isPressed;
        }
    }
}
