using UnityEngine;

/// <summary>
/// Drives the player's animation from PlayerMovement. Two modes (tick the box):
///
///  Use Animator = OFF  ->  "Sprite Frames" mode. No Animator needed: drag your sprites into
///                          the Idle / Run / Jump / Fall lists and the script flips through them.
///                          Run animation speeds up the faster you move.
///
///  Use Animator = ON   ->  Sends parameters to your Animator Controller:
///                            float  Speed      (absolute horizontal speed)
///                            float  VelocityY
///                            bool   Grounded
///                            trigger WallBounce
///                          Make Idle / Run / Jump / Fall states and transition with those.
///
/// Both modes flip the sprite to match the facing direction (SpriteRenderer.flipX), so the
/// Hair2D "Facing Source" can point at the same SpriteRenderer.
///
/// Put this on the player, next to PlayerMovement.
/// </summary>
[RequireComponent(typeof(PlayerMovement))]
public class PlayerAnimation : MonoBehaviour
{
    [Header("Common")]
    public SpriteRenderer spriteRenderer;
    public bool spriteFacesRight = true;   // untick if your art is drawn facing LEFT
    public float runThreshold = 0.5f;      // horizontal speed above this counts as running

    [Header("Mode")]
    public bool useAnimator = false;
    public Animator animator;              // Animator mode only

    [Header("Sprite Frames mode")]
    public Sprite[] idleFrames;
    public Sprite[] runFrames;
    public Sprite[] jumpFrames;            // rising
    public Sprite[] fallFrames;            // falling (falls back to jump frames if empty)
    public float idleFps = 4f;
    public float runFps = 10f;             // base frame rate at maxSpeed
    public bool scaleRunFpsWithSpeed = true;
    public float airFps = 8f;

    PlayerMovement move;
    Rigidbody2D rb;

    Sprite[] currentSet;
    float frameTimer;
    int frameIndex;

    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int VelYId = Animator.StringToHash("VelocityY");
    static readonly int GroundedId = Animator.StringToHash("Grounded");
    static readonly int BounceId = Animator.StringToHash("WallBounce");

    Vector2 Vel
    {
        get
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }
    }

    void Awake()
    {
        move = GetComponent<PlayerMovement>();
        rb = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (useAnimator && animator == null) animator = GetComponentInChildren<Animator>();
    }

    void OnEnable()
    {
        move.OnWallBounce += HandleBounce;
    }

    void OnDisable()
    {
        move.OnWallBounce -= HandleBounce;
    }

    void HandleBounce(Vector2 normal)
    {
        if (useAnimator && animator != null) animator.SetTrigger(BounceId);
    }

    void LateUpdate()
    {
        // facing
        if (spriteRenderer != null)
            spriteRenderer.flipX = spriteFacesRight ? !move.FacingRight : move.FacingRight;

        Vector2 v = Vel;

        if (useAnimator)
        {
            if (animator == null) return;
            animator.SetFloat(SpeedId, Mathf.Abs(v.x));
            animator.SetFloat(VelYId, v.y);
            animator.SetBool(GroundedId, move.IsGrounded);
            return;
        }

        AnimateFrames(v);
    }

    void AnimateFrames(Vector2 v)
    {
        Sprite[] set;
        float fps;

        if (!move.IsGrounded)
        {
            bool rising = v.y > 0f;
            set = rising ? jumpFrames : (fallFrames != null && fallFrames.Length > 0 ? fallFrames : jumpFrames);
            fps = airFps;
        }
        else if (Mathf.Abs(v.x) > runThreshold)
        {
            set = runFrames;
            fps = scaleRunFpsWithSpeed
                ? runFps * Mathf.Clamp(Mathf.Abs(v.x) / Mathf.Max(0.01f, move.maxSpeed), 0.5f, 1.8f)
                : runFps;
        }
        else
        {
            set = idleFrames;
            fps = idleFps;
        }

        if (set == null || set.Length == 0 || spriteRenderer == null) return;

        // switching state restarts the clip
        if (set != currentSet)
        {
            currentSet = set;
            frameIndex = 0;
            frameTimer = 0f;
        }

        frameTimer += Time.deltaTime * fps;
        while (frameTimer >= 1f)
        {
            frameTimer -= 1f;
            frameIndex++;
        }

        // air clips hold their last frame instead of looping; ground clips loop
        if (move.IsGrounded)
            frameIndex %= set.Length;
        else
            frameIndex = Mathf.Min(frameIndex, set.Length - 1);

        spriteRenderer.sprite = set[frameIndex];
    }
}
