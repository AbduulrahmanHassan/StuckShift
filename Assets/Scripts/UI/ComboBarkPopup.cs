using System.Collections;
using UnityEngine;
using TMPro;

namespace StuckShift.UI
{
    public sealed class ComboBarkPopup : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TextMeshProUGUI barkText;
        [SerializeField] private CanvasGroup canvasGroup;

        private RectTransform rectTransform;
        private UIObjectPool parentPool;
        private Coroutine activeRoutine;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            if (canvasGroup == null)
            {
                TryGetComponent(out canvasGroup);
            }
        }

        public void PlayBark(string word, Vector2 screenPoint, UISettings settings, UIObjectPool pool)
        {
            parentPool = pool;

            if (rectTransform == null)
            {
                rectTransform = GetComponent<RectTransform>();
            }

            rectTransform.position = screenPoint;

            if (barkText != null)
            {
                barkText.text = word;
            }

            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
            }

            activeRoutine = StartCoroutine(AnimateBark(settings));
        }

        private IEnumerator AnimateBark(UISettings settings)
        {
            float lifetime = settings != null ? settings.comboBarkLifetime : 0.7f;
            float floatSpeed = settings != null ? settings.comboBarkFloatSpeed : 80f;
            float fadeDuration = settings != null ? settings.comboBarkFadeDuration : 0.3f;

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
            }

            float elapsed = 0f;
            while (elapsed < lifetime)
            {
                float delta = Time.deltaTime;
                elapsed += delta;

                rectTransform.anchoredPosition += Vector2.up * (floatSpeed * delta);

                float timeRemaining = lifetime - elapsed;
                if (canvasGroup != null && timeRemaining <= fadeDuration && fadeDuration > 0f)
                {
                    canvasGroup.alpha = Mathf.Clamp01(timeRemaining / fadeDuration);
                }

                yield return null;
            }

            ReturnToPool();
        }

        private void ReturnToPool()
        {
            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
                activeRoutine = null;
            }

            if (parentPool != null)
            {
                parentPool.Release(gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
