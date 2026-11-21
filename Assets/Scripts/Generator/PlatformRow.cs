
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PlatformRow
{
    public int rowIndex;
    public int floorIndex;

    public float yPosition;

    public List<PlatformPrefab> platforms =
        new List<PlatformPrefab>();

    public PlatformRow(
        int rowIndex,
        int floorIndex,
        float yPosition
    )
    {
        this.rowIndex = rowIndex;
        this.floorIndex = floorIndex;
        this.yPosition = yPosition;
    }

    public void AddPlatform(PlatformPrefab platform)
    {
        if (platform != null)
        {
            platforms.Add(platform);
        }
    }

    public void Clear(PlatformObjectPool pool)
    {
        foreach (PlatformPrefab platform in platforms)
        {
            if (platform != null)
            {
                pool.Release(platform);
            }
        }

        platforms.Clear();
    }
}
