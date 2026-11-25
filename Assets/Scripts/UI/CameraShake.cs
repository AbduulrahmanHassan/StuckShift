using System.Collections;
using UnityEngine;
using StuckShift.Shared;

namespace StuckShift.UI
{
    public sealed class CameraShake : MonoBehaviour
    {
        [Header("Target Camera")]
        [SerializeField] private Transform cameraTransform;

        [Header("Settings")]
        [SerializeField] private UISettings settings;

        private Vector3 initialLocalPosition;
        private Coroutine activeShakeRoutine;

        private void Awake()
        {
            if (cameraTransform == null)
            {
                if (Camera.main != null)
                {
                    cameraTransform = Camera.main.transform;
                }
                else
                {
                    cameraTransform = transform;
                }
            }

            initialLocalPosition = cameraTransform.localPosition;
        }

        private void OnEnable()
        {
            GameEvents.GambleAccepted += OnGambleAccepted;
            GameEvents.PlayerDied += OnPlayerDied;
        }

        private void OnDisable()
        {
            GameEvents.GambleAccepted -= OnGambleAccepted;
            GameEvents.PlayerDied -= OnPlayerDied;
            StopShake();
        }

        public void TriggerShake(float duration, float magnitude)
        {
            if (cameraTransform == null)
            {
                return;
            }

            if (activeShakeRoutine != null)
            {
                StopCoroutine(activeShakeRoutine);
            }

            activeShakeRoutine = StartCoroutine(ShakeRoutine(duration, magnitude));
        }

        private void OnGambleAccepted(int newMultiplier)
        {
            float duration = settings != null ? settings.gambleShakeDuration : 0.15f;
            float magnitude = settings != null ? settings.gambleShakeMagnitude : 0.08f;
            TriggerShake(duration, magnitude);
        }

        private void OnPlayerDied(int floor, int multiplier, int finalScore)
        {
            float duration = settings != null ? settings.deathShakeDuration : 0.3f;
            float magnitude = settings != null ? settings.deathShakeMagnitude : 0.2f;
            TriggerShake(duration, magnitude);
        }

        private void StopShake()
        {
            if (activeShakeRoutine != null)
            {
                StopCoroutine(activeShakeRoutine);
                activeShakeRoutine = null;
            }

            if (cameraTransform != null)
            {
                cameraTransform.localPosition = initialLocalPosition;
            }
        }

        private IEnumerator ShakeRoutine(float duration, float magnitude)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float damp = 1f - progress;

                float offsetX = Random.Range(-1f, 1f) * magnitude * damp;
                float offsetY = Random.Range(-1f, 1f) * magnitude * damp;

                cameraTransform.localPosition = initialLocalPosition + new Vector3(offsetX, offsetY, 0f);

                yield return null;
            }

            cameraTransform.localPosition = initialLocalPosition;
            activeShakeRoutine = null;
        }
    }
}
