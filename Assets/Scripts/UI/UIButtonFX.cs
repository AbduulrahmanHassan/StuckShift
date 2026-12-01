using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hover / press animation + sounds for a UI button. Put it on the same object as your Button.
///
/// Animation: drives YOUR Animator through a bool for hover and a bool (and/or trigger) for press.
/// Leave a name empty to skip it. If your Button already uses Transition = Animator
/// (Normal / Highlighted / Pressed triggers), you do not need the animation part: clear the
/// names below and use this only for sounds.
///
/// Sounds: one clip for hover, one for press. Plays through an AudioSource on this object
/// (added automatically).
///
/// Click delay: with "Wait For Animation" on, the Button's OnClick runs only after the press
/// animation has finished, so scene loads / panel switches don't cut the animation off.
/// Listeners added in any Awake are delayed too; code that runs later should use AddClickListener.
/// </summary>
[DisallowMultipleComponent]
public class UIButtonFX : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    [Header("Animation (your Animator)")]
    [Tooltip("Found automatically on this object or its children if empty.")]
    [SerializeField] private Animator animator;
    [Tooltip("Bool parameter set true while the pointer is over the button. Empty = skip.")]
    [SerializeField] private string hoverBool = "Hover";
    [Tooltip("Bool parameter set true while the button is held down. Empty = skip.")]
    [SerializeField] private string pressedBool = "Pressed";
    [Tooltip("Trigger fired once on press (for a one-shot press animation). Empty = skip.")]
    [SerializeField] private string pressTrigger = "";
    [Tooltip("Also treat keyboard / gamepad selection as hover. Leave off if clicks leave the button looking stuck.")]
    [SerializeField] private bool hoverOnSelect = false;

    [Header("Sounds")]
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip pressClip;
    [SerializeField, Range(0f, 1f)] private float hoverVolume = 0.7f;
    [SerializeField, Range(0f, 1f)] private float pressVolume = 1f;
    [Tooltip("Random pitch change per sound, e.g. 0.05 = plus or minus 5%. 0 = none.")]
    [SerializeField, Range(0f, 0.3f)] private float pitchVariation = 0.04f;
    [Tooltip("Optional. Created automatically if empty.")]
    [SerializeField] private AudioSource audioSource;

    [Header("Click delay")]
    [Tooltip("Run the button's OnClick only after the press animation has finished playing.")]
    [SerializeField] private bool waitForAnimation = true;
    [Tooltip("Minimum wait before OnClick runs, in seconds (real time). Also used when there is no Animator.")]
    [SerializeField, Min(0f)] private float minClickDelay = 0f;
    [Tooltip("Safety cap so a looping / stuck animation never blocks the click forever.")]
    [SerializeField, Min(0.05f)] private float maxClickDelay = 1.5f;

    [Header("Simple scale effect (optional)")]
    [Tooltip("A quick scale change on hover / press, in case you want it on top of (or instead of) the animation.")]
    [SerializeField] private bool useScale = false;
    [SerializeField] private float hoverScale = 1.08f;
    [SerializeField] private float pressedScale = 0.94f;
    [SerializeField] private float scaleSpeed = 18f;

    private Selectable selectable;
    private Button button;
    private int hoverHash, pressedHash, triggerHash;
    private bool hasHover, hasPressed, hasTrigger;

    private bool hovered;
    private bool pressed;
    private Vector3 baseScale;

    // The button's real OnClick (inspector + code listeners). The Button itself only calls our relay.
    private Button.ButtonClickedEvent deferredClick;
    private Coroutine pendingClick;
    private bool pressedByPointer;
    private int idleStateHash;
    private bool idleCaptured;

    private bool Interactable => selectable == null || selectable.interactable;

    /// <summary>True while a click is waiting for the press animation to finish.</summary>
    public bool IsClickPending => pendingClick != null;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
        button = selectable as Button;
        baseScale = transform.localScale;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            animator.updateMode = AnimatorUpdateMode.UnscaledTime; // keeps working if timeScale is 0

            hoverHash = Animator.StringToHash(hoverBool);
            pressedHash = Animator.StringToHash(pressedBool);
            triggerHash = Animator.StringToHash(pressTrigger);

            hasHover = ParamExists(hoverBool, hoverHash, AnimatorControllerParameterType.Bool);
            hasPressed = ParamExists(pressedBool, pressedHash, AnimatorControllerParameterType.Bool);
            hasTrigger = ParamExists(pressTrigger, triggerHash, AnimatorControllerParameterType.Trigger);
        }

        if ((hoverClip != null || pressClip != null) && audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();

            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f; // 2D sound
        }
    }

    private bool ParamExists(string paramName, int hash, AnimatorControllerParameterType type)
    {
        if (string.IsNullOrEmpty(paramName) || animator.runtimeAnimatorController == null)
            return false;

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.nameHash == hash && p.type == type)
                return true;
        }

        // Not every button animator has every parameter (e.g. no hover state): just skip it.
        return false;
    }

    // Start runs after every Awake in the scene, so listeners that other scripts add in their
    // Awake (MainMenu, PauseMenuController...) are already on onClick and move over with it.
    private void Start()
    {
        CaptureIdleState();

        if (!waitForAnimation || button == null)
            return;

        deferredClick = button.onClick;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(OnButtonClicked);
    }

    private void OnDestroy()
    {
        // Give the real event back so nobody holding a reference to the Button is surprised.
        if (button != null && deferredClick != null)
            button.onClick = deferredClick;
    }

    private void OnDisable()
    {
        // If the menu panel is closed while hovered, don't come back in a stuck state.
        hovered = false;
        pressed = false;
        pressedByPointer = false;
        transform.localScale = baseScale;

        // The button was hidden (or the scene unloaded) mid-animation: drop the waiting click.
        pendingClick = null;
    }

    /// <summary>
    /// Adds a listener to the button's real click event (the one that waits for the animation).
    /// Use this instead of button.onClick.AddListener for code that runs after Start.
    /// </summary>
    public void AddClickListener(UnityEngine.Events.UnityAction action)
    {
        if (deferredClick != null) deferredClick.AddListener(action);
        else if (button != null) button.onClick.AddListener(action);
    }

    private void OnButtonClicked()
    {
        if (pendingClick != null)
            return; // ignore double clicks while the animation plays

        if (!isActiveAndEnabled)
        {
            deferredClick?.Invoke();
            return;
        }

        pendingClick = StartCoroutine(InvokeAfterAnimation());
    }

    private System.Collections.IEnumerator InvokeAfterAnimation()
    {
        // Keyboard / gamepad Submit never sends PointerDown: play the press animation ourselves.
        bool pulsedPress = false;
        if (!pressedByPointer)
        {
            SetPressed(true);
            if (hasTrigger) animator.SetTrigger(triggerHash);
            Play(pressClip, pressVolume);
            pulsedPress = true;
        }
        pressedByPointer = false;

        float elapsed = 0f;

        // Let the Animator pick up the parameter change and enter the press state.
        yield return null;
        elapsed += Time.unscaledDeltaTime;

        if (pulsedPress)
            SetPressed(false);

        if (animator != null && (hasPressed || hasTrigger))
        {
            while (elapsed < maxClickDelay && animator != null && animator.isActiveAndEnabled
                   && IsPressAnimationPlaying())
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
        }

        while (elapsed < minClickDelay)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        pendingClick = null;
        deferredClick?.Invoke();
    }

    private bool IsPressAnimationPlaying()
    {
        if (animator.IsInTransition(0))
            return true;

        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        if (idleCaptured && info.shortNameHash == idleStateHash)
            return false; // back on the resting state: animation done

        return info.normalizedTime < 1f; // one full play of the press clip
    }

    private void CaptureIdleState()
    {
        if (idleCaptured || animator == null || !animator.isActiveAndEnabled
            || animator.runtimeAnimatorController == null)
            return;

        idleStateHash = animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
        idleCaptured = true;
    }

    private void Update()
    {
        if (!useScale)
            return;

        float target = !Interactable ? 1f : pressed ? pressedScale : hovered ? hoverScale : 1f;
        Vector3 goal = baseScale * target;
        float t = 1f - Mathf.Exp(-scaleSpeed * Time.unscaledDeltaTime);
        transform.localScale = Vector3.Lerp(transform.localScale, goal, t);
    }

    // ---------------------------------------------------------------- pointer events

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!Interactable) return;
        SetHover(true);
        Play(hoverClip, hoverVolume);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHover(false);
        SetPressed(false); // dragged off the button while holding
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!Interactable || pendingClick != null) return;
        CaptureIdleState();
        SetPressed(true);
        pressedByPointer = true;

        if (hasTrigger)
            animator.SetTrigger(triggerHash);

        Play(pressClip, pressVolume);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        SetPressed(false);
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (!hoverOnSelect || !Interactable) return;
        SetHover(true);
        Play(hoverClip, hoverVolume);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        if (!hoverOnSelect) return;
        SetHover(false);
    }

    // ---------------------------------------------------------------- helpers

    private void SetHover(bool value)
    {
        hovered = value;
        if (hasHover && animator != null && animator.isActiveAndEnabled)
            animator.SetBool(hoverHash, value);
    }

    private void SetPressed(bool value)
    {
        pressed = value;
        if (hasPressed && animator != null && animator.isActiveAndEnabled)
            animator.SetBool(pressedHash, value);
    }

    private void Play(AudioClip clip, float volume)
    {
        if (clip == null || audioSource == null)
            return;

        audioSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        audioSource.PlayOneShot(clip, volume * AudioManager.SfxGain); // follows the SFX volume slider
    }
}
