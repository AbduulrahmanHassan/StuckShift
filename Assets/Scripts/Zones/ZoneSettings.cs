using System;
using UnityEngine;

namespace StuckShift.Zones
{
    /// <summary>One sound: its own clips, volume and pitch range.</summary>
    [Serializable]
    public sealed class SfxSlot
    {
        [Tooltip("Drop one or more clips. With several, one is picked at random each time.")]
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0.5f, 2f)] public float pitchMin = 0.95f;
        [Range(0.5f, 2f)] public float pitchMax = 1.05f;

        public SfxSlot() { }

        public SfxSlot(float volume, float pitchMin, float pitchMax)
        {
            this.volume = volume;
            this.pitchMin = pitchMin;
            this.pitchMax = pitchMax;
        }

        public bool HasClips
        {
            get
            {
                if (clips == null) return false;
                for (int i = 0; i < clips.Length; i++)
                    if (clips[i] != null) return true;
                return false;
            }
        }

        public AudioClip Pick()
        {
            if (clips == null || clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];

            int start = UnityEngine.Random.Range(0, clips.Length);
            for (int i = 0; i < clips.Length; i++)
            {
                AudioClip c = clips[(start + i) % clips.Length];
                if (c != null) return c;
            }
            return null;
        }

        public float RandomPitch()
        {
            return pitchMax <= pitchMin ? pitchMin : UnityEngine.Random.Range(pitchMin, pitchMax);
        }

        public void Clamp()
        {
            volume = Mathf.Clamp01(volume);
            pitchMin = Mathf.Max(0.1f, pitchMin);
            if (pitchMax < pitchMin) pitchMax = pitchMin;
        }
    }

    [Serializable]
    public sealed class ZoneEffectSet
    {
        public PlatformZone zone;

        [Header("GAMEPLAY AT FULL STRENGTH (gamble tier 0)")]
        [Tooltip("Soda 1.0, Coffee 1.20, Hair 1.0")]
        public float topSpeedMult = 1f;
        [Tooltip("Hair 0.75")]
        public float accelMult = 1f;
        [Tooltip("Soda 0.12s")]
        public float takeoffDelay = 0f;
        [Tooltip("Crumbs 0.12s")]
        public float postLandSquat = 0f;

        [Header("SFX (every sound has its own volume and pitch range)")]
        public SfxSlot step = new SfxSlot(0.7f, 0.96f, 1.06f);
        public SfxSlot jump = new SfxSlot(0.8f, 0.97f, 1.05f);
        public SfxSlot land = new SfxSlot(0.9f, 0.96f, 1.04f);
        [Tooltip("Soda only.")]
        public SfxSlot lateTakeoff = new SfxSlot(0.8f, 0.98f, 1.03f);
        [Tooltip("Crumbs only.")]
        public SfxSlot crumbSquat = new SfxSlot(0.8f, 0.98f, 1.03f);
        [Tooltip("Plays once when this zone's stretch starts.")]
        public SfxSlot sting = new SfxSlot(0.7f, 1f, 1f);

        [Header("VFX SLOT (Particle System prefab, drop later)")]
        [Tooltip("ONE pixel effect used for every movement in this zone: step, jump, land, late takeoff, squat.")]
        public ParticleSystem movementVfx;

        [Tooltip("Scales how many particles this zone emits per action. 1 = default, 0.5 = half.")]
        [Range(0.1f, 2f)] public float particleAmountMultiplier = 1f;

        // ---- old shared SFX fields, kept hidden so your existing clips can be migrated ----
        [HideInInspector] public AudioClip[] stepClips;
        [HideInInspector] public AudioClip[] jumpClips;
        [HideInInspector] public AudioClip[] landClips;
        [HideInInspector] public AudioClip[] lateTakeoffClips;
        [HideInInspector] public AudioClip[] crumbSquatClips;
        [HideInInspector] public AudioClip[] stingClips;
        [HideInInspector] public float volume = 1f;
        [HideInInspector] public float pitchMin = 0.95f;
        [HideInInspector] public float pitchMax = 1.05f;
        [HideInInspector] public bool sfxMigrated;

        /// <summary>Moves clips (and the old shared volume and pitch) into the new slots, once.</summary>
        public bool MigrateLegacySfx()
        {
            if (sfxMigrated) return false;

            Move(ref stepClips, step);
            Move(ref jumpClips, jump);
            Move(ref landClips, land);
            Move(ref lateTakeoffClips, lateTakeoff);
            Move(ref crumbSquatClips, crumbSquat);
            Move(ref stingClips, sting);

            sfxMigrated = true;
            return true;
        }

        private void Move(ref AudioClip[] source, SfxSlot target)
        {
            if (target == null || source == null || source.Length == 0) return;

            if (target.clips == null || target.clips.Length == 0)
                target.clips = source;

            target.volume = volume;
            target.pitchMin = pitchMin;
            target.pitchMax = pitchMax;
            source = null;
        }

        public void ClampSfx()
        {
            if (step != null) step.Clamp();
            if (jump != null) jump.Clamp();
            if (land != null) land.Clamp();
            if (lateTakeoff != null) lateTakeoff.Clamp();
            if (crumbSquat != null) crumbSquat.Clamp();
            if (sting != null) sting.Clamp();
        }
    }

    [CreateAssetMenu(fileName = "ZoneSettings", menuName = "Stuck Shift/Zone Settings")]
    public sealed class ZoneSettings : ScriptableObject
    {
        [Header("SHRINK WITH GREED")]
        [Tooltip("strength = shrinkPerTier ^ gambleTier. GDD: 0.75")]
        [Range(0.1f, 1f)] public float shrinkPerTier = 0.75f;

        [Tooltip("SFX volume and particle amount never drop below this fraction as zones shrink.")]
        [Range(0f, 1f)] public float minFeedbackScale = 0.4f;

        [Header("FOOTSTEPS")]
        [Min(0f)] public float minStepSpeed = 0.6f;
        [Min(0.05f)] public float slowStepInterval = 0.38f;
        [Min(0.05f)] public float fastStepInterval = 0.17f;

        [Header("PARTICLES PER ACTION (at full strength)")]
        [Min(0)] public int stepParticles = 3;
        [Min(0)] public int jumpParticles = 6;
        [Min(0)] public int landParticles = 8;
        [Min(0)] public int lateTakeoffParticles = 4;
        [Min(0)] public int crumbSquatParticles = 6;

        [Header("ZONES (one entry per zone, auto-filled)")]
        public ZoneEffectSet[] zones;

        public float StrengthForTier(int tier)
        {
            return Mathf.Pow(shrinkPerTier, Mathf.Max(0, tier));
        }

        public ZoneEffectSet Get(PlatformZone zone)
        {
            if (zones == null) return null;
            for (int i = 0; i < zones.Length; i++)
            {
                if (zones[i] != null && zones[i].zone == zone)
                    return zones[i];
            }
            return null;
        }

        // ---------- editor helpers ----------

        private void Reset() { EnsureAllZones(); }

        private void OnValidate()
        {
            EnsureAllZones();
            MigrateAllSfx();
            ClampAllSfx();
        }

        [ContextMenu("Migrate old SFX")]
        private void MigrateAllSfx()
        {
            if (zones == null) return;

            bool changed = false;
            for (int i = 0; i < zones.Length; i++)
                if (zones[i] != null && zones[i].MigrateLegacySfx())
                    changed = true;

#if UNITY_EDITOR
            if (changed) UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        private void ClampAllSfx()
        {
            if (zones == null) return;
            for (int i = 0; i < zones.Length; i++)
                if (zones[i] != null) zones[i].ClampSfx();
        }

        [ContextMenu("Reset gameplay numbers to GDD defaults")]
        private void ResetGameplayDefaults()
        {
            EnsureAllZones();
            for (int i = 0; i < zones.Length; i++)
                ApplyGameplayDefaults(zones[i]);
        }

        private void EnsureAllZones()
        {
            if (zones == null) zones = new ZoneEffectSet[0];

            var all = (PlatformZone[])Enum.GetValues(typeof(PlatformZone));
            bool changed = false;

            for (int z = 0; z < all.Length; z++)
            {
                bool found = false;
                for (int i = 0; i < zones.Length; i++)
                {
                    if (zones[i] != null && zones[i].zone == all[z]) { found = true; break; }
                }
                if (found) continue;

                var e = new ZoneEffectSet { zone = all[z], sfxMigrated = true };
                ApplyGameplayDefaults(e);
                Array.Resize(ref zones, zones.Length + 1);
                zones[zones.Length - 1] = e;
                changed = true;
            }

#if UNITY_EDITOR
            if (changed) UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        private static void ApplyGameplayDefaults(ZoneEffectSet e)
        {
            e.topSpeedMult = 1f;
            e.accelMult = 1f;
            e.takeoffDelay = 0f;
            e.postLandSquat = 0f;

            switch (e.zone)
            {
                case PlatformZone.Soda:   e.takeoffDelay = 0.12f; break;
                case PlatformZone.Coffee: e.topSpeedMult = 1.20f; break;
                case PlatformZone.Hair:   e.accelMult = 0.75f;    break;
                case PlatformZone.Crumbs: e.postLandSquat = 0.12f; break;
                // Clean and Dust: no gameplay effect.
            }
        }
    }
}