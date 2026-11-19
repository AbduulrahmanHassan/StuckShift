
using System;
using System.Collections.Generic;
using UnityEngine;

public class PlatformLayoutGenerator
{
    private readonly GeneratorSettings settings;

    public PlatformLayoutGenerator(
        GeneratorSettings settings
    )
    {
        this.settings = settings;
    }

    public List<PlatformData> GenerateRow(
        int rowIndex,
        int floorIndex,
        float yPosition,
        PlatformZone zone,
        System.Random random
    )
    {
        List<PlatformData> result =
            new List<PlatformData>();

        if (settings == null || random == null)
            return result;

        float worldWidth = settings.worldWidth;

        float halfWorldWidth = worldWidth / 2f;

        float minWidth = settings.minPlatformWidth;

        float maxWidth = Mathf.Min(
            settings.maxPlatformWidth,
            worldWidth
        );

        // Decide how many platforms this row has.

        int platformCount = random.Next(
            settings.minPlatformsPerRow,
            settings.maxPlatformsPerRow + 1
        );

        // One-platform row.

        if (platformCount == 1)
        {
            float width = RandomRange(
                random,
                minWidth,
                maxWidth
            );

            float minX =
                -halfWorldWidth + width / 2f;

            float maxX =
                halfWorldWidth - width / 2f;

            float x = RandomRange(
                random,
                minX,
                maxX
            );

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

        // Two-platform row.

        float holeWidth = settings.minimumHoleWidth;

        float availableWidth =
            worldWidth - holeWidth;

        if (availableWidth < minWidth * 2f)
        {
            Debug.LogWarning(
                "Not enough horizontal space for two platforms. " +
                "Generating one platform instead."
            );

            float width = RandomRange(
                random,
                minWidth,
                maxWidth
            );

            float x = RandomRange(
                random,
                -halfWorldWidth + width / 2f,
                halfWorldWidth - width / 2f
            );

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

        // Choose widths while guaranteeing room for the hole.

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

        // Choose the hole size.

        float maxHoleWidth =
            worldWidth - widthA - widthB;

        float actualHoleWidth = RandomRange(
            random,
            holeWidth,
            maxHoleWidth
        );

        // Calculate the complete layout width.

        float totalWidth =
            widthA + actualHoleWidth + widthB;

        // Randomize the group position inside the walls.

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

        // Calculate exact platform centers.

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
