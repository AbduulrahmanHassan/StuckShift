using UnityEngine;

namespace StuckShift.Data
{
    [CreateAssetMenu(menuName = "Stuck Shift/Movement Settings", fileName = "MovementSettings")]
    public sealed class MovementSettings : ScriptableObject
    {
        [Header("Playfield / size")]
        [Tooltip("World width of the one-screen shaft.")]
        public float PlayfieldWidth = 10f;

        [Tooltip("Key width as a fraction of playfield (~1/5).")]
        [Range(0.1f, 0.35f)]
        public float KeyWidthFraction = 0.2f;

        [Tooltip("Key height as a fraction of playfield.")]
        [Range(0.05f, 0.25f)]
        public float KeyHeightFraction = 0.12f;

        [Header("Run")]
        [Tooltip("Low on purpose: top speed should take roughly a screen of run-up.")]
        public float Acceleration = 8f;
        [Tooltip("Ground slide when no key is held.")]
        public float Deceleration = 14f;
        [Tooltip("Rate speed bleeds off when you reverse direction.")]
        public float ReverseBleed = 30f;
        public float TopSpeed = 9f;

        [Header("Jump (defined as HEIGHTS so they can be matched to row gaps)")]
        [Tooltip("Apex height of a standing jump. Should clear the biggest vertical gap.")]
        public float MinJumpHeight = 2.4f;

        [Tooltip("Apex height at full top-speed. ~3 floors of skipping.")]
        public float MaxJumpHeight = 5.5f;

        public float Gravity = 38f;
        public float FallGravityMult = 1.35f;
        public float AirSteerAcceleration = 18f;

        [Header("Walls")]
        [Range(0f, 1f)]
        [Tooltip("Fraction of horizontal speed kept when bouncing off a side wall (Icy Tower style).")]
        public float WallBounce = 0.8f;

        [Header("Landing")]
        [Tooltip("Feet may be this far below a platform top and still land (generous landing).")]
        public float LandTolerance = 0.2f;

        [Header("Leniency (GDD defaults)")]
        public float JumpBuffer = 0.10f;
        public float CoyoteTime = 0.12f;

        [Header("Feel hooks")]
        public float LandSquashDuration = 0.08f;
        public float LandSquashAmount = 0.18f;

        public float KeyWidth => PlayfieldWidth * KeyWidthFraction;
        public float KeyHeight => PlayfieldWidth * KeyHeightFraction;

        public float JumpSpeedForHeight(float height)
        {
            return Mathf.Sqrt(2f * Gravity * Mathf.Max(0f, height));
        }

        /// <summary>Apex height of a jump taken at the given fraction of top speed (0..1).</summary>
        public float JumpHeightAtSpeedRatio(float speedRatio)
        {
            return Mathf.Lerp(MinJumpHeight, MaxJumpHeight, Mathf.Clamp01(speedRatio));
        }
    }
}