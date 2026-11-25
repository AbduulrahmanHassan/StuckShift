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
        [Tooltip("If true, saved high scores in PlayerPrefs are cleared when the game or play session ends.")]
        [SerializeField] private bool resetScoreOnQuit = true;

        public static ScoreManager Instance { get; private set; }

        public int CurrentFloor { get; private set; }
        public int CurrentMultiplier { get; private set; } = 1;
        public int CurrentProduct => CurrentFloor * CurrentMultiplier;
        public int BestScore { get; private set; }
        public int BestFloor { get; private set; }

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
            GameEvents.PlayerDied += OnPlayerDied;
        }

        private void OnDisable()
        {
            GameEvents.RunStarted -= OnRunStarted;
            GameEvents.FloorChanged -= OnFloorChanged;
            GameEvents.GambleAccepted -= OnGambleAccepted;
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
            CurrentMultiplier = 1;
            BestScore = 0;
            BestFloor = 0;
            PlayerPrefs.DeleteKey(BEST_SCORE_KEY);
            PlayerPrefs.DeleteKey(BEST_FLOOR_KEY);
            PlayerPrefs.Save();
            ScoreUpdated?.Invoke();
        }

        public void ResetCurrentRun()
        {
            CurrentFloor = 0;
            CurrentMultiplier = 1;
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
            CurrentFloor = floor;
            ScoreUpdated?.Invoke();
        }

        private void OnGambleAccepted(int newMultiplier)
        {
            CurrentMultiplier = newMultiplier;
            ScoreUpdated?.Invoke();
        }

        private void OnPlayerDied(int floor, int multiplier, int finalScore)
        {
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
