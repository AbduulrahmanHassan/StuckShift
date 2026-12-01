using UnityEngine;
using UnityEngine.Audio;
using StuckShift.Player;
using StuckShift.Shared;

namespace StuckShift.Zones
{
    /// <summary>
    /// Dev 5. One movement particle effect per zone plus per-zone SFX.
    /// Every sound has its own clips, volume and pitch range (SfxSlot).
    /// Empty slots are skipped. Everything is instantiated once in Awake.
    /// </summary>
    [RequireComponent(typeof(ZoneController))]
    public sealed class ZoneFeedbackPlayer : MonoBehaviour
    {
        private const int VoiceCount = 8;

        [SerializeField] private PlayerMotor player;
        [SerializeField] private AudioMixerGroup sfxMixerGroup;

        private sealed class Runtime
        {
            public ZoneEffectSet set;
            public ParticleSystem movement;
        }

        private ZoneController _zones;
        private ZoneSettings _settings;
        private BoxCollider2D _col;
        private Runtime[] _rt;
        private AudioSource[] _voices;
        private int _nextVoice;
        private Transform _vfxRoot;

        private float _stepTimer;
        private bool _wasStepping;
        private bool _isDead;

        private void Awake()
        {
            _zones = GetComponent<ZoneController>();
            _settings = _zones.Settings;

            if (player == null) player = FindFirstObjectByType<PlayerMotor>();

            if (player == null || _settings == null)
            {
                Debug.LogError("ZoneFeedbackPlayer: missing PlayerMotor or ZoneSettings.", this);
                enabled = false;
                return;
            }

            _col = player.GetComponent<BoxCollider2D>();

            _vfxRoot = new GameObject("ZoneVfxRoot").transform;
            _vfxRoot.SetParent(transform, false);

            BuildVoices();
            BuildRuntime();
        }

        private void OnEnable()
        {
            if (_zones == null) return;

            PlayerGameplayEvents.Jumped += OnJumped;
            PlayerGameplayEvents.Landed += OnLanded;
            PlayerGameplayEvents.SodaLateTakeoff += OnLateTakeoff;
            PlayerGameplayEvents.CrumbSquatStarted += OnCrumbSquat;
            _zones.ZoneStarted += OnZoneStarted;
            GameEvents.PlayerDied += OnPlayerDied;
            GameEvents.RunStarted += OnRunStarted;
        }

        private void OnDisable()
        {
            PlayerGameplayEvents.Jumped -= OnJumped;
            PlayerGameplayEvents.Landed -= OnLanded;
            PlayerGameplayEvents.SodaLateTakeoff -= OnLateTakeoff;
            PlayerGameplayEvents.CrumbSquatStarted -= OnCrumbSquat;

            if (_zones != null)
                _zones.ZoneStarted -= OnZoneStarted;
            GameEvents.PlayerDied -= OnPlayerDied;
            GameEvents.RunStarted -= OnRunStarted;
        }

        // The player object is switched off on death, but its last velocity / grounded state
        // stay readable, which kept the footstep loop going forever. Stop everything instead.
        private void OnPlayerDied(int floor, int multiplier, int finalScore)
        {
            _isDead = true;
            _wasStepping = false;
            if (_voices == null) return;
            for (int i = 0; i < _voices.Length; i++)
                if (_voices[i] != null) _voices[i].Stop();
        }

        private void OnRunStarted()
        {
            _isDead = false;
        }

        // ------------------------------------------------------------------ build

        private void BuildVoices()
        {
            _voices = new AudioSource[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
            {
                var v = gameObject.AddComponent<AudioSource>();
                v.playOnAwake = false;
                v.loop = false;
                v.spatialBlend = 0f;
                v.outputAudioMixerGroup = sfxMixerGroup;
                _voices[i] = v;
            }
        }

        private void BuildRuntime()
        {
            int count = System.Enum.GetValues(typeof(PlatformZone)).Length;
            _rt = new Runtime[count];

            if (_settings.zones == null) return;

            for (int i = 0; i < _settings.zones.Length; i++)
            {
                ZoneEffectSet e = _settings.zones[i];
                if (e == null) continue;

                int idx = (int)e.zone;
                if (idx < 0 || idx >= count) continue;

                _rt[idx] = new Runtime
                {
                    set = e,
                    movement = SpawnBurstSystem(e.movementVfx)
                };
            }
        }

        /// <summary>
        /// Movement effect is kept "playing" with its own emission turned off,
        /// so we can fire exact particle counts with Emit().
        /// </summary>
        private ParticleSystem SpawnBurstSystem(ParticleSystem prefab)
        {
            if (prefab == null) return null;

            ParticleSystem inst = Instantiate(prefab, _vfxRoot);
            inst.gameObject.name = prefab.name;

            var main = inst.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = inst.emission;
            em.enabled = false;

            inst.Clear(true);
            inst.Play(true);
            return inst;
        }

        // ------------------------------------------------------------------ per-frame

        private void Update()
        {
            UpdateFootsteps();
        }

        private void UpdateFootsteps()
        {
            if (_isDead || !player.isActiveAndEnabled || !player.IsMovementEnabled || !player.IsGrounded)
            {
                _wasStepping = false;
                return;
            }

            float speed = Mathf.Abs(player.Velocity.x);
            if (speed < _settings.minStepSpeed)
            {
                _wasStepping = false;
                return;
            }

            float topSpeed = player.Settings != null ? player.Settings.TopSpeed : 9f;
            float t = Mathf.Clamp01(speed / Mathf.Max(0.01f, topSpeed));
            float interval = Mathf.Lerp(_settings.slowStepInterval, _settings.fastStepInterval, t);

            if (!_wasStepping)
            {
                _wasStepping = true;
                _stepTimer = interval * 0.5f;
            }

            _stepTimer -= Time.deltaTime;
            if (_stepTimer > 0f) return;

            _stepTimer = interval;

            Runtime r = RuntimeUnderPlayer();
            if (r == null) return;

            PlaySfx(r.set.step);
            Burst(r, _settings.stepParticles);
        }

        // ------------------------------------------------------------------ event handlers

        private void OnJumped()
        {
            Runtime r = RuntimeUnderPlayer();
            if (r == null) return;
            PlaySfx(r.set.jump);
            Burst(r, _settings.jumpParticles);
        }

        private void OnLanded()
        {
            Runtime r = RuntimeUnderPlayer();
            if (r == null) return;
            PlaySfx(r.set.land);
            Burst(r, _settings.landParticles);
        }

        private void OnLateTakeoff()
        {
            Runtime r = RuntimeUnderPlayer();
            if (r == null) return;
            PlaySfx(r.set.lateTakeoff);
            Burst(r, _settings.lateTakeoffParticles);
        }

        private void OnCrumbSquat()
        {
            Runtime r = RuntimeUnderPlayer();
            if (r == null) return;
            PlaySfx(r.set.crumbSquat);
            Burst(r, _settings.crumbSquatParticles);
        }

        private void OnZoneStarted(PlatformZone zone)
        {
            Runtime r = Get(zone);
            if (r == null) return;
            PlaySfx(r.set.sting);
        }

        // ------------------------------------------------------------------ helpers

        private Runtime Get(PlatformZone zone)
        {
            int i = (int)zone;
            return (_rt != null && i >= 0 && i < _rt.Length) ? _rt[i] : null;
        }

        private Runtime RuntimeUnderPlayer()
        {
            return Get(_zones.ZoneForFloor(player.LastLandedFloor));
        }

        private Vector3 FeetPosition()
        {
            float y = _col != null ? _col.bounds.min.y : player.transform.position.y;
            return new Vector3(player.transform.position.x, y, 0f);
        }

        /// <summary>Emits the zone's movement effect at the feet. Fewer particles as strength shrinks.</summary>
        private void Burst(Runtime r, int baseCount)
        {
            if (r == null || r.movement == null || baseCount <= 0) return;

            float scale = Mathf.Lerp(_settings.minFeedbackScale, 1f, _zones.Strength);
            float zoneMult = r.set.particleAmountMultiplier <= 0f ? 1f : r.set.particleAmountMultiplier;
            int count = Mathf.Max(1, Mathf.RoundToInt(baseCount * scale * zoneMult));

            r.movement.transform.position = FeetPosition();
            r.movement.Emit(count);
        }

        /// <summary>Plays one slot using ITS OWN volume and pitch range, scaled by the SFX slider.</summary>
        private void PlaySfx(SfxSlot slot)
        {
            if (_isDead || slot == null || !slot.HasClips) return;

            AudioClip clip = slot.Pick();
            if (clip == null) return;

            AudioSource v = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _voices.Length;

            // Zones fade toward a trace as the player gambles, but never below minFeedbackScale.
            float scale = Mathf.Lerp(_settings.minFeedbackScale, 1f, _zones.Strength);

            v.pitch = slot.RandomPitch();
            v.volume = Mathf.Clamp01(slot.volume * scale * AudioManager.SfxGain);
            v.clip = clip;
            v.Play();
        }
    }
}