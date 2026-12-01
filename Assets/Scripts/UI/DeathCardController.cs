using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;
using StuckShift.Shared;

namespace StuckShift.UI
{
    public sealed class DeathCardController : MonoBehaviour
    {
        [Header("Texts ({0} = the number; the card art already draws the labels)")]
        [SerializeField] private string restartPromptMessage = "Press SHIFT to stick again";
        [SerializeField] private string floorFormat = "{0}";
        [SerializeField] private string multiplierFormat = "x{0}";
        [SerializeField] private string scoreFormat = "{0}";
        [SerializeField] private string bestScoreFormat = "{0}";
        [SerializeField] private string bestFloorFormat = "{0}";

        [Header("Root")]
        [Tooltip("The visual child container that gets toggled. Do NOT assign the component's own GameObject.")]
        [SerializeField] private GameObject cardRoot;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Text Fields")]
        [SerializeField] private TextMeshProUGUI floorResultText;
        [SerializeField] private TextMeshProUGUI multiplierResultText;
        [SerializeField] private TextMeshProUGUI scoreResultText;
        [SerializeField] private TextMeshProUGUI bestScoreResultText;
        [SerializeField] private TextMeshProUGUI bestFloorResultText;
        [SerializeField] private TextMeshProUGUI restartPromptText;
        [SerializeField] private TextMeshProUGUI leaderboardText;
        [Tooltip("Shows the 'Press Esc' hint for going back to the main menu.")]
        [SerializeField] private TextMeshProUGUI menuPromptText;

        [Header("Settings")]
        [SerializeField] private UISettings settings;

        [Header("Back to main menu")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private string menuPromptMessage = "Press \"Esc\" back to main menu";
        [Tooltip("Fade out when going back to the main menu (uses SceneFader).")]
        [SerializeField] private bool fadeToMainMenu = true;

        private bool isWaitingForRestart;
        private bool isLeaving;
        private Coroutine showRoutine;

        /// <summary>True from the moment the player dies (also during the short delay before the card shows,
        /// and while fading back to the main menu), so the pause menu never opens on Esc after death.</summary>
        public bool IsVisible => isWaitingForRestart || showRoutine != null || isLeaving;

        private void Awake()
        {
            InitializeVisibility();
            EnsureLeaderboardView();
        }

        private void OnEnable()
        {
            GameEvents.PlayerDied += OnPlayerDied;
            GameEvents.RunStarted += OnRunStarted;
        }

        private void OnDisable()
        {
            GameEvents.PlayerDied -= OnPlayerDied;
            GameEvents.RunStarted -= OnRunStarted;
        }

        private void Update()
        {
            if (!isWaitingForRestart)
            {
                return;
            }

            CheckRestartInput();
        }

        public void ShowDeathCard(int floor, int multiplier, int finalScore)
        {
            if (showRoutine != null)
            {
                StopCoroutine(showRoutine);
                showRoutine = null;
            }

            if (!Application.isPlaying)
            {
                PopulateCardData(floor, multiplier, finalScore);
                SetContentVisible(true);
                isWaitingForRestart = true;
                return;
            }

            showRoutine = StartCoroutine(ShowDeathCardDelayed(floor, multiplier, finalScore));
        }

        public void HideDeathCard()
        {
            if (showRoutine != null)
            {
                StopCoroutine(showRoutine);
                showRoutine = null;
            }

            isWaitingForRestart = false;
            SetContentVisible(false);
        }

        private void OnPlayerDied(int floor, int multiplier, int finalScore)
        {
            ShowDeathCard(floor, multiplier, finalScore);
        }

        private void OnRunStarted()
        {
            HideDeathCard();
        }

        private void InitializeVisibility()
        {
            if (canvasGroup == null)
            {
                TryGetComponent(out canvasGroup);
            }

            if (cardRoot == null)
            {
                Transform found = transform.Find("ContentRoot");
                if (found != null)
                {
                    cardRoot = found.gameObject;
                }
            }

            SetContentVisible(false);
        }

        private void EnsureLeaderboardView()
        {
            if (leaderboardText != null || cardRoot == null)
            {
                return;
            }

            Transform existing = cardRoot.transform.Find("LeaderboardText");
            if (existing != null)
            {
                leaderboardText = existing.GetComponent<TextMeshProUGUI>();
                if (leaderboardText != null)
                {
                    return;
                }
            }

            GameObject panel = new GameObject("LeaderboardPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(cardRoot.transform, false);

            var panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = new Vector2(1f, 0.5f);
            panelRect.anchorMax = new Vector2(1f, 0.5f);
            panelRect.pivot = new Vector2(0f, 0.5f);
            panelRect.anchoredPosition = new Vector2(40f, 0f);
            panelRect.sizeDelta = new Vector2(380f, 520f);

            Image panelImage = panel.GetComponent<Image>();
            panelImage.color = new Color(0.06f, 0.06f, 0.09f, 0.92f);
            panelImage.raycastTarget = false;

            GameObject textObject = new GameObject("LeaderboardText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(panel.transform, false);

            var textRect = (RectTransform)textObject.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(18f, 18f);
            textRect.offsetMax = new Vector2(-18f, -18f);

            leaderboardText = textObject.GetComponent<TextMeshProUGUI>();
            leaderboardText.fontSize = 24f;
            leaderboardText.enableAutoSizing = true;
            leaderboardText.fontSizeMin = 16f;
            leaderboardText.fontSizeMax = 28f;
            leaderboardText.alignment = TextAlignmentOptions.TopLeft;
            leaderboardText.color = Color.white;
            leaderboardText.raycastTarget = false;
            leaderboardText.text = string.Empty;
        }

        private void SetContentVisible(bool visible)
        {
            if (cardRoot != null && cardRoot != gameObject)
            {
                cardRoot.SetActive(visible);
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
                canvasGroup.interactable = visible;
                canvasGroup.blocksRaycasts = visible;
            }
        }

        private void CheckRestartInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                GoToMainMenu();
                return;
            }

            bool shiftPressed = keyboard.leftShiftKey.wasPressedThisFrame ||
                               keyboard.rightShiftKey.wasPressedThisFrame;

            if (shiftPressed)
            {
                isWaitingForRestart = false;
                HideDeathCard();
                GameEvents.RaiseRestartRequested();
            }
        }

        private void GoToMainMenu()
        {
            if (isLeaving) return;

            if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                Debug.LogError($"DeathCardController: scene '{mainMenuSceneName}' is not in Build Settings.", this);
                return;
            }

            isLeaving = true;
            isWaitingForRestart = false;
            Time.timeScale = 1f;

            if (fadeToMainMenu)
                SceneFader.FadeToScene(mainMenuSceneName);
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene(mainMenuSceneName);
        }

        private IEnumerator ShowDeathCardDelayed(int floor, int multiplier, int finalScore)
        {
            float delay = settings != null ? settings.deathCardDelay : 0.2f;
            if (delay > 0f)
            {
                yield return new WaitForSecondsRealtime(delay);
            }

            PopulateCardData(floor, multiplier, finalScore);
            SetContentVisible(true);

            isWaitingForRestart = true;
            showRoutine = null;
        }

        private void PopulateCardData(int floor, int multiplier, int finalScore)
        {
            if (floorResultText != null)
            {
                floorResultText.SetText(floorFormat, floor);
            }

            if (multiplierResultText != null)
            {
                multiplierResultText.SetText(multiplierFormat, multiplier);
            }

            if (scoreResultText != null)
            {
                scoreResultText.SetText(scoreFormat, finalScore);
            }

            if (ScoreManager.Instance != null)
            {
                if (bestScoreResultText != null)
                {
                    bestScoreResultText.SetText(bestScoreFormat, ScoreManager.Instance.BestScore);
                }

                if (bestFloorResultText != null)
                {
                    bestFloorResultText.SetText(bestFloorFormat, ScoreManager.Instance.BestFloor);
                }
            }

            if (restartPromptText != null)
            {
                restartPromptText.text = restartPromptMessage;
            }

            if (menuPromptText != null)
            {
                menuPromptText.text = menuPromptMessage;
            }

            if (leaderboardText != null)
            {
                leaderboardText.text = BuildLeaderboardText();
            }
        }

        private static string BuildLeaderboardText()
        {
            var entries = LeaderboardStore.GetEntries();
            if (entries == null || entries.Count == 0)
            {
                return "Leaderboard\n\nNo runs yet.";
            }

            int highlightRank = LeaderboardStore.LastSubmittedRank;
            System.Text.StringBuilder sb = new System.Text.StringBuilder(512);
            sb.Append("Leaderboard\n\n");

            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                bool isHighlighted = highlightRank == i + 1;
                sb.Append(isHighlighted ? "> " : "  ");
                sb.Append(i + 1);
                sb.Append(". ");
                sb.Append(entry.username);
                sb.Append("  ");
                sb.Append(entry.score);
                sb.Append("  floor ");
                sb.Append(entry.floor);
                sb.Append("  x");
                sb.Append(entry.multiplier);
                if (isHighlighted)
                {
                    sb.Append("  new");
                }
                sb.Append('\n');
            }

            return sb.ToString().TrimEnd();
        }
    }
}
