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

    [Tooltip("Optional. The camera that renders the game (Main Camera). " +
             "When the camera moves up, the floor is pulled up so it never falls below the bottom of the screen.")]
    [SerializeField] private Camera gameCamera;

    private BoxCollider2D hazardCollider;
    private readonly List<Collider2D> overlapHits = new List<Collider2D>();
    private ContactFilter2D overlapFilter;

    private float currentSpeed;
    private bool isStopped;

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

        currentSpeed = GetSpeedForFloor(0);
    }

    private void OnEnable()
    {
        GameEvents.RunStarted += OnRunStarted;
        GameEvents.FloorChanged += OnFloorChanged;
        GameEvents.PlayerDied += OnPlayerDied;
    }

    private void OnDisable()
    {
        GameEvents.RunStarted -= OnRunStarted;
        GameEvents.FloorChanged -= OnFloorChanged;
        GameEvents.PlayerDied -= OnPlayerDied;
    }

    private void Update()
    {
        if (isStopped) return;

        // Move up at a constant speed, independent of the player.
        Vector3 position = transform.position;
        position.y += currentSpeed * Time.deltaTime;

        // If the camera has climbed ahead of us, jump up to the bottom edge of the screen.
        // Falling off the bottom of the screen now means touching the floor.
        if (gameCamera != null)
        {
            position.y = Mathf.Max(position.y, GetCameraBottomY());
        }

        transform.position = position;

        CheckForPlayer();
    }

    /// <summary>World Y of the bottom edge of the screen (orthographic camera).</summary>
    private float GetCameraBottomY()
    {
        return gameCamera.transform.position.y - gameCamera.orthographicSize;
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

    private float GetSpeedForFloor(int floor)
    {
        float speed =
            settings.initialRisingSpeed +
            GetZoneIndex(floor) * settings.risingSpeedIncreasePerZone;

        return Mathf.Min(speed, settings.maxRisingSpeed);
    }

    // ---------- Event handlers ----------

    private void OnFloorChanged(int floor)
    {
        // The counter only ever reports a new HIGHEST floor, so the speed only goes up.
        currentSpeed = GetSpeedForFloor(floor);
    }

    private void OnRunStarted()
    {
        isStopped = false;
        currentSpeed = GetSpeedForFloor(0);
    }

    private void OnPlayerDied(int floor, int multiplier, int finalScore)
    {
        // Covers the other death cause too (falling), so the floor freezes either way.
        isStopped = true;
    }
}
