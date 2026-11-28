using UnityEngine;
using UnityEngine.SceneManagement;
using StuckShift.Shared;
using StuckShift.Player;

namespace StuckShift.UI
{
    /// <summary>
    /// Bridges game systems (PlayerMotor, PlatformRowGenerator) → UI events (GameEvents).
    /// Monitors landings to detect floor changes and zone transitions,
    /// then fires GameEvents so HUD, ZoneLabel, DeathCard, etc. react.
    /// Attach to a [UI_Managers] object in the Game scene alongside ScoreManager.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class GameplayRunController : MonoBehaviour
    {
        [Header("References (auto-found if left empty)")]
        [SerializeField] private PlayerMotor playerMotor;
        [SerializeField] private PlatformRowGenerator rowGenerator;

        [Header("Death Detection")]
        [Tooltip("If the player falls this far below their highest platform, they die.")]
        [SerializeField] private float fallDeathThreshold = 6f;

        [Header("Combo (Icy Tower style)")]
        [Tooltip("A landing that climbs at least this many floors is a combo jump.")]
        [SerializeField, Min(2)] private int comboMinFloors = 2;

        [Tooltip("The combo breaks if no combo jump lands within this many seconds.")]
        [SerializeField, Min(0.5f)] private float comboTimeout = 3f;

        [Tooltip("The combo multiplier never goes above this.")]
        [SerializeField, Min(2)] private int maxComboMultiplier = 10;

        private Collider2D playerCollider;
        private int highestFloor;

        // Combo state
        private int lastLandedFloor = -1;     // the starting platform is floor -1
        private int comboJumps;               // consecutive combo jumps in the current chain
        private int comboMultiplier = 1;      // x1 = no combo
        private float comboTimer;
        private bool gamblePaused;
        private string currentZone = "Clean";
        private float highestLandedY;
        private bool isDead;
        private bool runStarted;

        private void Awake()
        {
            FindReferences();
        }

        private void OnEnable()
        {
            PlayerGameplayEvents.Landed += OnPlayerLanded;
            GameEvents.RestartRequested += OnRestartRequested;
            GameEvents.GambleStarted += OnGambleStarted;
            GameEvents.GambleAccepted += OnGambleEnded;
            GameEvents.GambleIgnored += OnGambleIgnored;
        }

        private void OnDisable()
        {
            PlayerGameplayEvents.Landed -= OnPlayerLanded;
            GameEvents.RestartRequested -= OnRestartRequested;
            GameEvents.GambleStarted -= OnGambleStarted;
            GameEvents.GambleAccepted -= OnGambleEnded;
            GameEvents.GambleIgnored -= OnGambleIgnored;
        }

        // The combo timer waits while the gamble countdown has everything frozen.
        private void OnGambleStarted() => gamblePaused = true;
        private void OnGambleEnded(int newMultiplier) => gamblePaused = false;
        private void OnGambleIgnored() => gamblePaused = false;

        private void Start()
        {
            ResetTracking();
            GameEvents.RaiseRunStarted();
            runStarted = true;

            // Initial floor & zone broadcast
            GameEvents.RaiseFloorChanged(0);
            GameEvents.RaiseZoneChanged("Clean");
        }

        private void Update()
        {
            if (!runStarted || isDead || playerMotor == null) return;

            CheckFallDeath();
            UpdateComboTimer();
        }

        /// <summary>
        /// When the player lands, find which PlatformFloorMarker they landed on
        /// by checking the nearest platform beneath them.
        /// </summary>
        private void OnPlayerLanded()
        {
            if (isDead || playerMotor == null) return;

            int landedFloor = FindCurrentFloor();
            if (landedFloor < 0) return;

            // Track highest Y for fall death detection.
            float playerFeetY = GetPlayerFeetY();
            if (playerFeetY > highestLandedY)
            {
                highestLandedY = playerFeetY;
            }

            // Combo first, so this landing's floors are scored with the right multiplier.
            UpdateCombo(landedFloor);

            // Only fire events if the player reaches a new highest floor.
            if (landedFloor <= highestFloor) return;

            highestFloor = landedFloor;
            GameEvents.RaiseFloorChanged(highestFloor);

            UpdateZone(highestFloor);
        }

        // ---------- Combo ----------

        /// <summary>
        /// Icy Tower rules: consecutive landings that each climb comboMinFloors+ floors build a chain.
        /// 1st combo jump starts the chain (x1), 2nd = x2, 3rd = x3 ... up to maxComboMultiplier.
        /// A landing that climbs less (or goes down) ends the chain.
        /// </summary>
        private void UpdateCombo(int landedFloor)
        {
            int climbed = landedFloor - lastLandedFloor;
            lastLandedFloor = landedFloor;

            if (climbed >= comboMinFloors)
            {
                comboJumps++;
                comboTimer = comboTimeout;
            }
            else
            {
                comboJumps = 0;
            }

            SetComboMultiplier(comboJumps >= 2 ? Mathf.Min(comboJumps, maxComboMultiplier) : 1);
        }

        private void UpdateComboTimer()
        {
            if (comboJumps == 0 || gamblePaused) return;

            comboTimer -= Time.deltaTime;
            if (comboTimer <= 0f)
            {
                comboJumps = 0;
                SetComboMultiplier(1);
            }
        }

        private void SetComboMultiplier(int multiplier)
        {
            if (multiplier == comboMultiplier) return;

            comboMultiplier = multiplier;
            GameEvents.RaiseComboChanged(comboMultiplier);
        }

        /// <summary>
        /// Find the floor index of the platform the player is standing on
        /// by checking colliders directly under the player's feet.
        /// </summary>
        private int FindCurrentFloor()
        {
            if (playerMotor == null) return -1;

            if (playerCollider == null)
            {
                playerCollider = playerMotor.GetComponent<Collider2D>();
            }

            float feetY = GetPlayerFeetY();
            float centerX = playerCollider != null ? playerCollider.bounds.center.x : playerMotor.transform.position.x;
            float checkWidth = playerMotor.KeyWidth * 1.1f;

            // Probe a small area around and just beneath the player's feet
            Collider2D[] hits = Physics2D.OverlapBoxAll(
                new Vector2(centerX, feetY - 0.05f),
                new Vector2(checkWidth, 0.4f),
                0f
            );

            PlatformFloorMarker bestMarker = null;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null || hit == playerCollider) continue;

                PlatformFloorMarker marker = hit.GetComponent<PlatformFloorMarker>();
                if (marker == null)
                {
                    marker = hit.GetComponentInParent<PlatformFloorMarker>();
                }

                if (marker != null)
                {
                    float surfaceY = hit.bounds.max.y;
                    float dist = Mathf.Abs(surfaceY - feetY);
                    if (dist < bestDistance)
                    {
                        bestDistance = dist;
                        bestMarker = marker;
                    }
                }
            }

            return bestMarker != null ? bestMarker.FloorIndex : -1;
        }

        private float GetPlayerFeetY()
        {
            if (playerCollider != null)
            {
                return playerCollider.bounds.min.y;
            }

            return playerMotor != null ? playerMotor.transform.position.y - 0.32f : 0f;
        }

        /// <summary>
        /// Query the PlatformRowGenerator for the zone at this floor.
        /// Fire ZoneChanged if it's a new zone.
        /// </summary>
        private void UpdateZone(int floor)
        {
            if (rowGenerator == null) return;

            PlatformZone zone = rowGenerator.GetZoneForFloor(floor);
            string zoneName = zone.ToString();

            if (zoneName == currentZone) return;

            currentZone = zoneName;
            GameEvents.RaiseZoneChanged(currentZone);
        }

        /// <summary>
        /// If the player falls too far below their highest landed position, trigger death.
        /// </summary>
        private void CheckFallDeath()
        {
            if (playerMotor == null) return;

            float playerFeetY = GetPlayerFeetY();

            if (playerFeetY < highestLandedY - fallDeathThreshold)
            {
                TriggerDeath();
            }
        }

        public void TriggerDeath()
        {
            if (isDead) return;

            isDead = true;

            // End any running combo; points it earned are already banked.
            comboJumps = 0;
            SetComboMultiplier(1);

            // Final score comes from ScoreManager, which banks combo bonus as you climb.
            ScoreManager score = ScoreManager.Instance;
            int multiplier = score != null ? score.GambleMultiplier : 1;
            int finalScore = score != null ? score.CurrentProduct : highestFloor;
            GameEvents.RaisePlayerDied(highestFloor, multiplier, finalScore);

            // Hide the player and stop all input/movement until the scene restarts.
            if (playerMotor != null)
            {
                playerMotor.gameObject.SetActive(false);
            }
        }

        private void OnRestartRequested()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void ResetTracking()
        {
            highestFloor = 0;
            currentZone = "Clean";
            highestLandedY = GetPlayerFeetY();
            lastLandedFloor = -1;
            comboJumps = 0;
            comboMultiplier = 1;
            comboTimer = 0f;
            gamblePaused = false;
            isDead = false;
            runStarted = false;
        }

        private void FindReferences()
        {
            if (playerMotor == null)
            {
                playerMotor = FindFirstObjectByType<PlayerMotor>();
            }

            if (playerMotor != null && playerCollider == null)
            {
                playerCollider = playerMotor.GetComponent<Collider2D>();
            }

            if (rowGenerator == null)
            {
                rowGenerator = FindFirstObjectByType<PlatformRowGenerator>();
            }

            if (playerMotor == null)
            {
                Debug.LogWarning("[GameplayRunController] PlayerMotor not found. Floor detection disabled.", this);
            }

            if (rowGenerator == null)
            {
                Debug.LogWarning("[GameplayRunController] PlatformRowGenerator not found. Zone detection disabled.", this);
            }
        }
    }
}
