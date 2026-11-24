using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StuckShift.UI
{
    /// <summary>
    /// Controls the main menu: Start, Settings, and Quit buttons.
    /// Attach to a UI manager object in the MainMenu scene.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button closeSettingsButton;

        [Header("Panels")]
        [Tooltip("Settings panel to toggle.")]
        [SerializeField] private GameObject settingsPanel;

        [Header("Scene")]
        [Tooltip("Name of the gameplay scene to load.")]
        [SerializeField] private string gameSceneName = "Game";

        private void Awake()
        {
            WireButtons();
            HideSettingsPanel();
        }

        private void OnDestroy()
        {
            UnwireButtons();
        }

        private void WireButtons()
        {
            if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(HideSettingsPanel);
        }

        private void UnwireButtons()
        {
            if (startButton != null) startButton.onClick.RemoveListener(OnStartClicked);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OnSettingsClicked);
            if (quitButton != null) quitButton.onClick.RemoveListener(OnQuitClicked);
            if (closeSettingsButton != null) closeSettingsButton.onClick.RemoveListener(HideSettingsPanel);
        }

        private void OnStartClicked()
        {
            SceneManager.LoadScene(gameSceneName);
        }

        private void OnSettingsClicked()
        {
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(!settingsPanel.activeSelf);
            }
            else
            {
                Debug.Log("[MainMenuController] Settings panel not assigned. Placeholder toggle.");
            }
        }

        private void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void HideSettingsPanel()
        {
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(false);
            }
        }
    }
}
