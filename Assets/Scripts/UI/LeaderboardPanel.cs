using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// Fills the leaderboard's three text columns each time the panel is shown.
/// Put this on the leaderboard panel.
/// </summary>
public class LeaderboardPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text rankColumn;
    [SerializeField] private TMP_Text scoreColumn;
    [SerializeField] private TMP_Text floorColumn;

    private void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (rankColumn == null || scoreColumn == null || floorColumn == null)
        {
            Debug.LogWarning("LeaderboardPanel: assign all three text columns.", this);
            return;
        }

        List<Leaderboard.Entry> entries = Leaderboard.GetEntries();
        var ranks = new StringBuilder();
        var scores = new StringBuilder();
        var floors = new StringBuilder();

        for (int i = 0; i < Leaderboard.MaxEntries; i++)
        {
            bool filled = i < entries.Count;
            ranks.AppendLine((i + 1).ToString());
            scores.AppendLine(filled ? entries[i].score.ToString() : "---");
            floors.AppendLine(filled ? entries[i].floor.ToString() : "---");
        }

        rankColumn.text = ranks.ToString().TrimEnd();
        scoreColumn.text = scores.ToString().TrimEnd();
        floorColumn.text = floors.ToString().TrimEnd();
    }
}
