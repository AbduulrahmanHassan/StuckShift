using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using StuckShift.Shared;

namespace StuckShift.UI
{
    public sealed class DeathCardController : MonoBehaviour
    {
        private const string PROMPT_TEXT = "Press Shift to stick again";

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

        [Header("Settings")]
        [SerializeField] private UISettings settings;

        private bool isWaitingForRestart;
        private Coroutine showRoutine;

        public bool IsVisible => isWaitingForRestart;

        private void Awake()
        {
            InitializeVisibility();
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

            bool shiftPressed = keyboard.leftShiftKey.wasPressedThisFrame ||
                               keyboard.rightShiftKey.wasPressedThisFrame;

            if (shiftPressed)
            {
                isWaitingForRestart = false;
                HideDeathCard();
                GameEvents.RaiseRestartRequested();
            }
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
                floorResultText.SetText("Floors: {0}", floor);
            }

            if (multiplierResultText != null)
            {
                multiplierResultText.SetText("Multiplier: x{0}", multiplier);
            }

            if (scoreResultText != null)
            {
                scoreResultText.SetText("Final Score: {0}", finalScore);
            }

            if (ScoreManager.Instance != null)
            {
                if (bestScoreResultText != null)
                {
                    bestScoreResultText.SetText("Best Score: {0}", ScoreManager.Instance.BestScore);
                }

                if (bestFloorResultText != null)
                {
                    bestFloorResultText.SetText("Best Floor: {0}", ScoreManager.Instance.BestFloor);
                }
            }

            if (restartPromptText != null)
            {
                restartPromptText.text = PROMPT_TEXT;
            }
        }
    }
}
