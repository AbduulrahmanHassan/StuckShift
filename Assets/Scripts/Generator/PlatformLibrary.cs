
using System;
using UnityEngine;

[Serializable]
public class PlatformPrefabSet
{
    public PlatformZone zone;

    public PlatformPrefab[] normalPrefabs;

    public PlatformPrefab[] sideLedgePrefabs;
}

[CreateAssetMenu(
    fileName = "PlatformLibrary",
    menuName = "Stuck Shift/Platform Library"
)]
public class PlatformLibrary : ScriptableObject
{
    [Header("ZONE PLATFORM PREFABS")]
    [SerializeField]
    private PlatformPrefabSet[] zoneSets;

    [Header("TUTORIAL PLATFORM PREFABS")]
    [SerializeField]
    private PlatformPrefab[] tutorialPrefabs;

    public PlatformPrefab GetPrefab(
        PlatformZone zone,
        PlatformVariant variant,
        int variantIndex = 0
    )
    {
        // Tutorial platforms use their own collection.
        if (variant == PlatformVariant.Tutorial)
        {
            return SelectPrefab(
                tutorialPrefabs,
                variantIndex
            );
        }

        PlatformPrefabSet set = FindZoneSet(zone);

        if (set == null)
        {
            Debug.LogError(
                "No platform prefab set found for zone: " + zone,
                this
            );

            return null;
        }

        PlatformPrefab[] selectedPrefabs =
            variant == PlatformVariant.SideLedge
                ? set.sideLedgePrefabs
                : set.normalPrefabs;

        // Fall back to normal platforms if a side ledge
        // collection hasn't been assigned yet.
        if (selectedPrefabs == null ||
            selectedPrefabs.Length == 0)
        {
            selectedPrefabs = set.normalPrefabs;
        }

        return SelectPrefab(
            selectedPrefabs,
            variantIndex
        );
    }

    private PlatformPrefabSet FindZoneSet(
        PlatformZone zone
    )
    {
        if (zoneSets == null)
            return null;

        foreach (PlatformPrefabSet set in zoneSets)
        {
            if (set != null && set.zone == zone)
                return set;
        }

        return null;
    }

    private PlatformPrefab SelectPrefab(
        PlatformPrefab[] prefabs,
        int index
    )
    {
        if (prefabs == null || prefabs.Length == 0)
            return null;

        int safeIndex = (int)(
            (uint)index % (uint)prefabs.Length
        );

        return prefabs[safeIndex];
    }
}
