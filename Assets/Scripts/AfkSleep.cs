using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Put on the player character in the main menu.
/// After `secondsUntilSleep` with no mouse movement / clicks / key presses
/// the character falls asleep. Any input wakes them up.
///
/// Animator setup (on the same object or assigned below):
///   - Bool parameter  "Sleeping"   -> true = sleep animation, false = idle
///   - Optional Trigger "FallAsleep" -> for a one-shot "nodding off" transition
///   - Optional Trigger "WakeUp"     -> for a one-shot "startled awake" transition
/// Missing parameters are simply skipped.
/// </summary>
public class AfkSleep : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float secondsUntilSleep = 8f;
    [Tooltip("Pixels the mouse must move in a frame to count as activity.")]
    [SerializeField] private float mouseMoveThreshold = 1f;

    [Header("Optional")]
    [Tooltip("e.g. a 'Zzz' particle system or sprite. Enabled while sleeping.")]
    [SerializeField] private GameObject zzzObject;

    public UnityEvent onFallAsleep;
    public UnityEvent onWakeUp;

    public bool IsSleeping { get; private set; }

    private float idleTimer;
    private Vector2 lastMousePos;

    private static readonly int SleepingHash = Animator.StringToHash("Sleeping");
    private static readonly int FallAsleepHash = Animator.StringToHash("FallAsleep");
    private static readonly int WakeUpHash = Animator.StringToHash("WakeUp");

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator == null)
            Debug.LogWarning("AfkSleep: no Animator found on the player or its children.", this);
        else
        {
            animator.updateMode = AnimatorUpdateMode.UnscaledTime; // keeps animating if timeScale is 0
            if (animator.runtimeAnimatorController == null)
                Debug.LogWarning("AfkSleep: the Animator has no Controller assigned.", animator);
            else
            {
                if (!HasParam(SleepingHash))
                    Debug.LogWarning("AfkSleep: Animator has no Bool parameter named exactly 'Sleeping'.", animator);
            }
        }
        if (zzzObject != null) zzzObject.SetActive(false);
        lastMousePos = GetMousePosition();
    }

    private void Update()
    {
        if (DetectActivity())
        {
            idleTimer = 0f;
            if (IsSleeping) WakeUp();
        }
        else if (!IsSleeping)
        {
            idleTimer += Time.unscaledDeltaTime;
            if (idleTimer >= secondsUntilSleep) FallAsleep();
        }
    }

    private void FallAsleep()
    {
        IsSleeping = true;
        Debug.Log("AfkSleep: fell asleep", this);
        SetTrigger(FallAsleepHash);
        SetBool(SleepingHash, true);
        if (zzzObject != null) zzzObject.SetActive(true);
        onFallAsleep?.Invoke();
    }

    private void WakeUp()
    {
        IsSleeping = false;
        SetBool(SleepingHash, false);
        SetTrigger(WakeUpHash);
        if (zzzObject != null) zzzObject.SetActive(false);
        onWakeUp?.Invoke();
    }

    // ---------- input (works with old Input Manager and new Input System) ----------

    private bool DetectActivity()
    {
        Vector2 mouse = GetMousePosition();
        bool moved = (mouse - lastMousePos).sqrMagnitude > mouseMoveThreshold * mouseMoveThreshold;
        lastMousePos = mouse;

#if ENABLE_INPUT_SYSTEM
        bool pressed = (Keyboard.current != null && Keyboard.current.anyKey.isPressed)
                    || (Mouse.current != null && (Mouse.current.leftButton.isPressed
                                               || Mouse.current.rightButton.isPressed
                                               || Mouse.current.scroll.ReadValue() != Vector2.zero));
#else
        bool pressed = Input.anyKey || Input.GetAxis("Mouse ScrollWheel") != 0f;
#endif
        return moved || pressed;
    }

    private static Vector2 GetMousePosition()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }

    // ---------- animator helpers (skip params that don't exist) ----------

    private void SetBool(int hash, bool v)
    {
        if (animator != null && HasParam(hash)) animator.SetBool(hash, v);
    }

    private void SetTrigger(int hash)
    {
        if (animator != null && HasParam(hash)) animator.SetTrigger(hash);
    }

    private bool HasParam(int hash)
    {
        foreach (var p in animator.parameters)
            if (p.nameHash == hash) return true;
        return false;
    }
}
