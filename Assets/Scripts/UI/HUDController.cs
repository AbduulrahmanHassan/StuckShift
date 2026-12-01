using UnityEngine;
using TMPro;

namespace StuckShift.UI
{
    /// <summary>
    /// HUD overlay pinned to the top band: floor, multiplier, product (score).
    /// Subscribes to ScoreManager.ScoreUpdated for zero-alloc refresh.
    /// </summary>
    public sealed class HUDController : MonoBehaviour
    {
        [Header("Text Fields")]
        [SerializeField] private TextMeshProUGUI floorText;
        [SerializeField] private TextMeshProUGUI multiplierText;
        [SerializeField] private TextMeshProUGUI productText;

        [Header("Formats ({0} = the number)")]
        [Tooltip("Use \"{0}\" when the frame sprite already has the word \"Floor:\" drawn on it.")]
        [SerializeField] private string floorFormat = "Floor: {0}";
        [SerializeField] private string multiplierFormat = "x{0}";
        [Tooltip("Use \"{0}\" when the score frame already has its own \"Score:\" label.")]
        [SerializeField] private string productFormat = "{0}";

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
                floorText.SetText(floorFormat, ScoreManager.Instance.CurrentFloor);

            if (multiplierText != null)
                multiplierText.SetText(multiplierFormat, ScoreManager.Instance.CurrentMultiplier);

            if (productText != null)
                productText.SetText(productFormat, ScoreManager.Instance.CurrentProduct);
        }
    }
}
