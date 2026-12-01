using System.Collections;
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
    /// In-game pause menu, built to match the main menu: Resume, Settings and Quit buttons
    /// (with the same press animations / UIButtonFX) and the same Settings panel.
    /// Toggle with Escape. Everything runs on unscaled time, so it works while the game is paused.
    /// </summary>
    public sealed class PauseMenuController : MonoBehaviour
    {
        private const string SETTINGS_CANVAS_NAME = "Settings_Canvas";

        [Header("Scene")]
        [Tooltip("Main menu scene name loaded when quitting from the pause menu.")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [Tooltip("If true, Quit returns to the main menu scene. If false, quits the application.")]
        [SerializeField] private bool quitToMainMenu = true;
        [Tooltip("Fade out when going back to the main menu (uses SceneFader).")]
        [SerializeField] private bool fadeToMainMenu = true;

        [Header("Canvases & Panels")]
        [Tooltip("Root object of the pause menu UI (the panel holding the buttons).")]
        [SerializeField] private GameObject pauseMenuRoot;
        [Tooltip("Settings panel opened from the pause menu. Auto-found by name if left empty.")]
        [SerializeField] private GameObject settingsCanvas;

        [Header("Buttons (optional if wired via OnClick)")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private Button quitButton;

        [Header("Panel Animations (leave an Animator empty to switch that panel instantly)")]
        [SerializeField] private Animator pauseAnimator;
        [SerializeField] private Animator settingsAnimator;
        [SerializeField] private string openState = "Open";
        [SerializeField] private string closeState = "Close";

        [Header("Optional Dependencies")]
        [SerializeField] private DeathCardController deathCardController;

        private bool isPaused;
        private bool isInSettings;
        private bool isSwitching;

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
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame || isSwitching)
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
            if (isPaused || isSwitching) return;

            isPaused = true;
            isInSettings = false;
            Time.timeScale = 0f;

            if (settingsCanvas != null) settingsCanvas.SetActive(false);
            StartCoroutine(SwitchPanels(null, null, pauseMenuRoot, pauseAnimator));
        }

        public void ResumeGame()
        {
            if (!isPaused || isSwitching) return;
            StartCoroutine(ResumeRoutine());
        }

        public void OpenSettings()
        {
            if (!isPaused || isInSettings || isSwitching) return;

            ResolveSettingsCanvas();
            isInSettings = true;
            StartCoroutine(SwitchPanels(pauseMenuRoot, pauseAnimator, settingsCanvas, settingsAnimator));
        }

        public void CloseSettings()
        {
            if (!isInSettings || isSwitching) return;

            ResolveSettingsCanvas();
            isInSettings = false;
            StartCoroutine(SwitchPanels(settingsCanvas, settingsAnimator, pauseMenuRoot, pauseAnimator));
        }

        public void QuitGame()
        {
            if (isSwitching) return;

            isSwitching = true;
            Time.timeScale = 1f;
            isPaused = false;
            isInSettings = false;

            if (quitToMainMenu && Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                if (fadeToMainMenu) SceneFader.FadeToScene(mainMenuSceneName);
                else SceneManager.LoadScene(mainMenuSceneName);
                return;
            }

#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private IEnumerator ResumeRoutine()
        {
            GameObject open = isInSettings ? settingsCanvas : pauseMenuRoot;
            Animator openAnimator = isInSettings ? settingsAnimator : pauseAnimator;

            yield return SwitchPanels(open, openAnimator, null, null);

            if (settingsCanvas != null) settingsCanvas.SetActive(false);
            if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);

            isPaused = false;
            isInSettings = false;
            Time.timeScale = 1f;
        }

        private IEnumerator SwitchPanels(GameObject from, Animator fromAnimator, GameObject to, Animator toAnimator)
        {
            isSwitching = true;

            yield return PlayAndWait(fromAnimator, closeState);
            if (from != null) from.SetActive(false);

            if (to != null) to.SetActive(true);
            yield return PlayAndWait(toAnimator, openState);

            isSwitching = false;
        }

        private static IEnumerator PlayAndWait(Animator animator, string stateName)
        {
            if (animator == null || !animator.isActiveAndEnabled) yield break;

            int state = Animator.StringToHash(stateName);
            if (!animator.HasState(0, state)) yield break;

            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.Play(state, 0, 0f);
            animator.Update(0f);
            yield return new WaitForSecondsRealtime(animator.GetCurrentAnimatorStateInfo(0).length);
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
