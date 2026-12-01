using System.Collections;
using StuckShift.UI;
using TMPro;
using UnityEngine;

/// <summary>
/// Name field on the main menu. The typed name is saved and used when the game
/// submits the run to the leaderboard (LeaderboardStore.GetCurrentUsername()).
/// Put this on (or next to) a TMP_InputField.
/// A new player starts with an empty field; pressing Start without a name shows the warning text.
/// </summary>
public class PlayerNameInput : MonoBehaviour
{
    public const int MaxNameLength = 12;

    [SerializeField] private TMP_InputField inputField;
    [Tooltip("Optional: refreshed when the name changes so the player's row re-highlights.")]
    [SerializeField] private LeaderboardPanel leaderboardPanel;

    [Header("Missing name warning")]
    [Tooltip("Text shown when Start is pressed with no name. Hidden again as soon as the player types.")]
    [SerializeField] private TMP_Text warningText;
    [SerializeField] private string warningMessage = "Enter your name to start!";
    [Tooltip("Seconds the warning stays up (0 = until the player types).")]
    [SerializeField, Min(0f)] private float warningDuration = 2.5f;

    private Coroutine warningRoutine;

    public TMP_InputField InputField => inputField;

    /// <summary>True when the player has typed something.</summary>
    public bool HasName => inputField != null && !string.IsNullOrWhiteSpace(inputField.text);

    private void Awake()
    {
        if (inputField == null)
            inputField = GetComponentInChildren<TMP_InputField>(true);

        if (warningText != null)
            warningText.gameObject.SetActive(false);

        if (inputField == null)
        {
            Debug.LogWarning("PlayerNameInput: no TMP_InputField found.", this);
            return;
        }

        inputField.characterLimit = MaxNameLength;
        inputField.contentType = TMP_InputField.ContentType.Alphanumeric;
        inputField.lineType = TMP_InputField.LineType.SingleLine;

        // New players (or the old "Player" fallback) start with an empty field.
        string saved = LeaderboardStore.HasSavedUsername ? LeaderboardStore.GetCurrentUsername() : "";
        inputField.SetTextWithoutNotify(saved);

        inputField.onEndEdit.AddListener(Save);
        inputField.onDeselect.AddListener(Save);
        inputField.onValueChanged.AddListener(OnTyped);
    }

    private void OnDestroy()
    {
        if (inputField == null) return;
        inputField.onEndEdit.RemoveListener(Save);
        inputField.onDeselect.RemoveListener(Save);
        inputField.onValueChanged.RemoveListener(OnTyped);
    }

    /// <summary>Saves whatever is in the field now. Called by MainMenu before starting the game.</summary>
    public void SaveCurrent()
    {
        if (inputField != null) Save(inputField.text);
    }

    public void Focus()
    {
        if (inputField == null) return;
        inputField.Select();
        inputField.ActivateInputField();
    }

    /// <summary>Called by MainMenu when Start is pressed without a name.</summary>
    public void ShowMissingNameWarning()
    {
        Focus();

        if (warningText == null) return;
        warningText.text = warningMessage;
        warningText.gameObject.SetActive(true);

        if (warningRoutine != null) StopCoroutine(warningRoutine);
        if (warningDuration > 0f) warningRoutine = StartCoroutine(HideWarningLater());
    }

    private IEnumerator HideWarningLater()
    {
        yield return new WaitForSecondsRealtime(warningDuration);
        HideWarning();
    }

    private void HideWarning()
    {
        if (warningRoutine != null)
        {
            StopCoroutine(warningRoutine);
            warningRoutine = null;
        }
        if (warningText != null) warningText.gameObject.SetActive(false);
    }

    private void OnTyped(string value)
    {
        if (!string.IsNullOrWhiteSpace(value)) HideWarning();
    }

    private void Save(string value)
    {
        LeaderboardStore.SetCurrentUsername(value);
        if (leaderboardPanel != null && leaderboardPanel.isActiveAndEnabled)
            leaderboardPanel.Refresh();
    }
}
