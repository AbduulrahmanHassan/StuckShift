
using UnityEngine;

[CreateAssetMenu(
    fileName = "GeneratorSettings",
    menuName = "Stuck Shift/Generator Settings"
)]
public class GeneratorSettings : ScriptableObject
{
    [Header("PLAYFIELD")]

    [Min(1f)]
    public float worldWidth = 10f;


    [Header("PLATFORM WIDTH")]

    [Min(0.1f)]
    public float minPlatformWidth = 1.5f;

    [Min(0.1f)]
    public float maxPlatformWidth = 3f;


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

    [Min(0.1f)]
    public float playerWidth = 0.6f;

    [Min(0.1f)]
    public float minimumHoleWidth = 0.8f;


    [Header("GENERATION DISTANCE")]

    [Min(1f)]
    public float spawnAheadDistance = 20f;

    [Min(1f)]
    public float recycleBelowDistance = 15f;


    [Header("GENERATION SAFETY")]

    [Min(1)]
    public int maxGenerationAttempts = 30;


    [Header("DETERMINISTIC GENERATION")]

    public bool useFixedSeed = true;

    public int fixedSeed = 12345;


    [Header("GAME PROGRESSION")]

    [Min(1)]
    public int tutorialFloorCount = 50;

    [Min(1)]
    public int floorsPerZone = 50;

    [Header("DIFFICULTY PROGRESSION")]

    public bool enableDifficultyProgression = true;

    [Min(0.1f)]
    public float maxDifficultyVerticalGap = 2.3f;

    [Min(0.1f)]
    public float minPlatformWidthAtMaxDifficulty = 1.2f;

    [Min(0.1f)]
    public float maxPlatformWidthAtMaxDifficulty = 2f;

    [Min(0f)]
    public float additionalHoleWidthAtMaxDifficulty = 0.8f;


    private void OnValidate()
    {
        minPlatformWidth = Mathf.Max(
            0.1f,
            minPlatformWidth
        );

        maxPlatformWidth = Mathf.Max(
            minPlatformWidth,
            maxPlatformWidth
        );

        minVerticalGap = Mathf.Max(
            0.1f,
            minVerticalGap
        );

        maxVerticalGap = Mathf.Max(
            minVerticalGap,
            maxVerticalGap
        );

        maxPlatformsPerRow = Mathf.Clamp(
            maxPlatformsPerRow,
            minPlatformsPerRow,
            2
        );

        minimumHoleWidth = Mathf.Max(
            playerWidth,
            minimumHoleWidth
        );

        minPlatformWidthAtMaxDifficulty = Mathf.Max(
            0.1f,
            minPlatformWidthAtMaxDifficulty
        );

        maxPlatformWidthAtMaxDifficulty = Mathf.Max(
            minPlatformWidthAtMaxDifficulty,
            maxPlatformWidthAtMaxDifficulty
        );

        maxDifficultyVerticalGap = Mathf.Max(
            minVerticalGap,
            maxDifficultyVerticalGap
        );

        additionalHoleWidthAtMaxDifficulty = Mathf.Max(
            0f,
            additionalHoleWidthAtMaxDifficulty
        );
    }
}
