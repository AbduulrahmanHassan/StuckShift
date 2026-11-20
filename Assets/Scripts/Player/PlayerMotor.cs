using UnityEngine;
using StuckShift.Data;
using StuckShift.Shared;

namespace StuckShift.Player
{
    /// <summary>
    /// Dev 2 — Icy Tower movement. Owns run/jump/land feel only.
    /// </summary>
    [RequireComponent(typeof(PlayerRunInput))]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] MovementSettings settings;
        [SerializeField] LayerMask platformMask = ~0;
        [SerializeField] bool movementEnabled = true;

        PlayerRunInput _input;
        BoxCollider2D _col;

        Vector2 _velocity;
        bool _grounded;
        float _coyoteTimer;
        float _jumpBufferTimer;
        float _pendingTakeoff;
        float _squatTimer;
        float _squashTimer;
        int _lastLandedFloor = -1;
        readonly Collider2D[] _overlapHits = new Collider2D[12];
        ContactFilter2D _platformFilter;

        public ZoneMovementModifiers Mods { get; } = new();
        public Vector2 Velocity => _velocity;

        public MovementSettings Settings => settings;
        public bool IsGrounded => _grounded;
        public bool IsMovementEnabled
        {
            get => movementEnabled;
            set => movementEnabled = value;
        }

        public float KeyWidth => settings != null ? settings.KeyWidth : 2f;
        public float KeyHeight => settings != null ? settings.KeyHeight : 1.2f;

        /// <summary>Dev 5 calls this (or writes Mods directly).</summary>
        public void ApplyZoneModifiers(float topSpeedMult, float accelMult, float takeoffDelay, float postLandSquat)
        {
            Mods.TopSpeedMult = topSpeedMult;
            Mods.AccelMult = accelMult;
            Mods.TakeoffDelay = takeoffDelay;
            Mods.PostLandSquat = postLandSquat;
        }

        public void SetSettings(MovementSettings value)
        {
            settings = value;
            EnsureRefs();
            ApplyKeySize();
        }

        public void ResetMotor(Vector3 worldPosition, int startingFloor = 0)
        {
            EnsureRefs();
            transform.position = worldPosition;
            _velocity = Vector2.zero;
            _grounded = true;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _pendingTakeoff = 0f;
            _squatTimer = 0f;
            _squashTimer = 0f;
            _lastLandedFloor = startingFloor;
            Mods.ResetToNeutral();
            ApplyKeySize();
            ApplyVisualScale(1f, 1f);
        }

        void Awake()
        {
            EnsureRefs();
            _col.isTrigger = false;
            _platformFilter = new ContactFilter2D
            {
                useTriggers = true,
                useLayerMask = true,
                layerMask = platformMask,
                useDepth = false
            };
            ApplyKeySize();
        }

        void EnsureRefs()
        {
            if (_input == null) _input = GetComponent<PlayerRunInput>();
            if (_col == null) _col = GetComponent<BoxCollider2D>();
        }

        void ApplyKeySize()
        {
            if (settings == null) return;
            EnsureRefs();
            // Collider in local space; transform scale sets world size.
            transform.localScale = new Vector3(KeyWidth, KeyHeight, 1f);
            if (_col != null)
            {
                _col.size = Vector2.one;
                _col.offset = Vector2.zero;
            }
        }

        void Update()
        {
            if (!movementEnabled || settings == null) return;

            float dt = Time.deltaTime;

            if (_input.JumpPressedThisFrame)
                _jumpBufferTimer = settings.JumpBuffer;
            else
                _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);

            if (_squatTimer > 0f)
            {
                _squatTimer -= dt;
                _velocity.x = 0f;
            }
            else
            {
                ApplyHorizontal(_input.MoveAxis, dt);
            }

            if (_pendingTakeoff > 0f)
            {
                _pendingTakeoff -= dt;
                if (_pendingTakeoff <= 0f)
                    ExecuteJump();
            }
            else if (_jumpBufferTimer > 0f && CanJump() && _squatTimer <= 0f)
            {
                BeginJump();
            }

            ApplyGravity(dt);
            Integrate(dt);
            ResolveLanding();
            UpdateCoyote(dt);
            UpdateSquash(dt);
            ClampInsidePlayfield();
        }

        bool CanJump() => _grounded || _coyoteTimer > 0f;

        void ApplyHorizontal(float axis, float dt)
        {
            float top = settings.TopSpeed * Mods.TopSpeedMult;
            float accel = (_grounded ? settings.Acceleration : settings.AirSteerAcceleration) * Mods.AccelMult;

            if (Mathf.Abs(axis) > 0.01f)
            {
                bool reversing = Mathf.Abs(_velocity.x) > 0.05f && Mathf.Sign(axis) != Mathf.Sign(_velocity.x);
                float rate = reversing ? settings.ReverseBleed : accel;
                _velocity.x = Mathf.MoveTowards(_velocity.x, axis * top, rate * dt);
            }
            else if (_grounded)
            {
                _velocity.x = Mathf.MoveTowards(_velocity.x, 0f, settings.Deceleration * dt);
            }
        }

        void BeginJump()
        {
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;

            if (Mods.TakeoffDelay > 0.0001f)
            {
                _pendingTakeoff = Mods.TakeoffDelay;
                PlayerGameplayEvents.RaiseSodaLateTakeoff();
            }
            else
            {
                ExecuteJump();
            }
        }

        void ExecuteJump()
        {
            float top = Mathf.Max(0.01f, settings.TopSpeed * Mods.TopSpeedMult);
            float speedRatio = Mathf.Clamp01(Mathf.Abs(_velocity.x) / top);
            _velocity.y = Mathf.Lerp(settings.MinJumpSpeed, settings.MaxJumpSpeed, speedRatio);
            _grounded = false;
            PlayerGameplayEvents.RaiseJumped();
        }

        void ApplyGravity(float dt)
        {
            if (_grounded) return;
            float g = settings.Gravity;
            if (_velocity.y < 0f) g *= settings.FallGravityMult;
            _velocity.y -= g * dt;
        }

        void Integrate(float dt)
        {
            var p = transform.position;
            p.x += _velocity.x * dt;
            p.y += _velocity.y * dt;
            transform.position = p;
        }

        void ClampInsidePlayfield()
        {
            float halfField = settings.PlayfieldWidth * 0.5f;
            float halfKey = KeyWidth * 0.5f;
            var p = transform.position;
            p.x = Mathf.Clamp(p.x, -halfField + halfKey, halfField - halfKey);
            transform.position = p;
        }

        void ResolveLanding()
        {
            // Landing = any overlap with a platform while not moving upward.
            Bounds b = _col.bounds;
            _platformFilter.layerMask = platformMask;
            int count = Physics2D.OverlapBox(
                b.center,
                b.size,
                0f,
                _platformFilter,
                _overlapHits);

            PlatformFloorMarker best = null;
            float bestTop = float.NegativeInfinity;

            for (int i = 0; i < count; i++)
            {
                var hit = _overlapHits[i];
                if (hit == null || hit == _col) continue;

                var marker = hit.GetComponent<PlatformFloorMarker>();
                if (marker == null) continue;

                float top = hit.bounds.max.y;
                if (top > bestTop)
                {
                    bestTop = top;
                    best = marker;
                }
            }

            bool overlapping = best != null;
            bool wantLand = overlapping && _velocity.y <= 0.01f;

            if (wantLand)
            {
                bool wasGrounded = _grounded;
                float feet = transform.position.y - KeyHeight * 0.5f;
                // Snap up onto platform if we sank into it; allow generous overlap.
                if (feet < bestTop)
                {
                    var p = transform.position;
                    p.y = bestTop + KeyHeight * 0.5f;
                    transform.position = p;
                }

                if (_velocity.y < 0f) _velocity.y = 0f;
                _grounded = true;

                if (!wasGrounded)
                    OnLanded(best.FloorIndex);
            }
            else if (!overlapping)
            {
                _grounded = false;
            }
            else
            {
                // Overlapping while going up — jump-through; stay airborne.
                _grounded = false;
            }
        }

        void OnLanded(int floorIndex)
        {
            _squashTimer = settings.LandSquashDuration;
            PlayerGameplayEvents.RaiseLanded();

            if (Mods.PostLandSquat > 0.0001f)
            {
                _squatTimer = Mods.PostLandSquat;
                PlayerGameplayEvents.RaiseCrumbSquatStarted();
            }

            if (_lastLandedFloor >= 0)
            {
                int skipped = floorIndex - _lastLandedFloor;
                if (skipped >= 2)
                {
                    string word = PlayerGameplayEvents.BarkWordForSkip(skipped);
                    PlayerGameplayEvents.RaiseComboBark(skipped, transform.position, word);
                }
            }

            _lastLandedFloor = floorIndex;
        }

        void UpdateCoyote(float dt)
        {
            if (_grounded)
                _coyoteTimer = settings.CoyoteTime;
            else
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);
        }

        void UpdateSquash(float dt)
        {
            if (settings == null) return;

            if (_squashTimer <= 0f)
            {
                ApplyVisualScale(1f, 1f);
                return;
            }

            _squashTimer -= dt;
            float t = Mathf.Clamp01(_squashTimer / Mathf.Max(0.0001f, settings.LandSquashDuration));
            float squash = 1f - settings.LandSquashAmount * t;
            float stretch = 1f + settings.LandSquashAmount * 0.5f * t;
            ApplyVisualScale(stretch, squash);
        }

        void ApplyVisualScale(float xMul, float yMul)
        {
            transform.localScale = new Vector3(KeyWidth * xMul, KeyHeight * yMul, 1f);
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (settings != null && Application.isPlaying == false)
            {
                // Preview size in editor when possible.
            }
        }
#endif
    }
}
