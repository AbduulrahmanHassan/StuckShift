using System.Collections.Generic;
using System.Text;
using StuckShift.UI;
using TMPro;
using UnityEngine;

/// <summary>
/// Fills the leaderboard's text columns each time the panel is shown.
/// Put this on the leaderboard panel.
/// Data comes from LeaderboardStore (the same runs the death card shows).
/// </summary>
public class LeaderboardPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text rankColumn;
    [Tooltip("Optional. When empty, the player's name is shown next to the rank instead.")]
    [SerializeField] private TMP_Text nameColumn;
    [SerializeField] private TMP_Text scoreColumn;
    [SerializeField] private TMP_Text floorColumn;

    [Tooltip("How many rows the art has room for.")]
    [SerializeField, Min(1)] private int rowsToShow = Leaderboard.MaxEntries;

    private void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (rankColumn == null || scoreColumn == null || floorColumn == null)
        {
            Debug.LogWarning("LeaderboardPanel: assign the rank, score and floor text columns.", this);
            return;
        }

        IReadOnlyList<LeaderboardEntry> entries = LeaderboardStore.GetEntries();
        var ranks = new StringBuilder();
        var names = new StringBuilder();
        var scores = new StringBuilder();
        var floors = new StringBuilder();

        for (int i = 0; i < rowsToShow; i++)
        {
            bool filled = entries != null && i < entries.Count;
            string rank = (i + 1).ToString();
            string user = filled ? entries[i].username : "---";

            ranks.AppendLine(nameColumn != null ? rank : $"{rank}. {user}");
            names.AppendLine(user);
            scores.AppendLine(filled ? entries[i].score.ToString() : "---");
            floors.AppendLine(filled ? entries[i].floor.ToString() : "---");
        }

        rankColumn.text = ranks.ToString().TrimEnd();
        if (nameColumn != null) nameColumn.text = names.ToString().TrimEnd();
        scoreColumn.text = scores.ToString().TrimEnd();
        floorColumn.text = floors.ToString().TrimEnd();
    }
}
