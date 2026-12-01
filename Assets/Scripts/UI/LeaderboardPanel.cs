using System.Collections.Generic;
using System.Text;
using StuckShift.UI;
using TMPro;
using UnityEngine;

/// <summary>
/// Fills the leaderboard's text columns each time the panel is shown.
/// Shows the global (UGS) leaderboard when it is reachable, otherwise the local one
/// (LeaderboardStore), so it always has something to show offline.
/// Put this on the leaderboard panel. Any column left empty is skipped.
/// </summary>
public class LeaderboardPanel : MonoBehaviour
{
    [Tooltip("Show the online (Unity Gaming Services) top list when it can be downloaded.")]
    [SerializeField] private bool useGlobalLeaderboard = true;

    [SerializeField] private TMP_Text rankColumn;
    [SerializeField] private TMP_Text nameColumn;
    [SerializeField] private TMP_Text scoreColumn;
    [SerializeField] private TMP_Text floorColumn;

    [Tooltip("How many rows to show (empty rows are drawn as ---).")]
    [SerializeField, Range(1, LeaderboardStore.MaxEntries)] private int rows = LeaderboardStore.MaxEntries;

    [Tooltip("Rows belonging to the name typed in the main menu are drawn in this color.")]
    [SerializeField] private Color currentPlayerColor = new Color(1f, 0.85f, 0.2f);

    private void OnEnable()
    {
        OnlineLeaderboard.EntriesChanged += Refresh;
        Refresh(); // show what we have right away (cached global list or local)

        if (useGlobalLeaderboard)
            _ = OnlineLeaderboard.RefreshAsync(rows); // redraws via EntriesChanged when it arrives
    }

    private void OnDisable()
    {
        OnlineLeaderboard.EntriesChanged -= Refresh;
    }

    public void Refresh()
    {
        if (this == null) return; // callback arrived after the panel was destroyed

        bool online = useGlobalLeaderboard && OnlineLeaderboard.HasOnlineData;
        IReadOnlyList<LeaderboardEntry> entries = online ? OnlineLeaderboard.Entries : LeaderboardStore.GetEntries();
        string me = LeaderboardStore.GetCurrentUsername();
        string myId = OnlineLeaderboard.PlayerId;
        string highlight = "#" + ColorUtility.ToHtmlStringRGB(currentPlayerColor);

        var ranks = new StringBuilder();
        var names = new StringBuilder();
        var scores = new StringBuilder();
        var floors = new StringBuilder();

        for (int i = 0; i < rows; i++)
        {
            bool filled = entries != null && i < entries.Count;
            LeaderboardEntry e = filled ? entries[i] : null;
            bool mine = filled && (online
                ? !string.IsNullOrEmpty(myId) && e.playerId == myId
                : string.Equals(e.username, me, System.StringComparison.OrdinalIgnoreCase));

            AppendCell(ranks, (i + 1).ToString(), mine, highlight);
            AppendCell(names, filled ? e.username : "---", mine, highlight);
            AppendCell(scores, filled ? e.score.ToString() : "---", mine, highlight);
            AppendCell(floors, filled ? e.floor.ToString() : "---", mine, highlight);
        }

        SetText(rankColumn, ranks);
        SetText(nameColumn, names);
        SetText(scoreColumn, scores);
        SetText(floorColumn, floors);
    }

    private static void AppendCell(StringBuilder sb, string value, bool highlighted, string color)
    {
        if (highlighted) sb.Append("<color=").Append(color).Append('>');
        sb.Append(value);
        if (highlighted) sb.Append("</color>");
        sb.Append('\n');
    }

    private static void SetText(TMP_Text column, StringBuilder sb)
    {
        if (column != null)
            column.text = sb.ToString().TrimEnd('\n');
    }
}
