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

    [Header("Buttons (optional, auto-wired)")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button costumeButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button settingsBackButton;
    [SerializeField] private Button exitButton;

    [Header("Canvases")]
    [SerializeField] private GameObject mainMenuCanvas;
    [SerializeField] private GameObject settingsCanvas;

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

        ResolveCanvases();

        if (settingsCanvas != null) settingsCanvas.SetActive(false);
        if (mainMenuCanvas != null) mainMenuCanvas.SetActive(true);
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
        ResolveCanvases();

        if (mainMenuCanvas != null) mainMenuCanvas.SetActive(false);
        if (settingsCanvas != null) settingsCanvas.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(true);
        if (menuPanel != null) menuPanel.SetActive(false);
    }

    public void CloseSettings()
    {
        ResolveCanvases();

        if (settingsCanvas != null) settingsCanvas.SetActive(false);
        if (mainMenuCanvas != null) mainMenuCanvas.SetActive(true);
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

    private void ResolveCanvases()
    {
        if (mainMenuCanvas != null && settingsCanvas != null) return;

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            GameObject canvasObj = canvases[i].gameObject;
            if (canvasObj.scene != gameObject.scene) continue;

            if (mainMenuCanvas == null && canvasObj.name == "MainMenu_Canvas")
            {
                mainMenuCanvas = canvasObj;
            }
            else if (settingsCanvas == null && canvasObj.name == "Settings_Canvas")
            {
                settingsCanvas = canvasObj;
            }
        }
    }

    private void RefreshCostumeLabel()
    {
        if (costumeNameLabel != null && menuPlayer != null)
            costumeNameLabel.text = menuPlayer.CurrentName;
    }
}
