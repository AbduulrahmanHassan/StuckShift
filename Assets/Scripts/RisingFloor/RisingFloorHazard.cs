using System.Collections.Generic;
using UnityEngine;
using StuckShift.Player;
using StuckShift.Shared;
using StuckShift.UI;

/// <summary>
/// A hazard that rises forever and kills the player when it touches them.
///
/// Speed is zone-based: it is set from the player's highest floor
/// (GameEvents.FloorChanged) and only changes when that floor enters a new zone.
/// All tuning lives in GeneratorSettings ("RISING FLOOR" header).
///
/// Scene setup: put this on a GameObject with a BoxCollider2D (Is Trigger on)
/// that spans the playfield width. The TOP of the box is the deadly edge.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class RisingFloorHazard : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private GeneratorSettings settings;

    [Tooltip("Existing death flow. The hazard calls TriggerDeath() on it.")]
    [SerializeField] private GameplayRunController runController;

    [Tooltip("Optional. The CameraTarget object. When the camera climbs, the floor is pulled up " +
             "to stay the camera's Rising Floor Offset below it, so it never drops off the bottom of the screen.")]
    [SerializeField] private UpwardCameraTarget cameraTarget;

    private BoxCollider2D hazardCollider;
    private readonly List<Collider2D> overlapHits = new List<Collider2D>();
    private ContactFilter2D overlapFilter;

    private float currentSpeed;
    private int currentFloor;
    private int gambleTier;     // +1 per accepted gamble, never resets during a run
    private bool isStopped;     // player died
    private bool isPaused;      // gamble countdown running

    /// <summary>Current rising speed in units per second (read-only, for debugging/UI).</summary>
    public float CurrentSpeed => currentSpeed;

    private void Awake()
    {
        hazardCollider = GetComponent<BoxCollider2D>();

        // Must be a trigger so it never physically pushes anything.
        hazardCollider.isTrigger = true;

        // Find every collider we overlap, including triggers.
        overlapFilter = new ContactFilter2D
        {
            useTriggers = true
        };

        if (settings == null || runController == null)
        {
            Debug.LogError("RisingFloorHazard: assign GeneratorSettings and GameplayRunController.", this);
            enabled = false;
            return;
        }

        UpdateSpeed();
    }

    private void OnEnable()
    {
        GameEvents.RunStarted += OnRunStarted;
        GameEvents.FloorChanged += OnFloorChanged;
        GameEvents.PlayerDied += OnPlayerDied;
        GameEvents.GambleStarted += OnGambleStarted;
        GameEvents.GambleAccepted += OnGambleAccepted;
        GameEvents.GambleIgnored += OnGambleIgnored;
    }

    private void OnDisable()
    {
        GameEvents.RunStarted -= OnRunStarted;
        GameEvents.FloorChanged -= OnFloorChanged;
        GameEvents.PlayerDied -= OnPlayerDied;
        GameEvents.GambleStarted -= OnGambleStarted;
        GameEvents.GambleAccepted -= OnGambleAccepted;
        GameEvents.GambleIgnored -= OnGambleIgnored;
    }

    private void Update()
    {
        // Frozen after death and during the gamble countdown (the choice can't kill).
        if (isStopped || isPaused) return;

        // Move up at a constant speed, independent of the player.
        Vector3 position = transform.position;
        position.y += currentSpeed * Time.deltaTime;

        // If the camera has climbed ahead of us, jump up to stay just below it.
        // Uses the camera's own offset, so as soon as we rise again we push the camera too.
        if (cameraTarget != null)
        {
            position.y = Mathf.Max(position.y, cameraTarget.LowestFloorY);
        }

        transform.position = position;

        CheckForPlayer();
    }

    /// <summary>
    /// Same approach the project already uses for landing detection:
    /// ask physics what overlaps us, then look for the player on it.
    /// </summary>
    private void CheckForPlayer()
    {
        int count = hazardCollider.Overlap(overlapFilter, overlapHits);

        for (int i = 0; i < count; i++)
        {
            if (overlapHits[i].GetComponentInParent<PlayerMotor>() != null)
            {
                isStopped = true;
                runController.TriggerDeath();
                return;
            }
        }
    }

    // ---------- Speed progression ----------

    /// <summary>
    /// 0 = tutorial, 1 = first zone after the tutorial, 2 = second zone, ...
    /// Uses the same floor ranges as PlatformRowGenerator.GetZoneForFloor.
    /// </summary>
    private int GetZoneIndex(int floor)
    {
        if (floor < settings.tutorialFloorCount)
            return 0;

        int floorsPerZone = Mathf.Max(1, settings.floorsPerZone);
        return 1 + (floor - settings.tutorialFloorCount) / floorsPerZone;
    }

    /// <summary>Zone-based speed, capped at maxRisingSpeed.</summary>
    private float GetZoneSpeed(int floor)
    {
        float speed =
            settings.initialRisingSpeed +
            GetZoneIndex(floor) * settings.risingSpeedIncreasePerZone;

        return Mathf.Min(speed, settings.maxRisingSpeed);
    }

    /// <summary>
    /// Zone speed (capped) x gamble bonus (not capped).
    /// e.g. 2 accepted gambles at +15% each: zoneSpeed x 1.30.
    /// </summary>
    private void UpdateSpeed()
    {
        float gambleBonus = 1f + gambleTier * settings.gambleSpeedBonusPerTier;
        currentSpeed = GetZoneSpeed(currentFloor) * gambleBonus;
    }

    // ---------- Event handlers ----------

    private void OnFloorChanged(int floor)
    {
        // The counter only ever reports a new HIGHEST floor, so the speed only goes up.
        currentFloor = floor;
        UpdateSpeed();
    }

    private void OnRunStarted()
    {
        isStopped = false;
        isPaused = false;
        currentFloor = 0;
        gambleTier = 0;
        UpdateSpeed();
    }

    private void OnGambleStarted()
    {
        isPaused = true;
    }

    private void OnGambleAccepted(int newMultiplier)
    {
        gambleTier++;
        UpdateSpeed();
        isPaused = false;
    }

    private void OnGambleIgnored()
    {
        isPaused = false;
    }

    private void OnPlayerDied(int floor, int multiplier, int finalScore)
    {
        // Covers the other death cause too (falling), so the floor freezes either way.
        isStopped = true;
    }
}
