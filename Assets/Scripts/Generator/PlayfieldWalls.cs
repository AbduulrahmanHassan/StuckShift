using System.Collections.Generic;
using UnityEngine;

public class PlayfieldWalls : MonoBehaviour
{
    [System.Serializable]
    public class ZoneWallVisual
    {
        public PlatformZone zone;
        [Tooltip("Prefab for ONE wall segment in this zone (an object with a SpriteRenderer). " +
                 "Set its sorting layer / order inside the prefab.")]
        public GameObject prefab;
    }

    [Header("SETTINGS")]
    [SerializeField] private GeneratorSettings settings;
    [SerializeField] private Transform targetCamera;

    [Header("WALL POSITION")]
    [Tooltip("Added to the left wall's position. X: negative = further left, positive = into the playfield. Y: up / down.")]
    [SerializeField] private Vector2 leftWallOffset = Vector2.zero;
    [Tooltip("Added to the right wall's position. X: positive = further right, negative = into the playfield. Y: up / down.")]
    [SerializeField] private Vector2 rightWallOffset = Vector2.zero;
    [Tooltip("Walls follow the camera up and down. Untick to keep them at Y = offset.")]
    [SerializeField] private bool followCameraY = true;

    [Header("BASE WALL (collider + optional sprite)")]
    [Tooltip("Optional. Used only for walls this script creates. Leave empty if you only use zone prefabs.")]
    [SerializeField] private Sprite wallSprite;
    [SerializeField] private Color wallColor = Color.white;
    [Tooltip("Must match a Sorting Layer name in Project Settings > Tags and Layers. " +
             "Only used for walls this script creates itself.")]
    [SerializeField] private string sortingLayerName = "Default";
    [SerializeField] private int sortingOrder = -1;

    [Header("EXISTING WALL OBJECTS (optional)")]
    [Tooltip("Assign your own wall objects to edit their SpriteRenderer in the Inspector. " +
             "Tip: right-click this component > 'Create Wall Objects (editable)'.")]
    [SerializeField] private Transform leftWallObject;
    [SerializeField] private Transform rightWallObject;

    [Header("ZONE VISUALS (optional)")]
    [Tooltip("Needed to know which zone is at each height. Drag in your PlatformRowGenerator.")]
    [SerializeField] private PlatformRowGenerator generator;
    [Tooltip("One wall segment prefab per zone. Zones left out use the Fallback Prefab.")]
    [SerializeField] private ZoneWallVisual[] zoneVisuals;
    [Tooltip("Used for any zone without its own prefab (Clean / tutorial floors, for example).")]
    [SerializeField] private GameObject fallbackPrefab;
    [Tooltip("Height of one wall segment in world units.")]
    [SerializeField, Min(0.5f)] private float segmentHeight = 4f;
    [Tooltip("Scale each prefab to (Wall Thickness x Segment Height). Assumes a 1x1 world-unit sprite. " +
             "Untick to keep the prefab's own scale.")]
    [SerializeField] private bool scalePrefabToSegment = true;
    [Tooltip("Flip the right wall's segments so they mirror the left.")]
    [SerializeField] private bool mirrorRightWall = true;
    [Tooltip("Shift where the wall changes zone, in world units (negative = earlier / lower).")]
    [SerializeField] private float zoneBoundaryOffsetY = 0f;

    [Header("PALETTE LINK (optional)")]
    [Tooltip("Drag in your KeyBackgroundGenerator. The walls then take their colour from its current palette, " +
             "and recolour together with the keys and camera background whenever the palette changes.")]
    [SerializeField] private KeyBackgroundGenerator paletteSource;

    [Header("DIMENSIONS")]
    [SerializeField] private float wallThickness = 0.5f;
    [SerializeField] private float wallHeight = 40f;

    private class Segment
    {
        public GameObject go;
        public GameObject prefab;
        public SpriteRenderer sr;
    }

    private bool hasPaletteTint;
    private Color paletteTint = Color.white;

    private Transform leftWall;
    private Transform rightWall;

    private Transform visualsRoot;
    private readonly Dictionary<int, Segment> leftSegments = new Dictionary<int, Segment>();
    private readonly Dictionary<int, Segment> rightSegments = new Dictionary<int, Segment>();
    private readonly Dictionary<GameObject, Stack<GameObject>> pools = new Dictionary<GameObject, Stack<GameObject>>();
    private readonly List<int> removeBuffer = new List<int>();

    private bool UseZoneVisuals =>
        fallbackPrefab != null || (zoneVisuals != null && zoneVisuals.Length > 0);

    private void Start()
    {
        if (settings == null)
        {
            Debug.LogError("PlayfieldWalls: Missing Settings.", this);
            return;
        }

        if (targetCamera == null && Camera.main != null)
            targetCamera = Camera.main.transform;

        if (targetCamera == null)
        {
            Debug.LogError("Main Camera not found.", this);
            return;
        }

        leftWall = leftWallObject != null
            ? PrepareExistingWall(leftWallObject)
            : CreateWall("LeftWall");

        rightWall = rightWallObject != null
            ? PrepareExistingWall(rightWallObject)
            : CreateWall("RightWall");

        if (UseZoneVisuals)
        {
            // The zone segments are the visuals; the base walls are collision only.
            HideBaseRenderer(leftWall);
            HideBaseRenderer(rightWall);

            visualsRoot = new GameObject("WallVisuals").transform;
            visualsRoot.SetParent(transform, false);

            if (generator == null)
                Debug.LogWarning("PlayfieldWalls: no Generator assigned, every height uses the Clean zone.", this);
        }

        UpdateWalls();

        if (paletteSource != null)
        {
            paletteSource.PaletteChanged += OnPaletteChanged;

            // The generator may already have picked its palette before this Start ran.
            if (paletteSource.CurrentPalette != null)
                OnPaletteChanged(paletteSource.CurrentPalette);
        }
    }

    private void OnDestroy()
    {
        if (paletteSource != null)
            paletteSource.PaletteChanged -= OnPaletteChanged;
    }

    /// <summary>Recolours the walls (base walls and every zone segment) with the palette's wall colour.</summary>
    private void OnPaletteChanged(KeyColorPalette palette)
    {
        if (palette == null || !palette.tintWalls)
            return;

        hasPaletteTint = true;
        paletteTint = palette.wallColor;

        TintRenderer(leftWall != null ? leftWall.GetComponent<SpriteRenderer>() : null);
        TintRenderer(rightWall != null ? rightWall.GetComponent<SpriteRenderer>() : null);

        foreach (Segment s in leftSegments.Values) TintRenderer(s.sr);
        foreach (Segment s in rightSegments.Values) TintRenderer(s.sr);
    }

    private void TintRenderer(SpriteRenderer renderer)
    {
        if (renderer != null && hasPaletteTint)
            renderer.color = paletteTint;
    }

    private void LateUpdate()
    {
        if (leftWall == null || rightWall == null)
            return;

        UpdateWalls();

        if (UseZoneVisuals)
            UpdateVisuals();
    }

    // ---------------------------------------------------------------- base walls

    /// <summary>Creates a wall with a collider (and a SpriteRenderer if a Wall Sprite is set).</summary>
    private Transform CreateWall(string wallName)
    {
        GameObject wall = new GameObject(wallName);
        wall.transform.SetParent(transform);

        wall.transform.localScale = new Vector3(
            wallThickness,
            wallHeight,
            1f
        );

        BoxCollider2D collider =
            wall.AddComponent<BoxCollider2D>();

        collider.size = Vector2.one;
        collider.isTrigger = false;

        if (wallSprite != null)
        {
            SpriteRenderer renderer =
                wall.AddComponent<SpriteRenderer>();

            renderer.sprite = wallSprite;
            renderer.color = wallColor;
            renderer.sortingLayerName = sortingLayerName;
            renderer.sortingOrder = sortingOrder;
        }

        return wall.transform;
    }

    /// <summary>
    /// Uses a wall object you made yourself. Only makes sure it has a collider and sets its size.
    /// Sorting layer, order, colour and material stay whatever you set.
    /// </summary>
    private Transform PrepareExistingWall(Transform wall)
    {
        wall.localScale = new Vector3(
            wallThickness,
            wallHeight,
            1f
        );

        BoxCollider2D collider = wall.GetComponent<BoxCollider2D>();
        if (collider == null)
        {
            collider = wall.gameObject.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            collider.isTrigger = false;
        }

        SpriteRenderer renderer = wall.GetComponent<SpriteRenderer>();
        if (renderer == null && wallSprite != null)
        {
            renderer = wall.gameObject.AddComponent<SpriteRenderer>();
            renderer.color = wallColor;
            renderer.sortingLayerName = sortingLayerName;
            renderer.sortingOrder = sortingOrder;
        }

        if (renderer != null && renderer.sprite == null)
            renderer.sprite = wallSprite;

        return wall;
    }

    private static void HideBaseRenderer(Transform wall)
    {
        SpriteRenderer renderer = wall.GetComponent<SpriteRenderer>();
        if (renderer != null)
            renderer.enabled = false;
    }

    private void UpdateWalls()
    {
        float halfWidth = settings.worldWidth / 2f;
        float baseY = followCameraY ? targetCamera.position.y : 0f;

        leftWall.position = new Vector3(
            -halfWidth - wallThickness / 2f + leftWallOffset.x,
            baseY + leftWallOffset.y,
            0f
        );

        rightWall.position = new Vector3(
            halfWidth + wallThickness / 2f + rightWallOffset.x,
            baseY + rightWallOffset.y,
            0f
        );
    }

    // ---------------------------------------------------------------- zone visuals

    private void UpdateVisuals()
    {
        float camY = targetCamera.position.y;
        float visibleHalf = wallHeight * 0.5f + segmentHeight;

        int minSlot = Mathf.FloorToInt((camY - visibleHalf) / segmentHeight);
        int maxSlot = Mathf.FloorToInt((camY + visibleHalf) / segmentHeight);

        SyncSide(leftSegments, leftWall.position.x, leftWallOffset.y, false, minSlot, maxSlot);
        SyncSide(rightSegments, rightWall.position.x, rightWallOffset.y, mirrorRightWall, minSlot, maxSlot);
    }

    private void SyncSide(
        Dictionary<int, Segment> segments,
        float x,
        float offsetY,
        bool mirror,
        int minSlot,
        int maxSlot
    )
    {
        // Give back segments that scrolled out of range.
        removeBuffer.Clear();
        foreach (KeyValuePair<int, Segment> kv in segments)
        {
            if (kv.Key < minSlot || kv.Key > maxSlot)
                removeBuffer.Add(kv.Key);
        }

        for (int i = 0; i < removeBuffer.Count; i++)
        {
            Release(segments[removeBuffer[i]]);
            segments.Remove(removeBuffer[i]);
        }

        // Make sure every visible slot has the right prefab for its zone.
        for (int slot = minSlot; slot <= maxSlot; slot++)
        {
            float centerY = (slot + 0.5f) * segmentHeight;
            PlatformZone zone = GetZoneAt(centerY + zoneBoundaryOffsetY);
            GameObject prefab = PrefabFor(zone);

            if (prefab == null)
                continue;

            if (segments.TryGetValue(slot, out Segment segment))
            {
                if (segment.prefab != prefab)
                {
                    Release(segment);
                    segment = Acquire(prefab, mirror);
                    segments[slot] = segment;
                }
            }
            else
            {
                segment = Acquire(prefab, mirror);
                segments[slot] = segment;
            }

            segment.go.transform.position = new Vector3(x, centerY + offsetY, 0f);
        }
    }

    private PlatformZone GetZoneAt(float y)
    {
        return generator != null ? generator.GetZoneAtHeight(y) : PlatformZone.Clean;
    }

    private GameObject PrefabFor(PlatformZone zone)
    {
        if (zoneVisuals != null)
        {
            for (int i = 0; i < zoneVisuals.Length; i++)
            {
                if (zoneVisuals[i] != null &&
                    zoneVisuals[i].zone == zone &&
                    zoneVisuals[i].prefab != null)
                    return zoneVisuals[i].prefab;
            }
        }

        return fallbackPrefab;
    }

    private Segment Acquire(GameObject prefab, bool mirror)
    {
        GameObject go = null;

        if (pools.TryGetValue(prefab, out Stack<GameObject> pool) && pool.Count > 0)
            go = pool.Pop();

        if (go == null)
            go = Instantiate(prefab, visualsRoot);

        Vector3 scale;
        if (scalePrefabToSegment)
            scale = new Vector3(wallThickness, segmentHeight, 1f);
        else
            scale = prefab.transform.localScale;

        scale.x = Mathf.Abs(scale.x) * (mirror ? -1f : 1f);
        go.transform.localScale = scale;

        go.SetActive(true);

        SpriteRenderer segmentRenderer = go.GetComponentInChildren<SpriteRenderer>();
        TintRenderer(segmentRenderer); // new segments pick up the current palette colour

        return new Segment { go = go, prefab = prefab, sr = segmentRenderer };
    }

    private void Release(Segment segment)
    {
        if (segment == null || segment.go == null)
            return;

        segment.go.SetActive(false);

        if (!pools.TryGetValue(segment.prefab, out Stack<GameObject> pool))
        {
            pool = new Stack<GameObject>();
            pools[segment.prefab] = pool;
        }

        pool.Push(segment.go);
    }

    // ---------------------------------------------------------------- editor helpers

    /// <summary>
    /// Right-click the component header > "Create Wall Objects (editable)".
    /// Makes the two walls as real child objects in the scene so you can select them
    /// and edit their SpriteRenderer (sorting layer, order...) in the Inspector.
    /// </summary>
    [ContextMenu("Create Wall Objects (editable)")]
    private void CreateEditableWalls()
    {
        if (leftWallObject != null || rightWallObject != null)
        {
            Debug.LogWarning(
                "PlayfieldWalls: wall objects are already assigned. Clear them first to re-create.",
                this
            );
            return;
        }

        leftWallObject = CreateWall("LeftWall");
        rightWallObject = CreateWall("RightWall");

        if (settings != null)
        {
            float halfWidth = settings.worldWidth / 2f;
            leftWallObject.position = new Vector3(-halfWidth - wallThickness / 2f + leftWallOffset.x, leftWallOffset.y, 0f);
            rightWallObject.position = new Vector3(halfWidth + wallThickness / 2f + rightWallOffset.x, rightWallOffset.y, 0f);
        }

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCreatedObjectUndo(leftWallObject.gameObject, "Create Left Wall");
        UnityEditor.Undo.RegisterCreatedObjectUndo(rightWallObject.gameObject, "Create Right Wall");
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    private void OnDrawGizmosSelected()
    {
        if (settings == null)
            return;

        float halfWidth = settings.worldWidth / 2f;
        float y = targetCamera != null && followCameraY ? targetCamera.position.y : 0f;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(
            new Vector3(-halfWidth - wallThickness / 2f + leftWallOffset.x, y + leftWallOffset.y, 0f),
            new Vector3(wallThickness, wallHeight, 0.1f));

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube(
            new Vector3(halfWidth + wallThickness / 2f + rightWallOffset.x, y + rightWallOffset.y, 0f),
            new Vector3(wallThickness, wallHeight, 0.1f));
    }
}
