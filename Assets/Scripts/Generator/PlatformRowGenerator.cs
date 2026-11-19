
using System;
using System.Collections.Generic;
using UnityEngine;

public class PlatformRowGenerator : MonoBehaviour
{
    [Header("ASSETS")]

    [SerializeField]
    private GeneratorSettings settings;

    [SerializeField]
    private PlatformLibrary platformLibrary;


    [Header("GENERATION")]

    [SerializeField, Min(1)]
    private int initialRowCount = 10;

    [SerializeField]
    private Transform player;

    [SerializeField]
    private float startingY = 0f;

    [SerializeField]
    private PlatformZone startingZone = PlatformZone.Clean;


    [Header("HIERARCHY")]

    [SerializeField]
    private Transform platformParent;


    private readonly List<PlatformRow> generatedRows =
        new List<PlatformRow>();

    private PlatformLayoutGenerator layoutGenerator;

    private System.Random random;

    private int nextRowIndex;

    private float nextRowY;

    private bool isInitialized;

    public IReadOnlyList<PlatformRow> GeneratedRows =>
        generatedRows;

    public int LastUsedSeed { get; private set; }


    private void Start()
    {
        GenerateInitialRows();
    }


   
    public void GenerateInitialRows()
    {
        if (!ValidateReferences())
            return;

        ClearGeneratedRows();

        InitializeRandom();

        layoutGenerator = new PlatformLayoutGenerator(
            settings
        );

        float currentY = startingY;

        for (int i = 0; i < initialRowCount; i++)
        {
            GenerateRow(i, currentY);

            float verticalGap = RandomRange(
                settings.minVerticalGap,
                settings.maxVerticalGap
            );

            currentY += verticalGap;
        }

        // Remember where the next row belongs.
        nextRowIndex = initialRowCount;
        nextRowY = currentY;

        isInitialized = true;

        Debug.Log(
            $"Generated initial rows. Seed: {LastUsedSeed}",
            this
        );
    }


    private void Update()
    {
        if (!isInitialized || player == null)
            return;

        GenerateRowsAhead();
    }


    private void GenerateRowsAhead()
    {
        float targetY =
            player.position.y + settings.spawnAheadDistance;

        // Continue generating until we have enough platforms above the player.

        while (nextRowY <= targetY)
        {
            GenerateRow(
                nextRowIndex,
                nextRowY
            );

            float verticalGap = RandomRange(
                settings.minVerticalGap,
                settings.maxVerticalGap
            );

            nextRowY += verticalGap;

            nextRowIndex++;
        }
    }




    private void GenerateRow(
        int rowIndex,
        float yPosition
    )
    {
        int floorIndex = rowIndex;

        List<PlatformData> layout =
            layoutGenerator.GenerateRow(
                rowIndex,
                floorIndex,
                yPosition,
                startingZone,
                random
            );

        PlatformRow row = new PlatformRow(
            rowIndex,
            floorIndex,
            yPosition
        );

        for (int i = 0; i < layout.Count; i++)
        {
            PlatformData data = layout[i];

            int variantIndex = random.Next(
                0,
                int.MaxValue
            );

            PlatformPrefab prefab =
                platformLibrary.GetPrefab(
                    data.zone,
                    data.variant,
                    variantIndex
                );

            if (prefab == null)
            {
                Debug.LogError(
                    $"Missing platform prefab for row {rowIndex}, " +
                    $"zone {data.zone}, variant {data.variant}.",
                    this
                );

                continue;
            }

            PlatformPrefab instance = Instantiate(
                prefab,
                platformParent
            );

            instance.Initialize(data);

            instance.gameObject.name =
                $"Platform_Row_{rowIndex}_{i}";

            row.AddPlatform(instance);
        }

        generatedRows.Add(row);
    }


    private void InitializeRandom()
    {
        if (settings.useFixedSeed)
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
            Debug.LogError(
                "GeneratorSettings is not assigned.",
                this
            );

            return false;
        }

        if (platformLibrary == null)
        {
            Debug.LogError(
                "PlatformLibrary is not assigned.",
                this
            );

            return false;
        }

        if (settings.worldWidth <= 0f ||
            settings.minPlatformWidth <= 0f ||
            settings.minPlatformWidth > settings.worldWidth)
        {
            Debug.LogError(
                "Invalid playfield or platform width settings.",
                this
            );

            return false;
        }

        if (platformParent == null)
        {
            platformParent = transform;
        }

        return true;
    }


    private void ClearGeneratedRows()
    {
        foreach (PlatformRow row in generatedRows)
        {
            row.Clear();
        }

        generatedRows.Clear();
    }


    private void OnDestroy()
    {
        ClearGeneratedRows();
    }


    private void OnDrawGizmosSelected()
    {
        if (settings == null)
            return;

        Gizmos.color = Color.green;

        float halfWidth = settings.worldWidth / 2f;

        Vector3 left = new Vector3(
            -halfWidth,
            startingY,
            0f
        );

        Vector3 right = new Vector3(
            halfWidth,
            startingY,
            0f
        );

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
