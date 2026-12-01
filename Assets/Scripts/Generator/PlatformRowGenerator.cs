using System.Collections.Generic;
using UnityEngine;
using StuckShift.Player;

public class PlatformRowGenerator : MonoBehaviour
{
    [Header("ASSETS")]
    [SerializeField] private GeneratorSettings settings;
    [SerializeField] private PlatformLibrary platformLibrary;

    [Header("GENERATION")]
    [SerializeField, Min(1)] private int initialRowCount = 10;
    [SerializeField] private Transform player;
    [SerializeField] private float startingY = 1.5f;
    [SerializeField] private PlatformZone startingZone = PlatformZone.Clean;

    [Header("STARTING PLATFORM")]
    [SerializeField] private float startingPlatformCenterX = 0f;
    [SerializeField, Min(0.1f)] private float startingPlatformWidth = 6f;
    [SerializeField] private float startingPlatformTopY = 0.1f;

    [Header("REACHABILITY")]
    [SerializeField, Range(0.1f, 1f)]
    private float verticalReachSafetyFactor = 0.8f;

    [SerializeField, Range(0.1f, 1f)]
    private float horizontalReachSafetyFactor = 0.8f;

    [Tooltip("How much of a platform's free width we assume the player can use as a run-up. " +
             "Higher = bigger gaps allowed on wide platforms.")]
    [SerializeField, Range(0.25f, 1f)]
    private float runwayUsableFraction = 0.5f;

    [Tooltip("Reach is computed assuming this acceleration multiplier on Hair platforms (GDD: 0.75).")]
    [SerializeField, Range(0.3f, 1f)]
    private float hairAccelMultiplier = 0.75f;

    [Header("HIERARCHY")]
    [SerializeField] private Transform platformParent;

    [Header("OBJECT POOL")]
    [SerializeField] private PlatformObjectPool platformPool;

    private readonly List<PlatformRow> generatedRows =
        new List<PlatformRow>();

    private List<PlatformData> previousRowLayout =
        new List<PlatformData>();

    private PlatformLayoutGenerator layoutGenerator;
    private System.Random random;

    // Zone order derived from the run seed (Dev 5 can read it through GetZoneForFloor).
    private static readonly PlatformZone[] StretchZones =
    {
        PlatformZone.Soda,
        PlatformZone.Coffee,
        PlatformZone.Dust,
        PlatformZone.Hair,
        PlatformZone.Crumbs
    };

    private readonly List<PlatformZone> zoneSequence =
        new List<PlatformZone>();

    // Height -> zone lookup (used by PlayfieldWalls to pick the wall style per zone).
    private readonly List<float> rowYs = new List<float>();
    private readonly List<PlatformZone> rowZoneList = new List<PlatformZone>();

    private System.Random zoneRandom;

    private PlayerMotor playerMotor;

    private int nextRowIndex;
    private float nextRowY;
    private bool isInitialized;

    private bool hasSeedOverride;
    private int seedOverride;

    public IReadOnlyList<PlatformRow> GeneratedRows =>
        generatedRows;

    public int LastUsedSeed { get; private set; }

    private StuckShift.Data.MovementSettings MovementSettings =>
        playerMotor != null ? playerMotor.Settings : null;

    private float EffectiveGravity =>
        MovementSettings != null ? MovementSettings.Gravity : 0f;

    private float HorizontalSpeed =>
        MovementSettings != null ? MovementSettings.TopSpeed : 0f;

    /// <summary>Apex height of a full-speed jump.</summary>
    private float TheoreticalJumpHeight =>
        MovementSettings != null ? MovementSettings.MaxJumpHeight : 0f;

    private void Start()
    {
        // If Dev 1 calls BeginRun(seed) before Start, don't generate twice.
        if (!isInitialized)
            GenerateInitialRows();
    }

    /// <summary>Dev 1: call this at run start with the hidden run seed.</summary>
    public void BeginRun(int seed)
    {
        hasSeedOverride = true;
        seedOverride = seed;
        GenerateInitialRows();
    }

    public void GenerateInitialRows()
    {
        if (!ValidateReferences())
            return;

        ClearGeneratedRows();
        InitializeRandom();

        rowYs.Clear();
        rowZoneList.Clear();

        layoutGenerator = new PlatformLayoutGenerator(
            settings,
            MovementSettings.KeyWidth
        );

        previousRowLayout = new List<PlatformData>();

        // Treat the manually placed starting platform as the first reachable platform.
        previousRowLayout.Add(
            new PlatformData(
                -1,
                -1,
                new Vector2(
                    startingPlatformCenterX,
                    startingPlatformTopY
                ),
                startingPlatformWidth,
                startingZone,
                PlatformVariant.Normal
            )
        );

        float currentY = startingY;

        for (int i = 0; i < initialRowCount; i++)
        {
            float difficulty = CalculateDifficulty(i);

            List<PlatformData> layout =
                GenerateReachableRow(i, currentY, difficulty);

            CreateRow(i, layout, currentY);

            // Never let an empty layout become the "previous row".
            if (layout.Count > 0)
                previousRowLayout = layout;

            currentY += RandomVerticalGap(difficulty);
        }

        nextRowIndex = initialRowCount;
        nextRowY = currentY;

        isInitialized = true;
    }

    private void Update()
    {
        if (!isInitialized || player == null)
            return;

        GenerateRowsAhead();
        RecycleRowsBelow();
    }

    private void GenerateRowsAhead()
    {
        float targetY =
            player.position.y + settings.spawnAheadDistance;

        while (nextRowY <= targetY)
        {
            float difficulty =
                CalculateDifficulty(nextRowIndex);

            List<PlatformData> layout =
                GenerateReachableRow(
                    nextRowIndex,
                    nextRowY,
                    difficulty
                );

            CreateRow(
                nextRowIndex,
                layout,
                nextRowY
            );

            if (layout.Count > 0)
                previousRowLayout = layout;

            nextRowY += RandomVerticalGap(difficulty);
            nextRowIndex++;
        }
    }

    private void RecycleRowsBelow()
    {
        float recycleY =
            player.position.y - settings.recycleBelowDistance;

        for (int i = generatedRows.Count - 1; i >= 0; i--)
        {
            PlatformRow row = generatedRows[i];

            if (row == null)
                continue;

            if (row.yPosition < recycleY)
            {
                row.Clear(platformPool);
                generatedRows.RemoveAt(i);
            }
        }
    }

    private List<PlatformData> GenerateReachableRow(
        int rowIndex,
        float yPosition,
        float difficulty
    )
    {
        int floorIndex = rowIndex;
        PlatformZone zone = GetZoneForFloor(floorIndex);

        for (int attempt = 0;
            attempt < settings.maxGenerationAttempts;
            attempt++)
        {
            List<PlatformData> candidate =
                layoutGenerator.GenerateRow(
                    rowIndex,
                    floorIndex,
                    yPosition,
                    zone,
                    random,
                    difficulty
                );

            List<PlatformData> reachablePlatforms =
                GetReachablePlatforms(candidate);

            if (reachablePlatforms.Count > 0)
                return reachablePlatforms;
        }

        Debug.LogWarning(
            $"Could not generate a random reachable layout " +
            $"for row {rowIndex}. Using a safe fallback.",
            this
        );

        return CreateFallbackLayout(
            rowIndex,
            floorIndex,
            yPosition
        );
    }

    private List<PlatformData> GetReachablePlatforms(
        List<PlatformData> candidate
    )
    {
        List<PlatformData> reachable =
            new List<PlatformData>();

        if (candidate == null || candidate.Count == 0)
            return reachable;

        if (previousRowLayout == null ||
            previousRowLayout.Count == 0)
            return reachable;

        // MAIN ROUTE: a main platform must be reachable from
        // the previous row's main platform.
        bool hasReachableMain = false;

        foreach (PlatformData target in candidate)
        {
            if (target.routeType != PlatformRouteType.Main)
                continue;

            foreach (PlatformData source in previousRowLayout)
            {
                if (source.routeType != PlatformRouteType.Main)
                    continue;

                if (CanReachPlatform(source, target))
                {
                    reachable.Add(target);
                    hasReachableMain = true;
                    break;
                }
            }
        }

        if (!hasReachableMain)
            return new List<PlatformData>();

        // OPTIONAL ROUTE: reachable from any platform in the previous row.
        foreach (PlatformData target in candidate)
        {
            if (target.routeType != PlatformRouteType.Optional)
                continue;

            foreach (PlatformData source in previousRowLayout)
            {
                if (CanReachPlatform(source, target))
                {
                    reachable.Add(target);
                    break;
                }
            }
        }

        return reachable;
    }

    /// <summary>
    /// Conservative takeoff speed: the player starts from rest and
    /// uses part of the platform as a run-up. Hair platforms accelerate slower.
    /// </summary>
    private float CalculateTakeoffSpeedFromRest(PlatformData source)
    {
        float runwayDistance = Mathf.Max(
            0f,
            (source.width - MovementSettings.KeyWidth) * runwayUsableFraction
        );

        float acceleration = MovementSettings.Acceleration;

        if (source.zone == PlatformZone.Hair)
            acceleration *= hairAccelMultiplier;

        float speedFromRest = Mathf.Sqrt(
            2f * acceleration * runwayDistance
        );

        return Mathf.Min(
            speedFromRest,
            MovementSettings.TopSpeed
        );
    }

    /// <summary>Jump apex height the player can reliably get from this platform.</summary>
    private float AchievableJumpHeight(PlatformData source)
    {
        float takeoffSpeed = CalculateTakeoffSpeedFromRest(source);

        float speedRatio = Mathf.Clamp01(
            takeoffSpeed / Mathf.Max(0.01f, HorizontalSpeed)
        );

        return MovementSettings.JumpHeightAtSpeedRatio(speedRatio);
    }

    private bool CanReachPlatform(
        PlatformData source,
        PlatformData target
    )
    {
        float gravity = EffectiveGravity;
        float horizontalSpeed = HorizontalSpeed;

        float takeoffSpeed = CalculateTakeoffSpeedFromRest(source);
        float apexHeight = AchievableJumpHeight(source);
        float jumpVelocity = MovementSettings.JumpSpeedForHeight(apexHeight);

        if (gravity <= 0f ||
            jumpVelocity <= 0f ||
            horizontalSpeed <= 0f)
            return false;

        float verticalDistance =
            target.position.y - source.position.y;

        // This generator creates ascending rows.
        if (verticalDistance <= 0f)
            return false;

        if (verticalDistance > apexHeight)
            return false;

        float fallGravity =
            gravity * MovementSettings.FallGravityMult;

        float timeToApex = jumpVelocity / gravity;

        float timeFromApexToLanding =
            Mathf.Sqrt(
                2f * (apexHeight - verticalDistance) /
                fallGravity
            );

        float landingTime = timeToApex + timeFromApexToLanding;

        float airAcceleration =
            MovementSettings.AirSteerAcceleration;

        if (airAcceleration <= 0f)
            return false;

        float accelerationTime = 0f;

        if (takeoffSpeed < horizontalSpeed)
        {
            accelerationTime = Mathf.Min(
                landingTime,
                (horizontalSpeed - takeoffSpeed) / airAcceleration
            );
        }

        float acceleratedTravel =
            takeoffSpeed * accelerationTime +
            0.5f * airAcceleration *
            accelerationTime * accelerationTime;

        float remainingTime = landingTime - accelerationTime;

        float maximumHorizontalTravel =
            acceleratedTravel +
            horizontalSpeed * remainingTime;

        maximumHorizontalTravel *= horizontalReachSafetyFactor;

        float sourceLeft = source.position.x - source.width / 2f;
        float sourceRight = source.position.x + source.width / 2f;
        float targetLeft = target.position.x - target.width / 2f;
        float targetRight = target.position.x + target.width / 2f;

        float horizontalEdgeGap = 0f;

        if (targetLeft > sourceRight)
            horizontalEdgeGap = targetLeft - sourceRight;
        else if (sourceLeft > targetRight)
            horizontalEdgeGap = sourceLeft - targetRight;

        float safeHorizontalTravel =
            maximumHorizontalTravel - MovementSettings.KeyWidth * 0.5f;

        return horizontalEdgeGap <=
               Mathf.Max(0f, safeHorizontalTravel);
    }

    private List<PlatformData> CreateFallbackLayout(
        int rowIndex,
        int floorIndex,
        float yPosition
    )
    {
        PlatformData source = GetMainPlatform(previousRowLayout);

        if (source == null)
        {
            Debug.LogError(
                $"No main-route platform exists before row {rowIndex}.",
                this
            );

            return new List<PlatformData>();
        }

        // Same spot and at least as wide as the platform below:
        // horizontally always reachable. Vertical gap was already limited
        // by RandomVerticalGap using the same jump model.
        float width = Mathf.Max(
            source.width,
            settings.minPlatformWidth,
            MovementSettings.KeyWidth
        );

        width = Mathf.Min(width, settings.worldWidth);

        float halfWorldWidth = settings.worldWidth / 2f;

        float x = Mathf.Clamp(
            source.position.x,
            -halfWorldWidth + width / 2f,
            halfWorldWidth - width / 2f
        );

        PlatformData fallback = new PlatformData(
            floorIndex,
            rowIndex,
            new Vector2(x, yPosition),
            width,
            GetZoneForFloor(floorIndex),
            PlatformVariant.Normal,
            PlatformRouteType.Main
        );

        if (!CanReachPlatform(source, fallback))
        {
            // Still return it: a possibly-too-high platform is better than an
            // empty row, which would break every row after it.
            Debug.LogWarning(
                $"Fallback for row {rowIndex} failed the reach check. " +
                "Lower the vertical gaps or raise the jump heights.",
                this
            );
        }

        return new List<PlatformData> { fallback };
    }

    private PlatformData GetMainPlatform(List<PlatformData> layout)
    {
        if (layout == null)
            return null;

        foreach (PlatformData platform in layout)
        {
            if (platform.routeType == PlatformRouteType.Main)
                return platform;
        }

        return null;
    }

    private float CalculateDifficulty(int floorIndex)
    {
        if (!settings.enableDifficultyProgression)
            return 0f;

        int tutorialFloors = settings.tutorialFloorCount;

        int floorsPerZone = Mathf.Max(
            1,
            settings.floorsPerZone
        );

        // Reaches 1 floorsPerZone floors after the tutorial and stays there.
        float progress =
            (floorIndex - tutorialFloors) /
            (float)floorsPerZone;

        return Mathf.Clamp01(progress);
    }

    private float RandomVerticalGap(float difficulty)
    {
        float configuredMaximum = Mathf.Lerp(
            settings.maxVerticalGap,
            settings.maxDifficultyVerticalGap,
            difficulty
        );

        float maximumGap = Mathf.Min(
            configuredMaximum,
            TheoreticalJumpHeight * verticalReachSafetyFactor
        );

        // Limit by what the player can do from THIS row's main platform.
        PlatformData mainPlatform = GetMainPlatform(previousRowLayout);

        if (mainPlatform != null)
        {
            float mainRouteMaximum =
                AchievableJumpHeight(mainPlatform) *
                verticalReachSafetyFactor;

            maximumGap = Mathf.Min(maximumGap, mainRouteMaximum);
        }

        float minimumGap = Mathf.Min(
            settings.minVerticalGap,
            maximumGap
        );

        if (maximumGap <= minimumGap)
            return maximumGap;

        return RandomRange(minimumGap, maximumGap);
    }

    private void CreateRow(
        int rowIndex,
        List<PlatformData> layout,
        float yPosition
    )
    {
        PlatformRow row = new PlatformRow(
            rowIndex,
            rowIndex,
            yPosition
        );

        // Remember this row's height and zone (used by GetZoneAtHeight).
        rowYs.Add(yPosition);
        rowZoneList.Add(GetZoneForFloor(rowIndex));

        // previousRowLayout still holds the row BELOW this one here.
        PlatformData below = GetMainPlatform(previousRowLayout);

        for (int i = 0; i < layout.Count; i++)
        {
            PlatformData data = layout[i];

            // Floors 0..tutorialFloorCount-1: stamped tutorial platforms.
            int variantIndex = random.Next(0, int.MaxValue);
            PlatformPrefab prefab = null;

            if (data.floorIndex < settings.tutorialFloorCount)
            {
                TutorialPrompt prompt = ChooseTutorialPrompt(below, data);

                PlatformPrefab tutorialPrefab =
                    platformLibrary.GetPrefab(
                        data.zone,
                        PlatformVariant.Tutorial,
                        (int)prompt - 1   // MoveLeft=0 (A), MoveRight=1 (D), Jump=2 (Space)
                    );

                if (tutorialPrefab != null)
                {
                    data.variant = PlatformVariant.Tutorial;
                    data.tutorialPrompt = prompt;
                    prefab = tutorialPrefab;
                }
            }

            if (prefab == null)
            {
                prefab = platformLibrary.GetPrefab(
                    data.zone,
                    data.variant == PlatformVariant.Tutorial
                        ? PlatformVariant.Normal
                        : data.variant,
                    variantIndex
                );
            }

            if (prefab == null)
            {
                Debug.LogError(
                    $"Missing platform prefab for row {rowIndex}, " +
                    $"zone {data.zone}, variant {data.variant}.",
                    this
                );

                continue;
            }

            PlatformPrefab instance = platformPool.Get(
                prefab,
                platformParent
            );

            if (instance == null)
                continue;

            instance.Initialize(data);

            // Sprite variety (random sprite / flip / shade / decorations per zone prefab).
            // Tutorial platforms are skipped so their prompt art stays untouched.
            if (data.variant != PlatformVariant.Tutorial &&
                instance.TryGetComponent(out PlatformSpriteVariety variety))
                variety.Apply(variantIndex);

#if UNITY_EDITOR
            // String allocation: editor-only so the climb loop stays alloc-free.
            instance.gameObject.name = $"Platform_Row_{rowIndex}_{i}";
#endif

            row.AddPlatform(instance);
        }

        generatedRows.Add(row);
    }

    /// <summary>
    /// Stamp the input the player needs to reach this platform from the one below:
    /// left of it = A, right of it = D, straight above = Space.
    /// </summary>
    private TutorialPrompt ChooseTutorialPrompt(
        PlatformData below,
        PlatformData target
    )
    {
        if (below == null)
            return TutorialPrompt.Jump;

        float dx = target.position.x - below.position.x;
        float overlapDistance = (below.width + target.width) * 0.5f;

        if (Mathf.Abs(dx) < overlapDistance)
            return TutorialPrompt.Jump;

        return dx < 0f
            ? TutorialPrompt.MoveLeft
            : TutorialPrompt.MoveRight;
    }

    private void InitializeRandom()
    {
        if (hasSeedOverride)
        {
            LastUsedSeed = seedOverride;
            hasSeedOverride = false;
        }
        else if (settings.useFixedSeed)
        {
            LastUsedSeed = settings.fixedSeed;
        }
        else
        {
            LastUsedSeed = UnityEngine.Random.Range(
                0,
                int.MaxValue
            );
        }

        random = new System.Random(LastUsedSeed);

        // Separate stream so zone order never depends on layout random calls.
        zoneRandom = new System.Random(LastUsedSeed ^ 0x5F3759DF);
        zoneSequence.Clear();
    }

    private float RandomRange(float min, float max)
    {
        if (max <= min)
            return min;

        return min + (float)random.NextDouble() *
            (max - min);
    }

    private bool ValidateReferences()
    {
        if (settings == null)
        {
            Debug.LogError("GeneratorSettings is not assigned.", this);
            return false;
        }

        if (platformLibrary == null)
        {
            Debug.LogError("PlatformLibrary is not assigned.", this);
            return false;
        }

        if (player == null)
        {
            Debug.LogError("Player Transform is not assigned.", this);
            return false;
        }

        if (platformPool == null)
        {
            Debug.LogError("Platform Object Pool is not assigned.", this);
            return false;
        }

        playerMotor = player.GetComponent<PlayerMotor>();

        if (playerMotor == null)
        {
            Debug.LogError("Player must have a PlayerMotor component.", this);
            return false;
        }

        if (MovementSettings == null)
        {
            Debug.LogError(
                "PlayerMotor must have MovementSettings assigned.",
                this
            );
            return false;
        }

        if (settings.worldWidth <= 0f ||
            settings.minPlatformWidth <= 0f ||
            settings.minPlatformWidth > settings.worldWidth)
        {
            Debug.LogError("Invalid playfield or platform width settings.", this);
            return false;
        }

        if (settings.maxGenerationAttempts < 1)
        {
            Debug.LogError("Max Generation Attempts must be at least 1.", this);
            return false;
        }

        if (EffectiveGravity <= 0f ||
            TheoreticalJumpHeight <= 0f ||
            HorizontalSpeed <= 0f)
        {
            Debug.LogError("Invalid player jump physics values.", this);
            return false;
        }

        if (startingPlatformWidth <= 0f)
        {
            Debug.LogError("Starting Platform Width must be positive.", this);
            return false;
        }

        if (platformParent == null)
            platformParent = transform;

        return true;
    }

    private void ClearGeneratedRows()
    {
        foreach (PlatformRow row in generatedRows)
        {
            if (row != null && platformPool != null)
                row.Clear(platformPool);
        }

        generatedRows.Clear();
    }

    private void OnDestroy()
    {
        // Pool objects are being destroyed with the scene; don't re-parent them.
        generatedRows.Clear();
    }

    /// <summary>
    /// Floors 0..tutorialFloorCount-1 are Clean. After that, one zone per
    /// floorsPerZone floors: first GeneratorSettings.fixedZoneOrder, then random from
    /// GeneratorSettings.randomZones (seeded by the run). A random zone never follows itself.
    /// Safe for Dev 5 to call for zone order and ranges.
    /// </summary>
    public PlatformZone GetZoneForFloor(int floorIndex)
    {
        if (settings == null || floorIndex < settings.tutorialFloorCount)
            return PlatformZone.Clean;

        if (zoneRandom == null)
            zoneRandom = new System.Random(LastUsedSeed ^ 0x5F3759DF);

        int stretch =
            (floorIndex - settings.tutorialFloorCount) /
            Mathf.Max(1, settings.floorsPerZone);

        PlatformZone[] fixedOrder = settings.fixedZoneOrder;
        PlatformZone[] pool =
            settings.randomZones != null && settings.randomZones.Length > 0
                ? settings.randomZones
                : StretchZones;

        while (zoneSequence.Count <= stretch)
        {
            // 1. The fixed opening order (Coffee, Soda, Hair, Crumbs by default).
            if (fixedOrder != null && zoneSequence.Count < fixedOrder.Length)
            {
                zoneSequence.Add(fixedOrder[zoneSequence.Count]);
                continue;
            }

            // 2. Then random from the pool, never the same zone twice in a row.
            PlatformZone previous =
                zoneSequence.Count > 0
                    ? zoneSequence[zoneSequence.Count - 1]
                    : PlatformZone.Clean;

            PlatformZone next = pool[zoneRandom.Next(0, pool.Length)];
            for (int guard = 0; next == previous && pool.Length > 1 && guard < 32; guard++)
                next = pool[zoneRandom.Next(0, pool.Length)];

            zoneSequence.Add(next);
        }

        return zoneSequence[stretch];
    }

    /// <summary>Zone of the nearest row at or below this height (used by PlayfieldWalls).</summary>
    public PlatformZone GetZoneAtHeight(float y)
    {
        if (rowYs.Count == 0)
            return PlatformZone.Clean;

        int lo = 0, hi = rowYs.Count - 1, best = 0;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            if (rowYs[mid] <= y) { best = mid; lo = mid + 1; }
            else hi = mid - 1;
        }

        return rowZoneList[best];
    }

    private void OnDrawGizmosSelected()
    {
        if (settings == null)
            return;

        Gizmos.color = Color.green;

        float halfWidth = settings.worldWidth / 2f;

        Vector3 left = new Vector3(-halfWidth, startingY, 0f);
        Vector3 right = new Vector3(halfWidth, startingY, 0f);

        Gizmos.DrawLine(
            left + Vector3.down * 2f,
            left + Vector3.up * 30f
        );

        Gizmos.DrawLine(
            right + Vector3.down * 2f,
            right + Vector3.up * 30f
        );
    }
}
