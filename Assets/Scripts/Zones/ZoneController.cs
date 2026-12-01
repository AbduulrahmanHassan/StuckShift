using System;
using UnityEngine;
using StuckShift.Player;
using StuckShift.Shared;

namespace StuckShift.Zones
{
    
    [DefaultExecutionOrder(-20)]
    public sealed class ZoneController : MonoBehaviour
    {
        [Header("REFERENCES")]
        [SerializeField] private ZoneSettings settings;
        [SerializeField] private PlayerMotor player;
        [SerializeField] private PlatformRowGenerator generator;

        [Header("DEBUG")]
        [Tooltip("Force a gamble tier from the inspector to test the shrink curve.")]
        [SerializeField] private bool useDebugTier;
        [SerializeField, Min(0)] private int debugTier;
        [SerializeField] private bool showDebugOverlay;
        public event Action<PlatformZone, float> ZoneStateChanged;

        public event Action<PlatformZone> ZoneStarted;

        public ZoneSettings Settings => settings;
        public PlatformZone CurrentZone { get; private set; } = PlatformZone.Clean;
        public int GambleTier { get; private set; }
        public float Strength => settings != null ? settings.StrengthForTier(GambleTier) : 1f;
        public bool IsDustActive => CurrentZone == PlatformZone.Dust;

        private int _highestFloor = -1;
        private int _lastSeed;
        private bool _seedKnown;

        private void Awake()
        {
            if (player == null) player = FindFirstObjectByType<PlayerMotor>();
            if (generator == null) generator = FindFirstObjectByType<PlatformRowGenerator>();

            if (settings == null || player == null || generator == null)
            {
                Debug.LogError("ZoneController: assign ZoneSettings, PlayerMotor and PlatformRowGenerator.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            PlayerGameplayEvents.Landed += OnLanded;
            GameEvents.GambleAccepted += OnGambleAccepted;
            GameEvents.RunStarted += ResetRun;
        }

        private void OnDisable()
        {
            PlayerGameplayEvents.Landed -= OnLanded;
            GameEvents.GambleAccepted -= OnGambleAccepted;
            GameEvents.RunStarted -= ResetRun;
        }

        private void Start()
        {
            PushModifiers();
            ZoneStateChanged?.Invoke(CurrentZone, Strength);
        }

        private void Update()
        {
            
            int seed = generator.LastUsedSeed;
            if (!_seedKnown) { _lastSeed = seed; _seedKnown = true; }
            else if (seed != _lastSeed) { _lastSeed = seed; ResetRun(); }

            if (useDebugTier && debugTier != GambleTier)
                SetGambleTier(debugTier);
        }

        
        public void SetGambleTier(int tier)
        {
            tier = Mathf.Max(0, tier);
            if (tier == GambleTier) return;

            GambleTier = tier;
            PushModifiers();
            ZoneStateChanged?.Invoke(CurrentZone, Strength);
        }

        public void ResetRun()
        {
            GambleTier = 0;
            _highestFloor = -1;
            CurrentZone = PlatformZone.Clean;
            PushModifiers();
            ZoneStateChanged?.Invoke(CurrentZone, Strength);
        }

        public PlatformZone ZoneForFloor(int floor)
        {
            return generator != null
                ? generator.GetZoneForFloor(Mathf.Max(0, floor))
                : PlatformZone.Clean;
        }

        

        private void OnLanded()
        {
            RefreshFromFloor(player.LastLandedFloor);
        }

        private void OnGambleAccepted(int newMultiplier)
        {
            
            int tier = Mathf.RoundToInt(Mathf.Log(Mathf.Max(1, newMultiplier), 2f));
            SetGambleTier(tier);
        }

        private void RefreshFromFloor(int floor)
        {
            PlatformZone zone = ZoneForFloor(floor);

            bool newHigh = floor > _highestFloor;
            if (newHigh) _highestFloor = floor;

            if (zone == CurrentZone) return;

            CurrentZone = zone;
            PushModifiers();
            ZoneStateChanged?.Invoke(zone, Strength);

            
            if (newHigh && zone != PlatformZone.Clean)
            {
                GameEvents.RaiseZoneChanged(zone.ToString());
                ZoneStarted?.Invoke(zone);
            }
        }

        private void PushModifiers()
        {
            if (player == null || settings == null) return;

            ZoneEffectSet e = settings.Get(CurrentZone);
            float s = Strength;

            if (e == null)
            {
                player.ApplyZoneModifiers(1f, 1f, 0f, 0f);
                return;
            }

            
            player.ApplyZoneModifiers(
                Mathf.Lerp(1f, e.topSpeedMult, s),
                Mathf.Lerp(1f, e.accelMult, s),
                e.takeoffDelay * s,
                e.postLandSquat * s
            );
        }

#if UNITY_EDITOR
        // Editor-only debug readout; never shown in builds.
        private void OnGUI()
        {
            if (!showDebugOverlay || player == null) return;
            var m = player.Mods;
            GUI.Label(new Rect(10, 10, 520, 120),
                $"Zone: {CurrentZone}   Tier: {GambleTier}   Strength: {Strength:F2}\n" +
                $"Floor: {player.LastLandedFloor}\n" +
                $"TopSpeed x{m.TopSpeedMult:F2}  Accel x{m.AccelMult:F2}  " +
                $"Delay {m.TakeoffDelay:F3}  Squat {m.PostLandSquat:F3}");
        }
#endif
    }
}