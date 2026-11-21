namespace StuckShift.Shared
{
    /// <summary>
    /// Dev 5 writes these. Dev 2 (PlayerMotor) reads them every frame.
    /// Do not put zone logic inside the motor.
    /// </summary>
    public sealed class ZoneMovementModifiers
    {
        public float TopSpeedMult = 1f;
        public float AccelMult = 1f;
        public float TakeoffDelay;
        public float PostLandSquat;

        public void ResetToNeutral()
        {
            TopSpeedMult = 1f;
            AccelMult = 1f;
            TakeoffDelay = 0f;
            PostLandSquat = 0f;
        }
    }
}
