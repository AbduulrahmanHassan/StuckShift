using System.Collections.Generic;
using UnityEngine;

public class PlatformLayoutGenerator
{
    private readonly GeneratorSettings settings;
    private readonly float keyWidthOverride;

    /// <summary>
    /// keyWidth is optional. If omitted (or 0), the key width comes from
    /// GeneratorSettings.KeyWidth, so existing callers keep compiling.
    /// </summary>
    public PlatformLayoutGenerator(
        GeneratorSettings settings,
        float keyWidth = 0f
    )
    {
        this.settings = settings;
        this.keyWidthOverride = keyWidth;
    }

    private float KeyWidth
    {
        get
        {
            if (keyWidthOverride > 0f)
                return keyWidthOverride;

            return settings != null ? settings.KeyWidth : 0.1f;
        }
    }

    public List<PlatformData> GenerateRow(
        int rowIndex,
        int floorIndex,
        float yPosition,
        PlatformZone zone,
        System.Random random,
        float difficulty = 0f
    )
    {
        List<PlatformData> result =
            new List<PlatformData>();

        if (settings == null || random == null)
            return result;

        difficulty = Mathf.Clamp01(difficulty);

        float keyWidth = KeyWidth;
        float worldWidth = settings.worldWidth;
        float halfWorldWidth = worldWidth / 2f;

        // Progressively narrow platforms as difficulty increases,
        // but NEVER below the key width.

        float minWidth = Mathf.Lerp(
            settings.minPlatformWidth,
            settings.minPlatformWidthAtMaxDifficulty,
            difficulty
        );

        float maxWidth = Mathf.Lerp(
            settings.maxPlatformWidth,
            settings.maxPlatformWidthAtMaxDifficulty,
            difficulty
        );

        minWidth = Mathf.Clamp(
            Mathf.Max(minWidth, keyWidth),
            0.1f,
            worldWidth
        );

        maxWidth = Mathf.Clamp(
            maxWidth,
            minWidth,
            worldWidth
        );

        int platformCount = random.Next(
            settings.minPlatformsPerRow,
            settings.maxPlatformsPerRow + 1
        );

        // ONE-PLATFORM ROW

        if (platformCount == 1)
        {
            return GenerateSinglePlatformRow(
                rowIndex,
                floorIndex,
                yPosition,
                zone,
                random,
                maxWidth
            );
        }

        // TWO-PLATFORM ROW

        // Hole is always wider than the key, and grows with difficulty.
        float holeWidth =
            Mathf.Max(settings.minimumHoleWidth, keyWidth * 1.2f) +
            settings.additionalHoleWidthAtMaxDifficulty *
            difficulty;

        float availableWidth = worldWidth - holeWidth;

        if (availableWidth < minWidth * 2f)
        {
            return GenerateSinglePlatformRow(
                rowIndex,
                floorIndex,
                yPosition,
                zone,
                random,
                maxWidth
            );
        }

        float maxIndividualWidth = Mathf.Min(
            maxWidth,
            availableWidth / 2f
        );

        float mainWidth = maxIndividualWidth;

        float optionalWidth = RandomRange(
            random,
            minWidth,
            maxIndividualWidth
        );

        float maxHoleWidth =
            worldWidth - mainWidth - optionalWidth;

        float actualHoleWidth = RandomRange(
            random,
            holeWidth,
            maxHoleWidth
        );

        bool mainOnLeft = random.Next(0, 2) == 0;

        float totalWidth =
            mainWidth + actualHoleWidth + optionalWidth;

        float minGroupCenter =
            -halfWorldWidth + totalWidth / 2f;

        float maxGroupCenter =
            halfWorldWidth - totalWidth / 2f;

        float groupCenter = RandomRange(
            random,
            minGroupCenter,
            maxGroupCenter
        );

        float groupLeft =
            groupCenter - totalWidth / 2f;

        float mainX;
        float optionalX;

        if (mainOnLeft)
        {
            mainX = groupLeft + mainWidth / 2f;

            optionalX = groupLeft +
                mainWidth + actualHoleWidth +
                optionalWidth / 2f;
        }
        else
        {
            optionalX = groupLeft + optionalWidth / 2f;

            mainX = groupLeft +
                optionalWidth + actualHoleWidth +
                mainWidth / 2f;
        }

        result.Add(
            CreatePlatformData(
                floorIndex,
                rowIndex,
                mainX,
                yPosition,
                mainWidth,
                zone,
                PlatformRouteType.Main
            )
        );

        result.Add(
            CreatePlatformData(
                floorIndex,
                rowIndex,
                optionalX,
                yPosition,
                optionalWidth,
                zone,
                PlatformRouteType.Optional
            )
        );

        return result;
    }

    private List<PlatformData> GenerateSinglePlatformRow(
        int rowIndex,
        int floorIndex,
        float yPosition,
        PlatformZone zone,
        System.Random random,
        float width
    )
    {
        float halfWorldWidth = settings.worldWidth / 2f;

        float x = RandomRange(
            random,
            -halfWorldWidth + width / 2f,
            halfWorldWidth - width / 2f
        );

        return new List<PlatformData>
        {
            CreatePlatformData(
                floorIndex,
                rowIndex,
                x,
                yPosition,
                width,
                zone
            )
        };
    }

    private PlatformData CreatePlatformData(
        int floorIndex,
        int rowIndex,
        float x,
        float y,
        float width,
        PlatformZone zone,
        PlatformRouteType routeType = PlatformRouteType.Main
    )
    {
        return new PlatformData(
            floorIndex,
            rowIndex,
            new Vector2(x, y),
            width,
            zone,
            PlatformVariant.Normal,
            routeType
        );
    }

    private float RandomRange(
        System.Random random,
        float min,
        float max
    )
    {
        if (max <= min)
            return min;

        return min + (float)random.NextDouble() *
            (max - min);
    }
}