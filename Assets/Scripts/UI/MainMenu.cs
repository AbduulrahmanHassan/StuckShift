using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Main menu controller: Start, Costume, Settings, Leaderboard, Exit.
/// Assign the buttons in the Inspector and the listeners are added for you,
/// or leave them empty and hook the public methods to the buttons' OnClick yourself.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Scene")]
    [Tooltip("Exact name of your gameplay scene. It must be added in File > Build Settings.")]
    [SerializeField] private string gameSceneName = "MainScene";
    [Tooltip("Fade the screen out and back in when starting the game (uses SceneFader).")]
    [SerializeField] private bool fadeIntoGame = true;

    [Header("Buttons (optional, auto-wired)")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button costumeButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button settingsBackButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private Button leaderboardButton;
    [SerializeField] private Button leaderboardBackButton;

    [Header("Panels")]
    [Tooltip("The object holding the menu buttons.")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject leaderboardPanel;

    [Header("Leaderboard")]
    [Tooltip("Optional: one text that lists the whole leaderboard. Leave empty when the panel uses LeaderboardPanel columns.")]
    [SerializeField] private TMP_Text leaderboardText;

    [Header("Panel Animations (leave an Animator empty to switch that panel instantly)")]
    [SerializeField] private Animator menuAnimator;
    [SerializeField] private Animator settingsAnimator;
    [SerializeField] private Animator leaderboardAnimator;
    [Tooltip("Animator state played when a panel appears.")]
    [SerializeField] private string openState = "Open";
    [Tooltip("Animator state played before a panel is hidden.")]
    [SerializeField] private string closeState = "Close";

    private bool isSwitching;

    [Header("Leaderboard name")]
    [Tooltip("Name field on the main menu. The name is saved before the game starts.")]
    [SerializeField] private PlayerNameInput playerNameInput;
    [Tooltip("If on, Start does nothing until a name is typed (the field gets focus instead).")]
    [SerializeField] private bool requireName = true;

    [Header("Costume")]
    [Tooltip("The menu character (the one with PlayerSkinApplier).")]
    [SerializeField] private PlayerSkinApplier menuPlayer;
    [Tooltip("Optional text that shows the current costume name.")]
    [SerializeField] private TMP_Text costumeNameLabel;

    private void Awake()
    {
        Time.timeScale = 1f; // in case we came back from a paused game

        if (startButton != null) startButton.onClick.AddListener(StartGame);
        if (costumeButton != null) costumeButton.onClick.AddListener(NextCostume);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (settingsBackButton != null) settingsBackButton.onClick.AddListener(CloseSettings);
        if (exitButton != null) exitButton.onClick.AddListener(ExitGame);

        if (leaderboardButton != null) leaderboardButton.onClick.AddListener(OpenLeaderboard);
        if (leaderboardBackButton != null) leaderboardBackButton.onClick.AddListener(CloseLeaderboard);

        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(true);
    }

    private void Start()
    {
        RefreshCostumeLabel();
        RefreshLeaderboardText();

        // Sign in to Unity Gaming Services early so the global leaderboard opens fast.
        _ = StuckShift.UI.OnlineLeaderboard.EnsureSignedInAsync().ContinueWith(t =>
        {
            if (t.IsFaulted) Debug.LogWarning("MainMenu: UGS sign-in failed, the leaderboard will use local scores. " + t.Exception?.GetBaseException().Message);
        });
    }

    public void StartGame()
    {
        if (isSwitching) return;

        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogError($"MainMenu: scene '{gameSceneName}' is not in Build Settings or the name is wrong.", this);
            return;
        }

        if (playerNameInput != null)
        {
            if (requireName && !playerNameInput.HasName)
            {
                playerNameInput.ShowMissingNameWarning();
                return;
            }
            playerNameInput.SaveCurrent();
        }

        isSwitching = true; // block other buttons while the scene fades out
        if (fadeIntoGame)
            SceneFader.FadeToScene(gameSceneName);
        else
            SceneManager.LoadScene(gameSceneName);
    }

    public void NextCostume()
    {
        if (menuPlayer == null)
        {
            Debug.LogWarning("MainMenu: assign the menu player (PlayerSkinApplier).", this);
            return;
        }
        menuPlayer.NextSkin(); // also saves the choice for the game scene
        RefreshCostumeLabel();
    }

    public void OpenSettings()
    {
        if (isSwitching) return;
        StartCoroutine(SwitchPanels(menuPanel, menuAnimator, settingsPanel, settingsAnimator));
    }

    public void CloseSettings()
    {
        if (isSwitching) return;
        StartCoroutine(SwitchPanels(settingsPanel, settingsAnimator, menuPanel, menuAnimator));
    }

    public void OpenLeaderboard()
    {
        if (isSwitching || leaderboardPanel == null) return;

        RefreshLeaderboardText();

        StartCoroutine(SwitchPanels(menuPanel, menuAnimator, leaderboardPanel, leaderboardAnimator));
    }

    public void CloseLeaderboard()
    {
        if (isSwitching || leaderboardPanel == null) return;
        StartCoroutine(SwitchPanels(leaderboardPanel, leaderboardAnimator, menuPanel, menuAnimator));
    }

    /// <summary>Opens the leaderboard if it is closed, closes it if it is open.</summary>
    public void ToggleLeaderboard()
    {
        if (leaderboardPanel == null) return;

        if (leaderboardPanel.activeSelf)
            CloseLeaderboard();
        else
            OpenLeaderboard();
    }

    private IEnumerator SwitchPanels(GameObject from, Animator fromAnimator,
                                     GameObject to, Animator toAnimator)
    {
        isSwitching = true;

        // 1. Play the closing animation while the old panel is still visible.
        yield return PlayAndWait(fromAnimator, closeState);
        if (from != null) from.SetActive(false);

        // 2. Show the new panel, then play its opening animation.
        if (to != null) to.SetActive(true);
        yield return PlayAndWait(toAnimator, openState);

        isSwitching = false;
    }

    private IEnumerator PlayAndWait(Animator animator, string stateName)
    {
        if (animator == null || !animator.isActiveAndEnabled) yield break;

        int state = Animator.StringToHash(stateName);
        if (!animator.HasState(0, state))
        {
            Debug.LogWarning($"MainMenu: '{animator.name}' has no state named '{stateName}' on its first layer.", animator);
            yield break;
        }

        animator.Play(state, 0, 0f);
        animator.Update(0f); // apply the first frame now, which also avoids a one-frame flash
        yield return new WaitForSecondsRealtime(animator.GetCurrentAnimatorStateInfo(0).length);
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------------------------------------------------------------- leaderboard

    private void RefreshLeaderboardText()
    {
        // The column layout (LeaderboardPanel) refreshes itself whenever the panel opens.
        if (leaderboardPanel != null)
        {
            var columns = leaderboardPanel.GetComponentInChildren<LeaderboardPanel>(true);
            if (columns != null && columns.isActiveAndEnabled) columns.Refresh();
        }

        if (leaderboardText == null)
        {
            return;
        }

        var entries = StuckShift.UI.LeaderboardStore.GetEntries();
        System.Text.StringBuilder sb = new System.Text.StringBuilder(512);
        sb.Append("Leaderboard\n\n");

        if (entries == null || entries.Count == 0)
        {
            sb.Append("No runs yet.");
        }
        else
        {
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                sb.Append(i + 1);
                sb.Append(". ");
                sb.Append(entry.username);
                sb.Append("  ");
                sb.Append(entry.score);
                sb.Append("  floor ");
                sb.Append(entry.floor);
                sb.Append("  x");
                sb.Append(entry.multiplier);
                sb.Append('\n');
            }
        }

        leaderboardText.text = sb.ToString().TrimEnd();
    }

    private void RefreshCostumeLabel()
    {
        if (costumeNameLabel != null && menuPlayer != null)
            costumeNameLabel.text = menuPlayer.CurrentName;
    }
}
