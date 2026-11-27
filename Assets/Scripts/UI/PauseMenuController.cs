using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace StuckShift.UI
{
    /// <summary>
    /// Controls the in-game pause menu: Resume, Settings (opens Settings_Canvas), and Quit.
    /// Toggle pause with the Escape key.
    /// </summary>
    public sealed class PauseMenuController : MonoBehaviour
    {
        private const string SETTINGS_CANVAS_NAME = "Settings_Canvas";

        [Header("Scene")]
        [Tooltip("Main menu scene name loaded when quitting from the pause menu.")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [Tooltip("If true, Quit returns to the main menu scene. If false, quits the application.")]
        [SerializeField] private bool quitToMainMenu = true;

        [Header("Canvases & Panels")]
        [Tooltip("Root object of the pause menu UI (e.g. PauseMenu_Canvas or PauseMenu_Panel).")]
        [SerializeField] private GameObject pauseMenuRoot;
        [Tooltip("Settings_Canvas to open from the pause menu. Auto-found by name if left empty.")]
        [SerializeField] private GameObject settingsCanvas;

        [Header("Buttons (optional if wired via OnClick)")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private Button quitButton;

        [Header("Optional Dependencies")]
        [SerializeField] private DeathCardController deathCardController;

        private bool isPaused;
        private bool isInSettings;

        public bool IsPaused => isPaused;

        private void Awake()
        {
            Time.timeScale = 1f;

            if (deathCardController == null)
            {
                deathCardController = FindFirstObjectByType<DeathCardController>(FindObjectsInactive.Include);
            }

            ResolveSettingsCanvas();
            WireButtons();

            if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
            if (settingsCanvas != null) settingsCanvas.SetActive(false);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            if (deathCardController != null && deathCardController.IsVisible)
            {
                return;
            }

            if (isInSettings)
            {
                CloseSettings();
            }
            else if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }

        private void OnDestroy()
        {
            UnwireButtons();
            Time.timeScale = 1f;
        }

        public void PauseGame()
        {
            isPaused = true;
            isInSettings = false;
            Time.timeScale = 0f;

            if (settingsCanvas != null) settingsCanvas.SetActive(false);
            if (pauseMenuRoot != null) pauseMenuRoot.SetActive(true);
        }

        public void ResumeGame()
        {
            isPaused = false;
            isInSettings = false;
            Time.timeScale = 1f;

            if (settingsCanvas != null) settingsCanvas.SetActive(false);
            if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
        }

        public void OpenSettings()
        {
            ResolveSettingsCanvas();
            isInSettings = true;

            if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
            if (settingsCanvas != null) settingsCanvas.SetActive(true);
        }

        public void CloseSettings()
        {
            ResolveSettingsCanvas();
            isInSettings = false;

            if (settingsCanvas != null) settingsCanvas.SetActive(false);
            if (pauseMenuRoot != null) pauseMenuRoot.SetActive(true);
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
            isPaused = false;
            isInSettings = false;

            if (quitToMainMenu && Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
                return;
            }

#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void WireButtons()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (settingsBackButton != null) settingsBackButton.onClick.AddListener(CloseSettings);
            if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
        }

        private void UnwireButtons()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(ResumeGame);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
            if (settingsBackButton != null) settingsBackButton.onClick.RemoveListener(CloseSettings);
            if (quitButton != null) quitButton.onClick.RemoveListener(QuitGame);
        }

        private void ResolveSettingsCanvas()
        {
            if (settingsCanvas != null) return;

            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++)
            {
                GameObject canvasObj = canvases[i].gameObject;
                if (canvasObj.scene != gameObject.scene) continue;

                if (canvasObj.name == SETTINGS_CANVAS_NAME)
                {
                    settingsCanvas = canvasObj;
                    return;
                }
            }
        }
    }
}
