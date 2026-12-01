using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Local top-runs table, saved with PlayerPrefs. Not attached to any object.
/// Call Leaderboard.Add(score, floor) once when a run ends.
/// </summary>
public static class Leaderboard
{
    public const int MaxEntries = 5;
    private const string SaveKey = "StuckShift.Leaderboard";

    [Serializable]
    public class Entry
    {
        public int score;
        public int floor;
    }

    [Serializable]
    private class SaveData
    {
        public List<Entry> entries = new List<Entry>();
    }

    public static List<Entry> GetEntries()
    {
        return Load().entries;
    }

    public static void Add(int score, int floor)
    {
        if (score <= 0 && floor <= 0) return; // nothing worth saving

        SaveData data = Load();
        data.entries.Add(new Entry { score = score, floor = floor });

        // Highest score first. Equal scores are ordered by floor.
        data.entries.Sort((a, b) => a.score != b.score
            ? b.score.CompareTo(a.score)
            : b.floor.CompareTo(a.floor));

        if (data.entries.Count > MaxEntries)
            data.entries.RemoveRange(MaxEntries, data.entries.Count - MaxEntries);

        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }

    private static SaveData Load()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");
        if (string.IsNullOrEmpty(json)) return new SaveData();
        return JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
    }
}
