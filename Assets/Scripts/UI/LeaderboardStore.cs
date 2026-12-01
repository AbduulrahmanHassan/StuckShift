using System;
using System.Collections.Generic;
using UnityEngine;

namespace StuckShift.UI
{
    /// <summary>
    /// Saves the local leaderboard in PlayerPrefs as JSON.
    /// </summary>
    public static class LeaderboardStore
    {
        const string PlayerPrefsKey = "StuckShift_Leaderboard_v1";
        const string PlayerNameKey = "StuckShift_PlayerName";
        public const int MaxEntries = 10;

        [Serializable]
        sealed class LeaderboardSaveData
        {
            public List<LeaderboardEntry> entries = new();
        }

        public static int LastSubmittedRank { get; private set; }

        /// <summary>Name used for a run when nobody typed one.</summary>
        public const string DefaultUsername = "Player";

        /// <summary>
        /// True only when the player really typed a name. Older builds saved the fallback "Player"
        /// whenever the field was left empty, so that value does not count as a typed name.
        /// </summary>
        public static bool HasSavedUsername
        {
            get
            {
                if (!PlayerPrefs.HasKey(PlayerNameKey)) return false;
                string saved = PlayerPrefs.GetString(PlayerNameKey, string.Empty);
                return !string.IsNullOrWhiteSpace(saved) &&
                       !string.Equals(saved.Trim(), DefaultUsername, System.StringComparison.Ordinal);
            }
        }

        public static string GetCurrentUsername()
        {
            return LeaderboardModel.NormalizeUsername(PlayerPrefs.GetString(PlayerNameKey, DefaultUsername));
        }

        public static void SetCurrentUsername(string username)
        {
            // An empty field means "no name yet": don't store the "Player" fallback.
            if (string.IsNullOrWhiteSpace(username))
            {
                PlayerPrefs.DeleteKey(PlayerNameKey);
                PlayerPrefs.Save();
                return;
            }

            PlayerPrefs.SetString(PlayerNameKey, LeaderboardModel.NormalizeUsername(username));
            PlayerPrefs.Save();
        }

        public static IReadOnlyList<LeaderboardEntry> GetEntries()
        {
            return LoadEntries();
        }

        public static int SubmitRun(string username, int score, int floor, int multiplier)
        {
            var model = new LeaderboardModel(MaxEntries, LoadEntries());
            var entry = new LeaderboardEntry
            {
                username = LeaderboardModel.NormalizeUsername(username),
                score = score,
                floor = floor,
                multiplier = multiplier,
                utcTicks = DateTime.UtcNow.Ticks
            };

            LastSubmittedRank = model.Submit(entry);
            SaveEntries(model.Entries);
            return LastSubmittedRank;
        }

        public static void Clear()
        {
            LastSubmittedRank = 0;
            PlayerPrefs.DeleteKey(PlayerPrefsKey);
            PlayerPrefs.DeleteKey(PlayerNameKey);
            PlayerPrefs.Save();
        }

        public static string SerializeEntries(IEnumerable<LeaderboardEntry> entries)
        {
            var data = new LeaderboardSaveData();
            if (entries != null)
            {
                data.entries.AddRange(entries);
            }

            return JsonUtility.ToJson(data);
        }

        public static List<LeaderboardEntry> DeserializeEntries(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<LeaderboardEntry>();
            }

            var data = JsonUtility.FromJson<LeaderboardSaveData>(json);
            return data?.entries ?? new List<LeaderboardEntry>();
        }

        static List<LeaderboardEntry> LoadEntries()
        {
            string json = PlayerPrefs.GetString(PlayerPrefsKey, string.Empty);
            return DeserializeEntries(json);
        }

        static void SaveEntries(IReadOnlyList<LeaderboardEntry> entries)
        {
            string json = SerializeEntries(entries);
            PlayerPrefs.SetString(PlayerPrefsKey, json);
            PlayerPrefs.Save();
        }
    }
}
