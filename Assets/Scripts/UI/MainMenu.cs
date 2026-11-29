using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Main menu controller: Start, Costume, Settings, Exit.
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

    [Header("Panels")]
    [Tooltip("The object holding the 4 menu buttons.")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject settingsPanel;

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

        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(true);
    }

    private void Start()
    {
        RefreshCostumeLabel();
    }

    public void StartGame()
    {
        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogError($"MainMenu: scene '{gameSceneName}' is not in Build Settings or the name is wrong.", this);
            return;
        }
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
        if (settingsPanel != null) settingsPanel.SetActive(true);
        if (menuPanel != null) menuPanel.SetActive(false);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(true);
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void RefreshCostumeLabel()
    {
        if (costumeNameLabel != null && menuPlayer != null)
            costumeNameLabel.text = menuPlayer.CurrentName;
    }
}
