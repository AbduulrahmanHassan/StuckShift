
using System;
using UnityEngine;

public enum PlatformZone
{
    Clean,
    Soda,
    Coffee,
    Dust,
    Hair,
    Crumbs
}

public enum PlatformVariant
{
    Normal,
    SideLedge,
    Tutorial
}

public enum PlatformRouteType
{
    Main,
    Optional
}

public enum TutorialPrompt
{
    None,
    MoveLeft,
    MoveRight,
    Jump
}

[Serializable]
public class PlatformData
{
    [Header("IDENTITY")]
    public int floorIndex;
    public int rowIndex;

    [Header("POSITION")]
    public Vector2 position;

    [Header("DIMENSIONS")]
    public float width;

    [Header("CLASSIFICATION")]
    public PlatformZone zone;
    public PlatformVariant variant;
    public PlatformRouteType routeType;

    [Header("TUTORIAL")]
    public TutorialPrompt tutorialPrompt;

    public PlatformData(
        int floorIndex,
        int rowIndex,
        Vector2 position,
        float width,
        PlatformZone zone,
        PlatformVariant variant,
        PlatformRouteType routeType = PlatformRouteType.Main,
        TutorialPrompt tutorialPrompt = TutorialPrompt.None
    )
    {
        this.floorIndex = floorIndex;
        this.rowIndex = rowIndex;
        this.position = position;
        this.width = width;
        this.zone = zone;
        this.variant = variant;
        this.routeType = routeType;
        this.tutorialPrompt = tutorialPrompt;
    }
}
