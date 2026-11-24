using System.Collections;
using UnityEngine;
using TMPro;
using StuckShift.Shared;

namespace StuckShift.UI
{
    /// <summary>
    /// One-word zone label that appears mid-screen when a stretch starts, then fades out.
    /// </summary>
    public sealed class ZoneLabelController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TextMeshProUGUI labelText;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Settings")]
        [SerializeField] private UISettings settings;

        private Coroutine activeRoutine;

        void OnEnable() => GameEvents.ZoneChanged += OnZoneChanged;
        void OnDisable() => GameEvents.ZoneChanged -= OnZoneChanged;

        void Start()
        {
            if (canvasGroup != null) canvasGroup.alpha = 0f;
        }

        private void OnZoneChanged(string zoneName)
        {
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            activeRoutine = StartCoroutine(ShowLabel(zoneName));
        }

        private IEnumerator ShowLabel(string zoneName)
        {
            if (labelText != null) labelText.text = zoneName;
            if (canvasGroup != null) canvasGroup.alpha = 1f;

            float displayTime = settings != null ? settings.zoneLabelDisplayTime : 1.5f;
            float fadeDuration = settings != null ? settings.zoneLabelFadeDuration : 0.5f;

            yield return new WaitForSeconds(displayTime);

            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                if (canvasGroup != null)
                    canvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeDuration);
                yield return null;
            }

            if (canvasGroup != null) canvasGroup.alpha = 0f;
            activeRoutine = null;
        }
    }
}
