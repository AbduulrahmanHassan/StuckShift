using UnityEngine;
using StuckShift.Data;
using StuckShift.Shared;

namespace StuckShift.Player
{
    /// <summary>
    /// Dev 2 — Icy Tower movement. Owns run/jump/land feel only.
    ///
    /// Setup: root object holds PlayerMotor + PlayerRunInput + BoxCollider2D (no sprite).
    /// Put the SpriteRenderer on a child named "Visual" (or assign it) so squash never
    /// changes the collider.
    ///
    /// The root's Scale is set by you in the Inspector (match MovementSettings KeyWidth /
    /// KeyHeight). The collider is kept as a 1x1 box, so the root scale is the body size.
    /// Feet and width are read from the collider and scale, so landing always matches.
    /// </summary>
    [DefaultExecutionOrder(0)]
    [RequireComponent(typeof(PlayerRunInput))]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        const float GroundSkin = 0.05f;

        [SerializeField] MovementSettings settings;
        [SerializeField] LayerMask platformMask = ~0;
        [SerializeField] bool movementEnabled = true;
        [Tooltip("Child that holds the sprite. Squashed on landing; collider is never touched.")]
        [SerializeField] Transform visual;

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
        readonly Collider2D[] _overlapHits = new Collider2D[16];
        ContactFilter2D _platformFilter;

        public ZoneMovementModifiers Mods { get; } = new();
        public Vector2 Velocity => _velocity;

        public MovementSettings Settings => settings;
        public bool IsGrounded => _grounded;
        public int LastLandedFloor => _lastLandedFloor;
        public bool IsMovementEnabled
        {
            get => movementEnabled;
            set
            {
                if (movementEnabled == value) return;
                movementEnabled = value;

                // Input pressed just before a freeze (e.g. the gamble countdown) must not fire
                // when movement comes back: drop the buffered jump and any pending soda takeoff.
                ClearBufferedInput();
            }
        }

        /// <summary>Forget any jump that was pressed but not executed yet.</summary>
        public void ClearBufferedInput()
        {
            _jumpBufferTimer = 0f;
            _pendingTakeoff = 0f;
        }

        public float KeyWidth => settings != null ? settings.KeyWidth : 1f;
        public float KeyHeight => settings != null ? settings.KeyHeight : 1f;

        /// <summary>Distance from the root position down to the bottom of the collider.</summary>
        float FeetToCenter =>
            (_col.size.y * 0.5f - _col.offset.y) * Mathf.Abs(transform.lossyScale.y);

        /// <summary>Real world width of the collider.</summary>
        float BodyWidth =>
            _col.size.x * Mathf.Abs(transform.lossyScale.x);

        float FeetY => transform.position.y - FeetToCenter;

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

        public void SetVisual(Transform value)
        {
            visual = value;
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
            if (visual == null)
            {
                Transform found = transform.Find("Visual");
                if (found != null) visual = found;
            }
        }

        void ApplyKeySize()
{
    // Intentionally empty: collider size/offset and root scale are set in the Inspector.
}

        void Update()
        {
            if (!movementEnabled || settings == null) return;

            float dt = Time.deltaTime;

            // --- Jump buffer ---
            if (_input.JumpPressedThisFrame)
                _jumpBufferTimer = settings.JumpBuffer;
            else
                _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);

            // --- Horizontal ---
            if (_squatTimer > 0f)
            {
                _squatTimer -= dt;
                _velocity.x = 0f;
            }
            else
            {
                ApplyHorizontal(_input.MoveAxis, dt);
            }

            // --- Takeoff ---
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

            // --- Vertical + move ---
            ApplyGravity(dt);

            float prevFeet = FeetY;
            Integrate(dt);
            ClampInsidePlayfield();
            ResolveLanding(prevFeet);

            UpdateCoyote(dt);
            UpdateSquash(dt);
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
            // Airborne with no input: keep momentum (Icy Tower).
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
            float baseTop = Mathf.Max(0.01f, settings.TopSpeed);
            float speedRatio = Mathf.Clamp(Mathf.Abs(_velocity.x) / baseTop, 0f, Mathf.Max(1f, Mods.TopSpeedMult));

            float height = Mathf.LerpUnclamped(settings.MinJumpHeight, settings.MaxJumpHeight, speedRatio);
            _velocity.y = settings.JumpSpeedForHeight(height);

            _grounded = false;
            _coyoteTimer = 0f;      // prevents a second (air) jump after delayed takeoff
            _jumpBufferTimer = 0f;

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
            float limit = settings.PlayfieldWidth * 0.5f - BodyWidth * 0.5f;
            var p = transform.position;

            if (p.x < -limit)
            {
                p.x = -limit;
                if (_velocity.x < 0f) _velocity.x = -_velocity.x * settings.WallBounce;
            }
            else if (p.x > limit)
            {
                p.x = limit;
                if (_velocity.x > 0f) _velocity.x = -_velocity.x * settings.WallBounce;
            }

            transform.position = p;
        }

        /// <summary>
        /// One-way, swept landing. You land on a platform only if you were above its
        /// surface last frame (within LandTolerance) and you are not moving upward.
        /// Jumping up through platforms and brushing past their sides never snaps you.
        /// </summary>
        void ResolveLanding(float prevFeet)
        {
            if (_velocity.y > 0f)
            {
                _grounded = false;
                return;
            }

            Vector3 p = transform.position;
            float feet = p.y - FeetToCenter;

            // Probe covers the whole distance travelled this frame plus a small skin.
            float probeBottom = feet - GroundSkin;
            float probeTop = Mathf.Max(prevFeet, feet);

            _platformFilter.layerMask = platformMask;
            int count = Physics2D.OverlapBox(
                new Vector2(p.x, (probeBottom + probeTop) * 0.5f),
                new Vector2(BodyWidth * 0.98f, probeTop - probeBottom),
                0f,
                _platformFilter,
                _overlapHits);

            PlatformFloorMarker best = null;
            float bestTop = float.NegativeInfinity;

            for (int i = 0; i < count; i++)
            {
                Collider2D hit = _overlapHits[i];
                if (hit == null || hit == _col) continue;
                if (!hit.TryGetComponent(out PlatformFloorMarker marker)) continue;

                float surface = hit.bounds.max.y;

                // We were below this platform's surface: pass through it.
                if (prevFeet < surface - settings.LandTolerance) continue;

                if (surface > bestTop)
                {
                    bestTop = surface;
                    best = marker;
                }
            }

            if (best == null)
            {
                _grounded = false;
                return;
            }

            bool wasGrounded = _grounded;

            p.y = bestTop + FeetToCenter;
            transform.position = p;

            _velocity.y = 0f;
            _grounded = true;

            if (!wasGrounded)
                OnLanded(best.FloorIndex);
        }

        void OnLanded(int floorIndex)
        {
            
            int previousFloor = _lastLandedFloor;
            _lastLandedFloor = floorIndex;

            _squashTimer = settings.LandSquashDuration;
            PlayerGameplayEvents.RaiseLanded();

            if (Mods.PostLandSquat > 0.0001f)
            {
                _squatTimer = Mods.PostLandSquat;
                PlayerGameplayEvents.RaiseCrumbSquatStarted();
            }

            if (previousFloor >= 0)
            {
                int skipped = floorIndex - previousFloor;
                if (skipped >= 2)
                {
                    string word = PlayerGameplayEvents.BarkWordForSkip(skipped);
                    PlayerGameplayEvents.RaiseComboBark(skipped, transform.position, word);
                }
            }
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

        /// <summary>Visual only. Keeps the feet planted. Collider is untouched.</summary>
        void ApplyVisualScale(float xMul, float yMul)
        {
            if (visual == null) return;
            visual.localScale = new Vector3(xMul, yMul, 1f);
            visual.localPosition = new Vector3(0f, -0.5f * (1f - yMul), 0f);
        }
    }
}