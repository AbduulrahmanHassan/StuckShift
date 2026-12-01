using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UgsLeaderboards = Unity.Services.Leaderboards;

namespace StuckShift.UI
{
    /// <summary>
    /// Global leaderboard on Unity Gaming Services (UGS Leaderboards).
    ///
    /// - Signs the player in anonymously (one UGS player per device, no account needed).
    /// - SubmitAsync sends a finished run; the service keeps each player's best score.
    ///   Name, floor and multiplier travel as metadata so the menu can show them.
    /// - RefreshAsync downloads the top scores into <see cref="Entries"/>.
    ///
    /// Every call is safe offline: failures are logged once and the game keeps using the
    /// local LeaderboardStore, so nothing breaks without internet or before the
    /// leaderboard is deployed.
    ///
    /// The leaderboard itself is defined in Assets/Services/stuckshift_highscores.lb
    /// (deploy it once from Window > Services > Deployment).
    /// </summary>
    public static class OnlineLeaderboard
    {
        /// <summary>Must match the .lb file name (Assets/Services/stuckshift_highscores.lb).</summary>
        public const string LeaderboardId = "stuckshift_highscores";

        public const int DefaultTopCount = 10;

        [Serializable]
        private sealed class RunMetadata
        {
            public string name;
            public int floor;
            public int multiplier;
        }

        private static Task signInTask;
        private static readonly List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
        private static bool loggedOffline;

        /// <summary>Raised on the main thread after a successful download.</summary>
        public static event Action EntriesChanged;

        /// <summary>True once the global top list has been downloaded at least once.</summary>
        public static bool HasOnlineData { get; private set; }

        /// <summary>Last downloaded global top list (same model as the local leaderboard).</summary>
        public static IReadOnlyList<LeaderboardEntry> Entries => entries;

        /// <summary>UGS player id of this device once signed in (used to highlight the player's own row).</summary>
        public static string PlayerId =>
            UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn
                ? AuthenticationService.Instance.PlayerId
                : null;

        /// <summary>Starts UGS and signs in anonymously. Cheap to call many times.</summary>
        public static Task EnsureSignedInAsync()
        {
            if (signInTask == null || signInTask.IsFaulted || signInTask.IsCanceled)
                signInTask = SignInAsync();
            return signInTask;
        }

        private static async Task SignInAsync()
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
                await UnityServices.InitializeAsync();

            while (UnityServices.State == ServicesInitializationState.Initializing)
                await Task.Yield();

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        /// <summary>Sends a finished run. Fire-and-forget safe: never throws.</summary>
        public static async Task SubmitAsync(string username, int score, int floor, int multiplier)
        {
            if (score <= 0) return; // nothing worth ranking

            try
            {
                await EnsureSignedInAsync();

                var options = new UgsLeaderboards.AddPlayerScoreOptions
                {
                    Metadata = new Dictionary<string, object>
                    {
                        { "name", LeaderboardModel.NormalizeUsername(username) },
                        { "floor", floor },
                        { "multiplier", multiplier }
                    }
                };

                await UgsLeaderboards.LeaderboardsService.Instance.AddPlayerScoreAsync(LeaderboardId, score, options);
                await RefreshAsync();
            }
            catch (Exception e)
            {
                LogOffline("submit", e);
            }
        }

        /// <summary>Downloads the global top list into <see cref="Entries"/>. Never throws.</summary>
        public static async Task RefreshAsync(int count = DefaultTopCount)
        {
            try
            {
                await EnsureSignedInAsync();

                UgsLeaderboards.Models.LeaderboardScoresPage page =
                    await UgsLeaderboards.LeaderboardsService.Instance.GetScoresAsync(
                        LeaderboardId,
                        new UgsLeaderboards.GetScoresOptions { Limit = count, IncludeMetadata = true });

                entries.Clear();
                if (page?.Results != null)
                {
                    foreach (UgsLeaderboards.Models.LeaderboardEntry result in page.Results)
                        entries.Add(ToEntry(result));
                }

                HasOnlineData = true;
                loggedOffline = false;
                EntriesChanged?.Invoke();
            }
            catch (Exception e)
            {
                LogOffline("download", e);
            }
        }

        private static LeaderboardEntry ToEntry(UgsLeaderboards.Models.LeaderboardEntry result)
        {
            RunMetadata meta = null;
            if (!string.IsNullOrEmpty(result.Metadata))
            {
                try { meta = JsonUtility.FromJson<RunMetadata>(result.Metadata); }
                catch (Exception) { meta = null; }
            }

            string name = meta != null && !string.IsNullOrWhiteSpace(meta.name)
                ? meta.name
                : StripDiscriminator(result.PlayerName);

            return new LeaderboardEntry
            {
                username = LeaderboardModel.NormalizeUsername(name),
                score = (int)Math.Round(result.Score),
                floor = meta?.floor ?? 0,
                multiplier = meta?.multiplier ?? 1,
                playerId = result.PlayerId
            };
        }

        /// <summary>UGS player names look like "Name#1234"; show only the name part.</summary>
        private static string StripDiscriminator(string playerName)
        {
            if (string.IsNullOrEmpty(playerName)) return playerName;
            int hash = playerName.LastIndexOf('#');
            return hash > 0 ? playerName.Substring(0, hash) : playerName;
        }

        private static void LogOffline(string what, Exception e)
        {
            if (loggedOffline) return; // one message per offline streak, no console spam
            loggedOffline = true;
            Debug.LogWarning($"OnlineLeaderboard: could not {what} the global leaderboard, using the local one. ({e.GetType().Name}: {e.Message})");
        }

        // Fresh state when "Enter Play Mode" skips the domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            signInTask = null;
            entries.Clear();
            HasOnlineData = false;
            loggedOffline = false;
            EntriesChanged = null;
        }
    }
}
