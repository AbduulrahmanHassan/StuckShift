
using System.Collections.Generic;
using UnityEngine;

public class PlatformLayoutGenerator
{
    private readonly GeneratorSettings settings;

    public PlatformLayoutGenerator(GeneratorSettings settings)
    {
        this.settings = settings;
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

        float worldWidth = settings.worldWidth;
        float halfWorldWidth = worldWidth / 2f;

        // Progressively narrow platforms as difficulty increases.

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

        minWidth = Mathf.Clamp(minWidth, 0.1f, worldWidth);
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
            float width = RandomRange(
                random,
                minWidth,
                maxWidth
            );

            float minX = -halfWorldWidth + width / 2f;
            float maxX = halfWorldWidth - width / 2f;

            float x = RandomRange(random, minX, maxX);

            result.Add(
                CreatePlatformData(
                    floorIndex,
                    rowIndex,
                    x,
                    yPosition,
                    width,
                    zone
                )
            );

            return result;
        }

        // TWO-PLATFORM ROW

        float holeWidth =
            settings.minimumHoleWidth +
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
                minWidth,
                maxWidth
            );
        }

        float maxIndividualWidth = Mathf.Min(
            maxWidth,
            availableWidth / 2f
        );

        float widthA = RandomRange(
            random,
            minWidth,
            maxIndividualWidth
        );

        float widthB = RandomRange(
            random,
            minWidth,
            maxIndividualWidth
        );

        float maxHoleWidth =
            worldWidth - widthA - widthB;

        float actualHoleWidth = RandomRange(
            random,
            holeWidth,
            maxHoleWidth
        );

        float totalWidth =
            widthA + actualHoleWidth + widthB;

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

        float platformAX =
            groupLeft + widthA / 2f;

        float platformBX =
            groupLeft + widthA +
            actualHoleWidth + widthB / 2f;

        result.Add(
            CreatePlatformData(
                floorIndex,
                rowIndex,
                platformAX,
                yPosition,
                widthA,
                zone
            )
        );

        result.Add(
            CreatePlatformData(
                floorIndex,
                rowIndex,
                platformBX,
                yPosition,
                widthB,
                zone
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
        float minWidth,
        float maxWidth
    )
    {
        float width = RandomRange(
            random,
            minWidth,
            maxWidth
        );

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
        PlatformZone zone
    )
    {
        return new PlatformData(
            floorIndex,
            rowIndex,
            new Vector2(x, y),
            width,
            zone,
            PlatformVariant.Normal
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
