using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using StuckShift.Shared;

namespace StuckShift.UI
{
    /// <summary>
    /// Top-of-screen gamble countdown bar.
    /// Driven entirely by Dev 4's gamble events.
    /// Screen Space Overlay so it stays readable during Dust haze.
    /// </summary>
    public sealed class GambleCountdownController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject countdownRoot;
        [SerializeField] private Image countdownBar;
        [SerializeField] private TextMeshProUGUI countdownText;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private TextMeshProUGUI resultText;

        [Header("Settings")]
        [SerializeField] private UISettings settings;
        [Tooltip("Shown in the popup while the countdown runs.")]
        [SerializeField, TextArea] private string promptMessage = "Press SHIFT to gamble!\nDouble your multiplier";

        private Coroutine countdownRoutine;

        void OnEnable()
        {
            GameEvents.GambleStarted += OnGambleStarted;
            GameEvents.GambleAccepted += OnGambleAccepted;
            GameEvents.GambleIgnored += OnGambleIgnored;
        }

        void OnDisable()
        {
            GameEvents.GambleStarted -= OnGambleStarted;
            GameEvents.GambleAccepted -= OnGambleAccepted;
            GameEvents.GambleIgnored -= OnGambleIgnored;
        }

        void Start()
        {
            if (countdownRoot != null) countdownRoot.SetActive(false);
        }

        private void OnGambleStarted()
        {
            if (countdownRoutine != null) StopCoroutine(countdownRoutine);
            countdownRoutine = StartCoroutine(RunCountdown());
        }

        private void OnGambleAccepted(int newMultiplier)
        {
            StopCountdown();
            ShowResult($"GAMBLE! x{newMultiplier}");
        }

        private void OnGambleIgnored()
        {
            StopCountdown();
            ShowResult("Ignored");
        }

        private IEnumerator RunCountdown()
        {
            if (countdownRoot != null) countdownRoot.SetActive(true);

            if (resultText != null) resultText.gameObject.SetActive(false);
            if (promptText != null)
            {
                promptText.gameObject.SetActive(true);
                promptText.text = promptMessage;
            }

            float duration = settings != null ? settings.countdownDuration : 1.5f;
            float remaining = duration;

            while (remaining > 0f)
            {
                remaining -= Time.deltaTime;
                float t = Mathf.Clamp01(remaining / duration);

                SetBar(t);
                if (countdownText != null) countdownText.SetText("{0:1}", Mathf.Max(0f, remaining));

                yield return null;
            }

            SetBar(0f);
            if (countdownText != null) countdownText.text = "0.0";
            countdownRoutine = null;
        }

        /// <summary>
        /// Drains the bar. An Image with no sprite ignores fillAmount (it always draws full),
        /// so the bar's width is driven through its anchors as well.
        /// </summary>
        private void SetBar(float t)
        {
            if (countdownBar == null) return;
            countdownBar.fillAmount = t;

            if (countdownBar.sprite == null)
            {
                RectTransform r = countdownBar.rectTransform;
                r.anchorMax = new Vector2(Mathf.Clamp01(t), r.anchorMax.y);
            }
        }

        private void StopCountdown()
        {
            if (countdownRoutine != null)
            {
                StopCoroutine(countdownRoutine);
                countdownRoutine = null;
            }
        }

        private void ShowResult(string message)
        {
            if (promptText != null) promptText.gameObject.SetActive(false);
            if (resultText != null)
            {
                resultText.gameObject.SetActive(true);
                resultText.text = message;
            }

            StartCoroutine(HideAfterDelay(1f));
        }

        private IEnumerator HideAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (countdownRoot != null) countdownRoot.SetActive(false);
        }
    }
}
