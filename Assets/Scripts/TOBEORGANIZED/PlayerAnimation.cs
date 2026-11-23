using UnityEngine;
using StuckShift.Player;

/// <summary>
/// Drives the player's animation from PlayerMotor. Two modes (tick the box):
///
///  Use Animator = OFF  ->  "Sprite Frames" mode. No Animator needed: drag your sprites into
///                          the Idle / Run / Jump / Fall lists and the script flips through them.
///                          Run animation speeds up the faster you move.
///
///  Use Animator = ON   ->  Sends parameters to your Animator Controller:
///                            float  Speed      (absolute horizontal speed)
///                            float  VelocityY
///                            bool   Grounded
///                          Make Idle / Run / Jump / Fall states and transition with those.
///
/// Both modes flip the sprite to match the facing direction (SpriteRenderer.flipX).
///
/// Put this on the player root, next to PlayerMotor. The SpriteRenderer (and Animator,
/// if used) should live on the child named "Visual".
/// Do NOT key Scale or Position on Visual in your clips: PlayerMotor drives those
/// for the landing squash.
/// </summary>
[RequireComponent(typeof(PlayerMotor))]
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
    public float runFps = 10f;             // base frame rate at top speed
    public bool scaleRunFpsWithSpeed = true;
    public float airFps = 8f;

    PlayerMotor move;
    bool facingRight = true;

    Sprite[] currentSet;
    float frameTimer;
    int frameIndex;

    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int VelYId = Animator.StringToHash("VelocityY");
    static readonly int GroundedId = Animator.StringToHash("Grounded");

    void Awake()
    {
        move = GetComponent<PlayerMotor>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (useAnimator && animator == null) animator = GetComponentInChildren<Animator>();
    }

    void LateUpdate()
    {
        Vector2 v = move.Velocity;

        // facing (only changes while actually moving, so it holds when you stop)
        if (Mathf.Abs(v.x) > 0.05f)
            facingRight = v.x > 0f;

        if (spriteRenderer != null)
            spriteRenderer.flipX = spriteFacesRight ? !facingRight : facingRight;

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

            float topSpeed = move.Settings != null ? move.Settings.TopSpeed : 1f;
            fps = scaleRunFpsWithSpeed
                ? runFps * Mathf.Clamp(Mathf.Abs(v.x) / Mathf.Max(0.01f, topSpeed), 0.5f, 1.8f)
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
