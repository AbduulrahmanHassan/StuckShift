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

    [Header("Simple scale effect (optional)")]
    [Tooltip("A quick scale change on hover / press, in case you want it on top of (or instead of) the animation.")]
    [SerializeField] private bool useScale = false;
    [SerializeField] private float hoverScale = 1.08f;
    [SerializeField] private float pressedScale = 0.94f;
    [SerializeField] private float scaleSpeed = 18f;

    private Selectable selectable;
    private int hoverHash, pressedHash, triggerHash;
    private bool hasHover, hasPressed, hasTrigger;

    private bool hovered;
    private bool pressed;
    private Vector3 baseScale;

    private bool Interactable => selectable == null || selectable.interactable;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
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

        Debug.LogWarning(
            $"UIButtonFX on '{name}': Animator has no {type} parameter named '{paramName}'.", this);
        return false;
    }

    private void OnDisable()
    {
        // If the menu panel is closed while hovered, don't come back in a stuck state.
        hovered = false;
        pressed = false;
        transform.localScale = baseScale;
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
        if (!Interactable) return;
        SetPressed(true);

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
