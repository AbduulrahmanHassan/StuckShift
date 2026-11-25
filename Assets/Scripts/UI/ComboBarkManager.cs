using UnityEngine;
using TMPro;
using StuckShift.Shared;

namespace StuckShift.UI
{
    public sealed class ComboBarkManager : MonoBehaviour
    {
        [Header("Pool")]
        [SerializeField] private UIObjectPool popupPool;
        [SerializeField] private GameObject popupPrefab;

        [Header("Camera & Canvas")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Canvas targetCanvas;

        [Header("Settings")]
        [SerializeField] private UISettings settings;

        [Header("Offset")]
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 0.8f, 0f);

        private void Awake()
        {
            EnsurePool();
        }

        private void OnEnable()
        {
            PlayerGameplayEvents.ComboBark += OnComboBark;
        }

        private void OnDisable()
        {
            PlayerGameplayEvents.ComboBark -= OnComboBark;
        }

        public void SpawnBark(string word, Vector3 worldPosition)
        {
            EnsurePool();

            if (popupPool == null)
            {
                return;
            }

            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 worldPos = worldPosition + worldOffset;
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);

            if (screenPos.z < 0f)
            {
                return;
            }

            GameObject instance = popupPool.Get();
            if (instance == null)
            {
                return;
            }

            if (instance.TryGetComponent(out ComboBarkPopup popup))
            {
                popup.PlayBark(word, screenPos, settings, popupPool);
            }
        }

        private void OnComboBark(int skippedFloors, Vector3 worldPosition, string word)
        {
            SpawnBark(word, worldPosition);
            GameEvents.RaiseSfxRequested("combo");
        }

        private void EnsurePool()
        {
            if (popupPool == null)
            {
                if (!TryGetComponent(out popupPool))
                {
                    popupPool = gameObject.AddComponent<UIObjectPool>();
                }
            }

            if (popupPrefab == null)
            {
                popupPrefab = CreateDefaultPopupTemplate();
            }

            if (popupPool != null && popupPrefab != null)
            {
                int poolSize = settings != null ? settings.comboBarkPoolSize : 5;
                popupPool.Initialize(popupPrefab, poolSize);
            }
        }

        private GameObject CreateDefaultPopupTemplate()
        {
            GameObject template = new GameObject("ComboBark_Popup_Template");
            template.transform.SetParent(transform, false);

            RectTransform rect = template.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(250f, 60f);

            CanvasGroup group = template.AddComponent<CanvasGroup>();

            TextMeshProUGUI tmp = template.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 36f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.yellow;

            template.AddComponent<ComboBarkPopup>();
            template.SetActive(false);

            return template;
        }
    }
}
