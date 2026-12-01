using System;
using System.Collections.Generic;

namespace StuckShift.UI
{
    [Serializable]
    public sealed class LeaderboardEntry
    {
        public string username;
        public int score;
        public int floor;
        public int multiplier;
        public long utcTicks;
        /// <summary>UGS player id for global (online) entries; empty for local runs.</summary>
        public string playerId;
    }

    /// <summary>
    /// Pure ranking model: insert a run, sort it, and keep only the top N entries.
    /// </summary>
    public sealed class LeaderboardModel
    {
        readonly int _maxEntries;
        readonly List<LeaderboardEntry> _entries;

        public LeaderboardModel(int maxEntries, IEnumerable<LeaderboardEntry> seedEntries = null)
        {
            _maxEntries = Math.Max(1, maxEntries);
            _entries = seedEntries != null ? new List<LeaderboardEntry>(seedEntries) : new List<LeaderboardEntry>();
            _entries.Sort(CompareEntries);

            if (_entries.Count > _maxEntries)
            {
                _entries.RemoveRange(_maxEntries, _entries.Count - _maxEntries);
            }
        }

        public IReadOnlyList<LeaderboardEntry> Entries => _entries;

        public int Submit(LeaderboardEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            entry.username = NormalizeUsername(entry.username);

            int existingIndex = FindIndexByUsername(entry.username);
            if (existingIndex >= 0)
            {
                LeaderboardEntry existing = _entries[existingIndex];
                if (CompareEntries(entry, existing) >= 0)
                {
                    return 0;
                }

                _entries[existingIndex] = entry;
            }
            else
            {
                _entries.Add(entry);
            }

            _entries.Sort(CompareEntries);

            int index = _entries.IndexOf(entry);
            bool kept = index >= 0 && index < _maxEntries;

            if (_entries.Count > _maxEntries)
            {
                _entries.RemoveRange(_maxEntries, _entries.Count - _maxEntries);
            }

            return kept ? index + 1 : 0;
        }

        public static int CompareEntries(LeaderboardEntry a, LeaderboardEntry b)
        {
            if (ReferenceEquals(a, b))
            {
                return 0;
            }

            if (a == null) return 1;
            if (b == null) return -1;

            int byScore = b.score.CompareTo(a.score);
            if (byScore != 0) return byScore;

            int byFloor = b.floor.CompareTo(a.floor);
            if (byFloor != 0) return byFloor;

            return b.utcTicks.CompareTo(a.utcTicks);
        }

        public static string NormalizeUsername(string username)
        {
            return string.IsNullOrWhiteSpace(username) ? "Player" : username.Trim();
        }

        int FindIndexByUsername(string username)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (string.Equals(_entries[i].username, username, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
