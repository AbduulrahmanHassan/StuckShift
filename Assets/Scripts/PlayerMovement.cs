using System;
using UnityEngine;

/// <summary>
/// 2D platformer movement with Icy Tower-style momentum:
///  - Run with acceleration / friction (you slide a bit, you don't stop on a dime).
///  - Jump height grows with your horizontal speed (the Icy Tower trick).
///  - Slam into a wall at speed and you BOUNCE off it, keeping most of your speed.
///    Press jump just before / during the hit for a bonus upward launch.
///  - Coyote time, jump buffering and variable jump height for good feel.
///
/// Setup:
///  1. Player object: Rigidbody2D (Dynamic, Freeze Rotation Z), a Collider2D, this script.
///  2. Put floors and walls on a layer and assign that layer to "Ground Layer".
///  3. Input uses the legacy Input Manager: "Horizontal" axis and "Jump" button (defaults in a new project).
///     If your project uses ONLY the new Input System, set Active Input Handling to "Both"
///     in Project Settings > Player, or swap the three Input.* calls in ReadInput().
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Run")]
    public float maxSpeed = 9f;
    public float groundAccel = 70f;
    public float groundDecel = 40f;        // lower = more slide (icy feel)
    public float turnAccel = 110f;         // when pushing against your current direction
    public float airAccel = 45f;
    public float airDrag = 4f;             // slow drift to a stop in the air with no input
    public float overspeedDecel = 6f;      // how fast bounce speed above maxSpeed bleeds off

    [Header("Jump")]
    public float jumpVelocity = 13f;
    public float speedJumpBonus = 0.9f;    // extra jump velocity per unit of horizontal speed
    [Range(0.1f, 1f)] public float jumpCutMultiplier = 0.5f; // release early = shorter jump
    public float coyoteTime = 0.1f;
    public float jumpBufferTime = 0.12f;

    [Header("Gravity")]
    public float gravityScale = 3.5f;
    public float fallGravityScale = 5f;
    public float maxFallSpeed = 25f;

    [Header("Wall Bounce")]
    public bool enableWallBounce = true;
    public float minBounceSpeed = 4f;      // below this you just bump the wall
    [Range(0f, 1.5f)] public float bounceRetention = 0.9f; // fraction of speed kept (can exceed 1 for extra juice)
    public float minBounceOutSpeed = 6f;   // always leave the wall at least this fast
    public float bounceUpBoost = 0f;       // free upward pop on every bounce
    public float bounceJumpBoost = 6f;     // extra upward launch if jump was pressed (buffered) at the wall
    public float bounceControlLock = 0.1f; // seconds of no horizontal input after a bounce

    [Header("Ground Check")]
    public LayerMask groundLayer;
    public float groundCheckDepth = 0.06f;

    // --- readable state (e.g. for animation / hair) ---
    public bool IsGrounded { get; private set; }
    public bool FacingRight { get; private set; } = true;
    public event Action<Vector2> OnWallBounce; // passes the wall normal

    Rigidbody2D rb;
    Collider2D col;
    float inputX;
    float coyoteTimer;
    float jumpBufferTimer;
    float bounceLockTimer;
    bool jumpReleased;
    float lastVelX;

    // Unity 6 renamed Rigidbody2D.velocity to linearVelocity
    Vector2 Vel
    {
#if UNITY_6000_0_OR_NEWER
        get => rb.linearVelocity;
        set => rb.linearVelocity = value;
#else
        get => rb.velocity;
        set => rb.velocity = value;
#endif
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        // frictionless so you never stick to walls
        if (col.sharedMaterial == null)
        {
            var mat = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };
            col.sharedMaterial = mat;
        }
    }

    void Update()
    {
        ReadInput();
    }

    void ReadInput()
    {
        inputX = Input.GetAxisRaw("Horizontal");

        if (Input.GetButtonDown("Jump"))
        {
            jumpBufferTimer = jumpBufferTime;
            jumpReleased = false;
        }
        if (Input.GetButtonUp("Jump"))
            jumpReleased = true;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        UpdateGrounded();
        coyoteTimer = IsGrounded ? coyoteTime : coyoteTimer - dt;
        jumpBufferTimer -= dt;
        bounceLockTimer -= dt;

        Vector2 v = Vel;

        // record speed BEFORE the physics step so a wall hit can read the incoming speed
        lastVelX = v.x;

        // --- horizontal ---
        if (bounceLockTimer <= 0f)
            v.x = ApplyHorizontal(v.x, dt);

        if (Mathf.Abs(inputX) > 0.01f)
            FacingRight = inputX > 0f;

        // --- jump ---
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            v.y = jumpVelocity + Mathf.Abs(v.x) * speedJumpBonus;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
        }

        // variable jump height
        if (jumpReleased && v.y > 0f)
        {
            v.y *= jumpCutMultiplier;
            jumpReleased = false;
        }

        // --- gravity ---
        rb.gravityScale = v.y < 0f ? fallGravityScale : gravityScale;
        if (v.y < -maxFallSpeed) v.y = -maxFallSpeed;

        Vel = v;
    }

    float ApplyHorizontal(float vx, float dt)
    {
        bool hasInput = Mathf.Abs(inputX) > 0.01f;
        bool opposing = hasInput && Mathf.Abs(vx) > 0.1f && Mathf.Sign(inputX) != Mathf.Sign(vx);
        bool overspeed = Mathf.Abs(vx) > maxSpeed && hasInput && !opposing;

        float target = hasInput ? inputX * maxSpeed : 0f;
        float accel;

        if (overspeed)
            accel = overspeedDecel;                       // keep bounce momentum, bleed it slowly
        else if (IsGrounded)
            accel = hasInput ? (opposing ? turnAccel : groundAccel) : groundDecel;
        else
            accel = hasInput ? (opposing ? turnAccel : airAccel) : airDrag;

        return Mathf.MoveTowards(vx, target, accel * dt);
    }

    void UpdateGrounded()
    {
        Bounds b = col.bounds;
        Vector2 center = new Vector2(b.center.x, b.min.y - groundCheckDepth * 0.5f);
        Vector2 size = new Vector2(b.size.x * 0.9f, groundCheckDepth);
        IsGrounded = Physics2D.OverlapBox(center, size, 0f, groundLayer) != null;
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        if (!enableWallBounce || IsGrounded) return;

        for (int i = 0; i < c.contactCount; i++)
        {
            Vector2 n = c.GetContact(i).normal;
            if (Mathf.Abs(n.x) < 0.7f) continue;                    // not a wall
            if (Mathf.Sign(lastVelX) == Mathf.Sign(n.x)) continue;  // wasn't moving into it
            if (Mathf.Abs(lastVelX) < minBounceSpeed) continue;     // too slow to bounce

            float outSpeed = Mathf.Max(Mathf.Abs(lastVelX) * bounceRetention, minBounceOutSpeed);

            Vector2 v = Vel;
            v.x = Mathf.Sign(n.x) * outSpeed;
            v.y += bounceUpBoost;

            // jump pressed just before / on the hit = launch upward
            if (jumpBufferTimer > 0f)
            {
                v.y = Mathf.Max(v.y, jumpVelocity + Mathf.Abs(lastVelX) * speedJumpBonus + bounceJumpBoost);
                jumpBufferTimer = 0f;
            }

            Vel = v;
            bounceLockTimer = bounceControlLock;
            FacingRight = v.x > 0f;
            OnWallBounce?.Invoke(n);
            return;
        }
    }

    void OnDrawGizmosSelected()
    {
        var c = GetComponent<Collider2D>();
        if (c == null) return;
        Bounds b = c.bounds;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(new Vector3(b.center.x, b.min.y - groundCheckDepth * 0.5f, 0f),
                            new Vector3(b.size.x * 0.9f, groundCheckDepth, 0f));
    }
}
