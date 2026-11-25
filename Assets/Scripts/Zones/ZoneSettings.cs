using System;
using UnityEngine;

namespace StuckShift.Zones
{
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

        [Header("SFX SLOTS (drop clips later; several = random pick)")]
        public AudioClip[] stepClips;
        public AudioClip[] jumpClips;
        public AudioClip[] landClips;
        public AudioClip[] lateTakeoffClips;   
        public AudioClip[] crumbSquatClips;    
        public AudioClip[] stingClips;         
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0.5f, 1.5f)] public float pitchMin = 0.95f;
        [Range(0.5f, 1.5f)] public float pitchMax = 1.05f;

        [Header("VFX SLOT (Particle System prefab, drop later)")]
        [Tooltip("ONE pixel effect used for every movement in this zone: step, jump, land, late takeoff, squat.")]
        public ParticleSystem movementVfx;

        [Tooltip("Scales how many particles this zone emits per action. 1 = default, 0.5 = half.")]
        [Range(0.1f, 2f)] public float particleAmountMultiplier = 1f;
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

       

        private void Reset() { EnsureAllZones(); }
        private void OnValidate() { EnsureAllZones(); }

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

                var e = new ZoneEffectSet { zone = all[z] };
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
                
            }
        }
    }
}