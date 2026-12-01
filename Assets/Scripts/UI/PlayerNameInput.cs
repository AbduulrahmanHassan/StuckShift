using StuckShift.UI;
using TMPro;
using UnityEngine;

/// <summary>
/// Name field on the main menu. The typed name is saved and used when the game
/// submits the run to the leaderboard (LeaderboardStore.GetCurrentUsername()).
/// Put this on (or next to) a TMP_InputField.
/// </summary>
public class PlayerNameInput : MonoBehaviour
{
    public const int MaxNameLength = 12;

    [SerializeField] private TMP_InputField inputField;
    [Tooltip("Optional: refreshed when the name changes so the player's row re-highlights.")]
    [SerializeField] private LeaderboardPanel leaderboardPanel;

    public TMP_InputField InputField => inputField;

    /// <summary>True when the player has typed something (not just the default "Player").</summary>
    public bool HasName => inputField != null && !string.IsNullOrWhiteSpace(inputField.text);

    private void Awake()
    {
        if (inputField == null)
            inputField = GetComponentInChildren<TMP_InputField>(true);

        if (inputField == null)
        {
            Debug.LogWarning("PlayerNameInput: no TMP_InputField found.", this);
            return;
        }

        inputField.characterLimit = MaxNameLength;
        inputField.contentType = TMP_InputField.ContentType.Alphanumeric;
        inputField.lineType = TMP_InputField.LineType.SingleLine;

        string saved = LeaderboardStore.HasSavedUsername ? LeaderboardStore.GetCurrentUsername() : "";
        inputField.SetTextWithoutNotify(saved);

        inputField.onEndEdit.AddListener(Save);
        inputField.onDeselect.AddListener(Save);
    }

    private void OnDestroy()
    {
        if (inputField == null) return;
        inputField.onEndEdit.RemoveListener(Save);
        inputField.onDeselect.RemoveListener(Save);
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

    private void Save(string value)
    {
        LeaderboardStore.SetCurrentUsername(value);
        if (leaderboardPanel != null && leaderboardPanel.isActiveAndEnabled)
            leaderboardPanel.Refresh();
    }
}
