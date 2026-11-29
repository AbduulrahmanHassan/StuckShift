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
    private const string LeaderboardButtonText = "Leaderboard";
    private const string LeaderboardPanelName = "Leaderboard_Panel";

    [Header("Scene")]
    [Tooltip("Exact name of your gameplay scene. It must be added in File > Build Settings.")]
    [SerializeField] private string gameSceneName = "MainScene";

    [Header("Buttons (optional, auto-wired)")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button costumeButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button settingsBackButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private Button leaderboardButton;

    [Header("Canvases")]
    [SerializeField] private GameObject mainMenuCanvas;
    [SerializeField] private GameObject settingsCanvas;

    [Header("Panels")]
    [Tooltip("The object holding the 4 menu buttons.")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject leaderboardPanel;
    [SerializeField] private TMP_Text leaderboardText;
    [Tooltip("Optional: assign your own username input field from the scene.")]
    [SerializeField] private TMP_InputField usernameInput;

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
        EnsureLeaderboardUI();
        InitializeUsernameInput();

        if (settingsCanvas != null) settingsCanvas.SetActive(false);
        if (mainMenuCanvas != null) mainMenuCanvas.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(true);
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
    }

    private void Start()
    {
        RefreshCostumeLabel();
        RefreshLeaderboardText();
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

        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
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
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
    }

    public void ToggleLeaderboard()
    {
        EnsureLeaderboardUI();

        if (leaderboardPanel == null)
        {
            return;
        }

        bool show = !leaderboardPanel.activeSelf;
        leaderboardPanel.SetActive(show);

        if (menuPanel != null)
        {
            menuPanel.SetActive(!show);
        }

        if (show)
        {
            if (usernameInput != null)
            {
                usernameInput.text = StuckShift.UI.LeaderboardStore.GetCurrentUsername();
            }
            RefreshLeaderboardText();
        }
    }

    public void CloseLeaderboard()
    {
        if (leaderboardPanel != null)
        {
            leaderboardPanel.SetActive(false);
        }

        if (menuPanel != null)
        {
            menuPanel.SetActive(true);
        }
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

    private void EnsureLeaderboardUI()
    {
        if (mainMenuCanvas == null)
        {
            ResolveCanvases();
        }

        if (menuPanel != null && leaderboardButton == null)
        {
            leaderboardButton = CreateMenuButtonFromTemplate("Leaderboard", LeaderboardButtonText);
            if (leaderboardButton != null)
            {
                leaderboardButton.onClick.AddListener(ToggleLeaderboard);
            }
        }

        if (leaderboardPanel != null)
        {
            return;
        }

        Transform existing = mainMenuCanvas != null ? mainMenuCanvas.transform.Find(LeaderboardPanelName) : null;
        if (existing != null)
        {
            leaderboardPanel = existing.gameObject;
            leaderboardText = leaderboardPanel.GetComponentInChildren<TMP_Text>(true);
            return;
        }

        if (mainMenuCanvas == null)
        {
            return;
        }

        leaderboardPanel = new GameObject(LeaderboardPanelName, typeof(RectTransform), typeof(Image));
        leaderboardPanel.transform.SetParent(mainMenuCanvas.transform, false);
        leaderboardPanel.SetActive(false);

        RectTransform panelRect = (RectTransform)leaderboardPanel.transform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(700f, 760f);

        Image panelImage = leaderboardPanel.GetComponent<Image>();
        panelImage.color = new Color(0.06f, 0.06f, 0.09f, 0.94f);

        GameObject textObject = new GameObject("LeaderboardText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(leaderboardPanel.transform, false);

        RectTransform textRect = (RectTransform)textObject.transform;
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(30f, 90f);
        textRect.offsetMax = new Vector2(-30f, -30f);

        leaderboardText = textObject.GetComponent<TMP_Text>();
        leaderboardText.enableAutoSizing = true;
        leaderboardText.fontSizeMin = 20f;
        leaderboardText.fontSizeMax = 34f;
        leaderboardText.alignment = TextAlignmentOptions.TopLeft;
        leaderboardText.color = Color.white;
        leaderboardText.raycastTarget = false;

        Button closeButton = CreateOverlayButton(leaderboardPanel.transform, "Back", new Vector2(0f, -315f));
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(CloseLeaderboard);
        }
    }

    private void InitializeUsernameInput()
    {
        if (usernameInput == null)
        {
            return;
        }

        usernameInput.onEndEdit.RemoveListener(OnUsernameEdited);
        usernameInput.onEndEdit.AddListener(OnUsernameEdited);
        usernameInput.text = StuckShift.UI.LeaderboardStore.GetCurrentUsername();
    }

    private Button CreateMenuButtonFromTemplate(string objectName, string label)
    {
        Button template = settingsButton != null ? settingsButton :
                          startButton != null ? startButton :
                          exitButton;

        if (template == null || template.transform.parent == null)
        {
            return CreateMenuButtonFallback(objectName, label);
        }

        GameObject buttonObject = Instantiate(template.gameObject, template.transform.parent);
        buttonObject.name = objectName;
        buttonObject.SetActive(true);

        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
        {
            return null;
        }
        button.onClick.RemoveAllListeners();

        TMP_Text text = buttonObject.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            text.text = label;
        }

        PlaceLeaderboardBeforeQuit(buttonObject.transform);
        return button;
    }

    private Button CreateMenuButtonFallback(string objectName, string label)
    {
        RectTransform menuRect = menuPanel != null ? menuPanel.GetComponent<RectTransform>() : null;
        if (menuRect == null)
        {
            return null;
        }

        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(menuRect, false);

        RectTransform rect = (RectTransform)buttonObject.transform;
        rect.sizeDelta = new Vector2(360f, 70f);

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = UnityEngine.Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
        image.type = Image.Type.Sliced;
        image.color = Color.white;

        Button button = buttonObject.GetComponent<Button>();

        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(buttonObject.transform, false);

        RectTransform textRect = (RectTransform)textObject.transform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = label;
        text.enableAutoSizing = true;
        text.fontSizeMin = 20f;
        text.fontSizeMax = 42f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.2f, 0.2f, 0.2f, 1f);
        text.raycastTarget = false;
        PlaceLeaderboardBeforeQuit(buttonObject.transform);
        return button;
    }

    private void PlaceLeaderboardBeforeQuit(Transform leaderboardTransform)
    {
        if (leaderboardTransform == null || exitButton == null || exitButton.transform.parent != leaderboardTransform.parent)
        {
            return;
        }

        int quitIndex = exitButton.transform.GetSiblingIndex();
        leaderboardTransform.SetSiblingIndex(Mathf.Max(0, quitIndex));
    }

    private Button CreateOverlayButton(Transform parent, string label, Vector2 anchoredPosition)
    {
        GameObject buttonObject = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)buttonObject.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(220f, 60f);

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = UnityEngine.Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
        image.type = Image.Type.Sliced;

        Button button = buttonObject.GetComponent<Button>();

        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(buttonObject.transform, false);

        RectTransform textRect = (RectTransform)textObject.transform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = label;
        text.enableAutoSizing = true;
        text.fontSizeMin = 18f;
        text.fontSizeMax = 32f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.2f, 0.2f, 0.2f, 1f);
        text.raycastTarget = false;
        return button;
    }

    private void OnUsernameEdited(string value)
    {
        StuckShift.UI.LeaderboardStore.SetCurrentUsername(value);
        if (usernameInput != null)
        {
            usernameInput.text = StuckShift.UI.LeaderboardStore.GetCurrentUsername();
        }
        RefreshLeaderboardText();
    }

    private void RefreshLeaderboardText()
    {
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
