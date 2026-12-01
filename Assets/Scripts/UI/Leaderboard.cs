using System;
using System.Collections.Generic;
using StuckShift.UI;

/// <summary>
/// Short helper over the real leaderboard (StuckShift.UI.LeaderboardStore).
/// Runs are already submitted by ScoreManager when the player dies, so you
/// normally do not need to call Add yourself. Kept so UI code can use the
/// simple score/floor view without touching the store.
/// </summary>
public static class Leaderboard
{
    /// <summary>Rows the main menu leaderboard art has room for.</summary>
    public const int MaxEntries = 5;

    [Serializable]
    public class Entry
    {
        public string username;
        public int score;
        public int floor;
        public int multiplier;
    }

    public static List<Entry> GetEntries()
    {
        var result = new List<Entry>();
        IReadOnlyList<LeaderboardEntry> entries = LeaderboardStore.GetEntries();
        for (int i = 0; i < entries.Count && i < MaxEntries; i++)
        {
            LeaderboardEntry e = entries[i];
            result.Add(new Entry { username = e.username, score = e.score, floor = e.floor, multiplier = e.multiplier });
        }
        return result;
    }

    /// <summary>Submits a run for the current player name.</summary>
    public static void Add(int score, int floor, int multiplier = 1)
    {
        if (score <= 0 && floor <= 0) return; // nothing worth saving
        LeaderboardStore.SubmitRun(LeaderboardStore.GetCurrentUsername(), score, floor, multiplier);
    }

    public static void Clear()
    {
        LeaderboardStore.Clear();
    }
}
