using UnityEngine;

namespace StuckShift.UI
{
    /// <summary>
    /// All UI tunables in one place. Nothing hard-coded in controllers.
    /// Create via Assets > Create > Stuck Shift > UI Settings.
    /// </summary>
    [CreateAssetMenu(menuName = "Stuck Shift/UI Settings", fileName = "UISettings")]
    public sealed class UISettings : ScriptableObject
    {
        [Header("Gamble Countdown")]
        [Tooltip("Duration of the gamble countdown in seconds.")]
        public float countdownDuration = 1.5f;

        [Header("Zone Label")]
        public float zoneLabelDisplayTime = 1.5f;
        public float zoneLabelFadeDuration = 0.5f;

        [Header("Combo Bark")]
        public float comboBarkLifetime = 0.7f;
        [Tooltip("Float speed in canvas-reference pixels per second.")]
        public float comboBarkFloatSpeed = 80f;
        public float comboBarkFadeDuration = 0.3f;
        [Min(1)]
        public int comboBarkPoolSize = 5;

        [Header("Camera Shake")]
        public float gambleShakeDuration = 0.15f;
        public float gambleShakeMagnitude = 0.08f;
        public float deathShakeDuration = 0.3f;
        public float deathShakeMagnitude = 0.2f;

        [Header("Death Card")]
        [Tooltip("Delay before showing the death card after death.")]
        public float deathCardDelay = 0.5f;
    }
}
