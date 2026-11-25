using UnityEngine;
using TMPro;

namespace StuckShift.UI
{
    /// <summary>
    /// HUD overlay pinned to the top band: floor, multiplier, product.
    /// Subscribes to ScoreManager.ScoreUpdated for zero-alloc refresh.
    /// </summary>
    public sealed class HUDController : MonoBehaviour
    {
        [Header("Text Fields")]
        [SerializeField] private TextMeshProUGUI floorText;
        [SerializeField] private TextMeshProUGUI multiplierText;
        [SerializeField] private TextMeshProUGUI productText;

        void OnEnable()
        {
            ScoreManager.ScoreUpdated += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            ScoreManager.ScoreUpdated -= Refresh;
        }

        private void Refresh()
        {
            if (ScoreManager.Instance == null) return;

            // TMP SetText(string, float) avoids GC allocation.
            if (floorText != null)
                floorText.SetText("Floor: {0}", ScoreManager.Instance.CurrentFloor);

            if (multiplierText != null)
                multiplierText.SetText("x{0}", ScoreManager.Instance.CurrentMultiplier);

            if (productText != null)
                productText.SetText("{0}", ScoreManager.Instance.CurrentProduct);
        }
    }
}
