using UnityEngine;
using StuckShift.Data;

[CreateAssetMenu(
    fileName = "GeneratorSettings",
    menuName = "Stuck Shift/Generator Settings"
)]
public class GeneratorSettings : ScriptableObject
{
    [Header("SINGLE SOURCE OF TRUTH (optional but recommended)")]
    [Tooltip("If assigned, worldWidth and playerWidth are copied from it in the editor, " +
             "so fit rules always match the real key.")]
    public MovementSettings movementSettings;

    [Header("RISING FLOOR")]

    [Tooltip("Rising speed (units/second) during the tutorial floors.")]
    [Min(0f)]
    public float initialRisingSpeed = 0.5f;

    [Tooltip("Speed added each time the player enters a new zone after the tutorial.")]
    [Min(0f)]
    public float risingSpeedIncreasePerZone = 0.25f;

    [Tooltip("Zone progression never makes the floor faster than this. " +
             "Accepted gambles multiply on top of it and CAN go past it.")]
    [Min(0f)]
    public float maxRisingSpeed = 2f;


    [Header("SHIFT GAMBLE")]

    [Tooltip("A gamble starts the first time the player reaches every Nth floor (100, 200, ...).")]
    [Min(1)]
    public int gambleEveryFloors = 100;

    [Tooltip("Each accepted gamble adds one permanent tier. Rising speed is multiplied by " +
             "(1 + tiers x this). 0.15 = +15% per accepted gamble. No cap.")]
    [Min(0f)]
    public float gambleSpeedBonusPerTier = 0.15f;

    [Header("PLAYFIELD")]

    [Min(1f)]
    public float worldWidth = 10f;


    [Header("PLATFORM WIDTH")]

    [Min(0.1f)]
    public float minPlatformWidth = 2f;

    [Min(0.1f)]
    public float maxPlatformWidth = 3.5f;


    [Header("ROW GENERATION")]

    [Min(0.1f)]
    public float minVerticalGap = 1.5f;

    [Min(0.1f)]
    public float maxVerticalGap = 2f;

    [Range(1, 2)]
    public int minPlatformsPerRow = 1;

    [Range(1, 2)]
    public int maxPlatformsPerRow = 2;


    [Header("PLAYER FIT")]

    [Tooltip("Width of the key. Platforms are never narrower than this, holes always wider.")]
    [Min(0.1f)]
    public float playerWidth = 2f;

    [Tooltip("Holes are at least this wide (forced above playerWidth).")]
    [Min(0.1f)]
    public float minimumHoleWidth = 2.5f;


    [Header("GENERATION DISTANCE")]

    [Min(1f)]
    public float spawnAheadDistance = 20f;

    [Min(1f)]
    public float recycleBelowDistance = 15f;


    [Header("GENERATION SAFETY")]

    [Min(1)]
    public int maxGenerationAttempts = 30;


    [Header("DETERMINISTIC GENERATION")]

    [Tooltip("Off = a new random layout every run. Turn on only to replay one layout while testing.")]
    public bool useFixedSeed = false;

    public int fixedSeed = 12345;


    [Header("GAME PROGRESSION")]

    [Min(1)]
    public int tutorialFloorCount = 50;

    [Min(1)]
    public int floorsPerZone = 50;

    [Header("ZONE ORDER")]

    [Tooltip("Zones after the Clean tutorial floors, in this exact order (one stretch of Floors Per Zone each).")]
    public PlatformZone[] fixedZoneOrder =
    {
        PlatformZone.Dust,
        PlatformZone.Coffee,
        PlatformZone.Soda,
        PlatformZone.Hair,
        PlatformZone.Crumbs
    };

    [Tooltip("After the fixed order runs out, each stretch is picked at random from these (never the same zone twice in a row).")]
    public PlatformZone[] randomZones =
    {
        PlatformZone.Coffee,
        PlatformZone.Soda,
        PlatformZone.Hair,
        PlatformZone.Crumbs,
        PlatformZone.Dust
    };

    [Header("DIFFICULTY PROGRESSION")]

    public bool enableDifficultyProgression = true;

    [Min(0.1f)]
    public float maxDifficultyVerticalGap = 2.3f;

    [Min(0.1f)]
    public float minPlatformWidthAtMaxDifficulty = 2f;

    [Min(0.1f)]
    public float maxPlatformWidthAtMaxDifficulty = 2.8f;

    [Min(0f)]
    public float additionalHoleWidthAtMaxDifficulty = 0.8f;


    /// <summary>Key width the generator should fit around.</summary>
    public float KeyWidth =>
        movementSettings != null ? movementSettings.KeyWidth : playerWidth;


    private void OnValidate()
    {
        // Sync from movement settings so the two can never drift apart.
        if (movementSettings != null)
        {
            worldWidth = movementSettings.PlayfieldWidth;
            playerWidth = movementSettings.KeyWidth;
        }

        // Fit rules: platforms >= key, holes > key.
        float keyW = Mathf.Max(0.1f, playerWidth);

        minPlatformWidth = Mathf.Max(keyW, minPlatformWidth);
        maxPlatformWidth = Mathf.Max(minPlatformWidth, maxPlatformWidth);

        minPlatformWidthAtMaxDifficulty =
            Mathf.Max(keyW, minPlatformWidthAtMaxDifficulty);

        maxPlatformWidthAtMaxDifficulty =
            Mathf.Max(minPlatformWidthAtMaxDifficulty, maxPlatformWidthAtMaxDifficulty);

        minimumHoleWidth = Mathf.Max(keyW * 1.2f, minimumHoleWidth);

        minVerticalGap = Mathf.Max(0.1f, minVerticalGap);
        maxVerticalGap = Mathf.Max(minVerticalGap, maxVerticalGap);

        maxPlatformsPerRow = Mathf.Clamp(
            maxPlatformsPerRow,
            minPlatformsPerRow,
            2
        );

        maxDifficultyVerticalGap = Mathf.Max(
            maxVerticalGap,
            maxDifficultyVerticalGap
        );

        additionalHoleWidthAtMaxDifficulty = Mathf.Max(
            0f,
            additionalHoleWidthAtMaxDifficulty
        );

        // The cap can never be below the starting speed.
        maxRisingSpeed = Mathf.Max(initialRisingSpeed, maxRisingSpeed);

        // Two platforms + one hole must fit on the screen at max difficulty.
        float needed =
            minPlatformWidthAtMaxDifficulty * 2f +
            minimumHoleWidth +
            additionalHoleWidthAtMaxDifficulty;

        if (worldWidth < needed)
        {
            Debug.LogWarning(
                "GeneratorSettings: two platforms and a hole need " + needed +
                " units at max difficulty but worldWidth is " + worldWidth +
                ". Two-platform rows will fall back to one platform.",
                this
            );
        }

        // Gaps must stay clearable by a full-speed jump.
        if (movementSettings != null &&
            maxDifficultyVerticalGap > movementSettings.MaxJumpHeight * 0.85f)
        {
            Debug.LogWarning(
                "GeneratorSettings: maxDifficultyVerticalGap (" + maxDifficultyVerticalGap +
                ") is too close to the full-speed jump height (" +
                movementSettings.MaxJumpHeight + ").",
                this
            );
        }

        if (movementSettings != null &&
            maxVerticalGap > movementSettings.MinJumpHeight + movementSettings.LandTolerance)
        {
            Debug.LogWarning(
                "GeneratorSettings: maxVerticalGap (" + maxVerticalGap +
                ") needs more than a standing jump. Early floors may be unclimbable " +
                "from a standstill.",
                this
            );
        }
    }
}