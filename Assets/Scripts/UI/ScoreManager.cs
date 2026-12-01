using System;
using UnityEngine;
using StuckShift.Shared;

namespace StuckShift.UI
{
    /// <summary>
    /// Single source of truth for floor, multiplier, product score, and local best.
    /// Other UI scripts read the public properties.
    /// Singleton — access via ScoreManager.Instance.
    /// </summary>
    public sealed class ScoreManager : MonoBehaviour
    {
        private const string BEST_SCORE_KEY = "StuckShift_BestScore";
        private const string BEST_FLOOR_KEY = "StuckShift_BestFloor";

        [Header("Persistence Options")]
        [Tooltip("If true, best score AND the whole leaderboard (plus the saved player name) are wiped when the game " +
                 "or play session ends. Leave off so the leaderboard persists; use ResetAllScores() for a manual reset.")]
        [SerializeField] private bool resetScoreOnQuit = false;

        public static ScoreManager Instance { get; private set; }

        public int CurrentFloor { get; private set; }

        /// <summary>From accepted Shift gambles (x1, x2, x4 ...). Permanent for the run.</summary>
        public int GambleMultiplier { get; private set; } = 1;

        /// <summary>From the current combo chain (x1 = no combo). Temporary.</summary>
        public int ComboMultiplier { get; private set; } = 1;

        /// <summary>Extra floors earned by climbing during combos. Banked, never lost.</summary>
        public int ComboBonusFloors { get; private set; }

        /// <summary>What new floors are worth right now (shown on the HUD): gamble x combo.</summary>
        public int CurrentMultiplier => GambleMultiplier * ComboMultiplier;

        /// <summary>
        /// Score = (floors + banked combo bonus) x gamble multiplier.
        /// Each floor climbed during a combo counts comboMultiplier times, and a gamble still doubles everything.
        /// </summary>
        public int CurrentProduct => (CurrentFloor + ComboBonusFloors) * GambleMultiplier;
        public int BestScore { get; private set; }
        public int BestFloor { get; private set; }
        public int LastLeaderboardRank => LeaderboardStore.LastSubmittedRank;

        /// <summary>Fired after any score-related change so HUD/UI can refresh.</summary>
        public static event Action ScoreUpdated;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            LoadScores();
        }

        private void OnEnable()
        {
            GameEvents.RunStarted += OnRunStarted;
            GameEvents.FloorChanged += OnFloorChanged;
            GameEvents.GambleAccepted += OnGambleAccepted;
            GameEvents.ComboChanged += OnComboChanged;
            GameEvents.PlayerDied += OnPlayerDied;
        }

        private void OnDisable()
        {
            GameEvents.RunStarted -= OnRunStarted;
            GameEvents.FloorChanged -= OnFloorChanged;
            GameEvents.GambleAccepted -= OnGambleAccepted;
            GameEvents.ComboChanged -= OnComboChanged;
            GameEvents.PlayerDied -= OnPlayerDied;
        }

        private void OnApplicationQuit()
        {
            if (resetScoreOnQuit)
            {
                ResetAllScores();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ResetAllScores()
        {
            CurrentFloor = 0;
            GambleMultiplier = 1;
            ComboMultiplier = 1;
            ComboBonusFloors = 0;
            BestScore = 0;
            BestFloor = 0;
            PlayerPrefs.DeleteKey(BEST_SCORE_KEY);
            PlayerPrefs.DeleteKey(BEST_FLOOR_KEY);
            LeaderboardStore.Clear();
            PlayerPrefs.Save();
            ScoreUpdated?.Invoke();
        }

        public void ResetCurrentRun()
        {
            CurrentFloor = 0;
            GambleMultiplier = 1;
            ComboMultiplier = 1;
            ComboBonusFloors = 0;
            ScoreUpdated?.Invoke();
        }

        private void LoadScores()
        {
            BestScore = PlayerPrefs.GetInt(BEST_SCORE_KEY, 0);
            BestFloor = PlayerPrefs.GetInt(BEST_FLOOR_KEY, 0);
        }

        private void OnRunStarted()
        {
            ResetCurrentRun();
        }

        private void OnFloorChanged(int floor)
        {
            // Bank the combo bonus for the floors just gained (x3 combo: each floor counts 3 times).
            int gained = floor - CurrentFloor;
            if (gained > 0)
            {
                ComboBonusFloors += gained * (ComboMultiplier - 1);
            }

            CurrentFloor = floor;
            ScoreUpdated?.Invoke();
        }

        private void OnGambleAccepted(int newMultiplier)
        {
            GambleMultiplier = newMultiplier;
            ScoreUpdated?.Invoke();
        }

        private void OnComboChanged(int comboMultiplier)
        {
            ComboMultiplier = Mathf.Max(1, comboMultiplier);
            ScoreUpdated?.Invoke();
        }

        private void OnPlayerDied(int floor, int multiplier, int finalScore)
        {
            LeaderboardStore.SubmitRun(LeaderboardStore.GetCurrentUsername(), finalScore, floor, multiplier);
            // Global leaderboard (UGS). Fire-and-forget: it never throws and falls back to local when offline.
            _ = OnlineLeaderboard.SubmitAsync(LeaderboardStore.GetCurrentUsername(), finalScore, floor, multiplier);

            bool changed = false;

            if (finalScore > BestScore)
            {
                BestScore = finalScore;
                PlayerPrefs.SetInt(BEST_SCORE_KEY, BestScore);
                changed = true;
            }

            if (floor > BestFloor)
            {
                BestFloor = floor;
                PlayerPrefs.SetInt(BEST_FLOOR_KEY, BestFloor);
                changed = true;
            }

            if (changed)
            {
                PlayerPrefs.Save();
            }

            ScoreUpdated?.Invoke();
        }
    }
}
