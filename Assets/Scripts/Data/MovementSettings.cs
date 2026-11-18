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
        public float Acceleration = 28f;
        public float Deceleration = 36f;
        public float ReverseBleed = 48f;
        public float TopSpeed = 9f;

        [Header("Jump")]
        public float MinJumpSpeed = 6.5f;
        public float MaxJumpSpeed = 16f;
        public float Gravity = 38f;
        public float FallGravityMult = 1.35f;
        public float AirSteerAcceleration = 18f;

        [Header("Leniency (GDD defaults)")]
        public float JumpBuffer = 0.10f;
        public float CoyoteTime = 0.12f;

        [Header("Feel hooks")]
        public float LandSquashDuration = 0.08f;
        public float LandSquashAmount = 0.18f;

        public float KeyWidth => PlayfieldWidth * KeyWidthFraction;
        public float KeyHeight => PlayfieldWidth * KeyHeightFraction;
    }
}
