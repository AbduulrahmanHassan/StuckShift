using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generates an endless parallax background of keyboard keys in an even grid.
/// Sprites are used in array order (left to right, row by row), then repeat.
/// Far layers = smaller and darker, and move less with the camera.
/// Near layers = bigger and brighter, and move more.
///
/// Put this on an empty GameObject in your gameplay scene. It builds its keys
/// at runtime (SpriteRenderers, no prefab needed) and keeps them wrapped around
/// the camera so the background never runs out.
/// </summary>
public class KeyBackgroundGenerator : MonoBehaviour
{
    [Header("Sprites")]
    [Tooltip("Normal 32x32 key sprites, placed in this order.")]
    [SerializeField] private Sprite[] keySprites;
    [Tooltip("Optional wider keys (Shift, Enter, Space...), used in this order. Leave empty to skip.")]
    [SerializeField] private Sprite[] wideKeySprites;
    [Tooltip("Place a wide key after this many normal keys in a row. 0 = no wide keys.")]
    [SerializeField, Min(0)] private int wideKeyEvery = 0;

    [Header("Color Palettes (one is picked at random every game start)")]
    [Tooltip("Create palettes with Create > Key Background > Color Palette. Leave empty to use the colours below.")]
    [SerializeField] private KeyColorPalette[] palettes;
    [Tooltip("Never pick the same palette twice in a row (needs 2+ palettes).")]
    [SerializeField] private bool avoidRepeatingLastPalette = true;
    [Tooltip("-1 = random. 0, 1, 2... = always use that palette (handy for testing).")]
    [SerializeField] private int forcePaletteIndex = -1;

    [Header("Layers (index 0 = farthest)")]
    [SerializeField, Range(1, 8)] private int layerCount = 1;
    [Tooltip("Minimum world size of the grid. Must be bigger than the camera view.")]
    [SerializeField] private Vector2 coverageArea = new Vector2(48f, 28f);

    [Header("Size (far -> near). One layer uses the near values.")]
    [SerializeField] private float farScale = 0.5f;
    [SerializeField] private float nearScale = 1f;

    [Header("Shade (far -> near). Used only when no palettes are assigned.")]
    [SerializeField] private Color farColor = new Color(0.10f, 0.11f, 0.22f, 1f);
    [SerializeField] private Color nearColor = new Color(0.50f, 0.56f, 0.85f, 1f);

    [Header("Grid (far -> near)")]
    [Tooltip("Cell size as a multiple of key size. 1 = touching, bigger = wider gaps.")]
    [SerializeField, Min(1f)] private float farSpacing = 1.125f;
    [SerializeField, Min(1f)] private float nearSpacing = 1.125f;
    [Tooltip("Offset every other row by half a cell, like a real keyboard. Off = straight grid.")]
    [SerializeField] private bool staggerRows = false;

    [Header("Density (far -> near). One layer uses the near value.")]
    [Tooltip("Chance a grid cell gets a key. 1 = every cell filled, 0.5 = about half empty, 0 = none.")]
    [SerializeField, Range(0f, 1f)] private float farFill = 0.6f;
    [SerializeField, Range(0f, 1f)] private float nearFill = 0.6f;
    [Tooltip("Largest run of empty cells allowed in a row. Stops big holes. 0 = no limit.")]
    [SerializeField, Min(0)] private int maxEmptyInARow = 3;
    [Tooltip("Pick a different layout every game start. Untick to keep the same layout using the seed.")]
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int seed = 12345;

    [Header("Parallax (far -> near)")]
    [Tooltip("How much a layer follows the camera. 1 = glued to the screen, 0 = fixed in the world.")]
    [SerializeField, Range(0f, 1f)] private float farFollow = 0.92f;
    [SerializeField, Range(0f, 1f)] private float nearFollow = 0.55f;
    [Tooltip("Slow constant drift in world units per second (scaled by depth). Zero for none.")]
    [SerializeField] private Vector2 drift = Vector2.zero;

    [Header("Look")]
    [SerializeField] private string sortingLayerName = "Default";
    [SerializeField] private int baseSortingOrder = -50;
    [Tooltip("Snap positions to the pixel grid to avoid shimmer. 0 = off.")]
    [SerializeField] private float snapToPixelsPerUnit = 32f;

    private class Key
    {
        public Transform tf;
        public SpriteRenderer sr;
        public Vector2 local; // position inside the coverage area (0..area)
    }

    private class Layer
    {
        public List<Key> keys = new List<Key>();
        public float t; // 0 = far layer, 1 = near layer (used to recolour live)
        public Vector2 area; // exact grid size, so wrapping has no seams
        public float follow;
        public float driftFactor;
        public Vector2 driftOffset;
    }

    private readonly List<Layer> layers = new List<Layer>();
    private Transform container;
    private Camera cam;

    // Remembered between scene loads so "avoid repeating" works across restarts.
    private static int lastPaletteIndex = -1;

    // A skin can choose the palette before Start() calls Generate().
    private KeyColorPalette requestedPalette;
    private bool hasRequestedPalette;

    /// <summary>The palette used by the current background (null if none are assigned).</summary>
    public KeyColorPalette CurrentPalette { get; private set; }

    private void Start()
    {
        cam = Camera.main;
        Generate();
    }

    [ContextMenu("Regenerate")]
    public void Generate()
    {
        if (keySprites == null || keySprites.Length == 0)
        {
            Debug.LogWarning("KeyBackgroundGenerator: assign at least one key sprite.", this);
            return;
        }

        Clear();
        container = new GameObject("GeneratedKeys").transform;
        container.SetParent(transform, false);

        // A gameplay skin can override the random palette before generation starts.
        // Otherwise keep the original random/forced palette behavior.
        if (hasRequestedPalette)
            CurrentPalette = requestedPalette;
        else
            PickPalette();

        Color far = farColor;
        Color near = nearColor;
        if (CurrentPalette != null)
        {
            far = CurrentPalette.farColor;
            near = CurrentPalette.nearColor;
        }

        float baseSize = keySprites[0].bounds.size.x;

        for (int i = 0; i < layerCount; i++)
        {
            float t = layerCount == 1 ? 1f : i / (layerCount - 1f); // 0 far, 1 near
            float scale = Mathf.Lerp(farScale, nearScale, t);
            float spacing = Mathf.Lerp(farSpacing, nearSpacing, t);
            Color layerColor = Color.Lerp(far, near, t);
            float fill = Mathf.Lerp(farFill, nearFill, t);
            int layerSeed = (useRandomSeed ? Random.Range(int.MinValue, int.MaxValue) : seed) + i * 7919;
            var rng = new System.Random(layerSeed);

            float cell = Mathf.Max(0.1f, baseSize * scale * spacing);
            if (snapToPixelsPerUnit > 0f)
            {
                // An even number of pixels keeps every gap identical, even with half-cell offsets.
                float halfPixels = Mathf.Max(1f, Mathf.Round(cell * snapToPixelsPerUnit * 0.5f));
                cell = halfPixels * 2f / snapToPixelsPerUnit;
            }

            int cols = Mathf.Max(1, Mathf.CeilToInt(coverageArea.x / cell));
            int rows = Mathf.Max(1, Mathf.CeilToInt(coverageArea.y / cell));
            // Staggered rows need an even count, or two matching rows meet at the wrap point.
            if (staggerRows && rows % 2 == 1) rows++;

            var layer = new Layer
            {
                t = t,
                area = new Vector2(cols * cell, rows * cell),
                follow = Mathf.Lerp(farFollow, nearFollow, t),
                driftFactor = Mathf.Lerp(0.2f, 1f, t)
            };

            int nextKey = 0;
            int nextWide = 0;

            for (int r = 0; r < rows; r++)
            {
                float rowOffset = (staggerRows && r % 2 == 1) ? cell * 0.5f : 0f;
                // Shift where wide keys start on each row so they don't form a column.
                int normalsSinceWide = wideKeyEvery > 0 ? r % wideKeyEvery : 0;
                // Rows are built from the top down so the sprite order reads naturally.
                float y = (rows - r - 0.5f) * cell;

                int c = 0;
                int emptyRun = 0;
                while (c < cols)
                {
                    // Leave some cells empty. A limit on the empty run stops large holes.
                    bool forced = maxEmptyInARow > 0 && emptyRun >= maxEmptyInARow;
                    if (!forced && rng.NextDouble() >= fill)
                    {
                        emptyRun++;
                        c++;
                        continue;
                    }

                    Sprite sprite = null;
                    int span = 1;

                    if (wideKeyEvery > 0 && normalsSinceWide >= wideKeyEvery &&
                        wideKeySprites != null && wideKeySprites.Length > 0)
                    {
                        Sprite wide = wideKeySprites[nextWide % wideKeySprites.Length];
                        // Number of cells needed while keeping at least the normal gap.
                        float needed = (wide.bounds.size.x - baseSize) * scale + cell;
                        int wideSpan = Mathf.Max(1, Mathf.CeilToInt(needed / cell - 0.001f));
                        if (c + wideSpan <= cols)
                        {
                            sprite = wide;
                            span = wideSpan;
                            nextWide++;
                            normalsSinceWide = 0;
                        }
                    }

                    if (sprite == null)
                    {
                        sprite = keySprites[nextKey % keySprites.Length];
                        nextKey++;
                        normalsSinceWide++;
                    }

                    float x = c * cell + span * cell * 0.5f + rowOffset;

                    var go = new GameObject("Key");
                    go.transform.SetParent(container, false);
                    go.transform.localScale = Vector3.one * scale;

                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    sr.sortingLayerName = sortingLayerName;
                    sr.sortingOrder = baseSortingOrder + i;
                    sr.color = layerColor;

                    layer.keys.Add(new Key { tf = go.transform, sr = sr, local = new Vector2(x, y) });
                    c += span;
                    emptyRun = 0;
                }
            }

            layers.Add(layer);
        }

        if (cam == null) cam = Camera.main;
        if (cam != null)
        {
            float viewW = cam.orthographicSize * 2f * cam.aspect;
            float viewH = cam.orthographicSize * 2f;
            if (coverageArea.x < viewW * 1.2f || coverageArea.y < viewH * 1.2f)
                Debug.LogWarning("KeyBackgroundGenerator: Coverage Area is too small for the camera view, gaps may show.", this);
        }

        ApplyPaletteColors();
        UpdatePositions(0f);
    }

    /// <summary>
    /// Fires whenever the palette is applied (on generate, and whenever you switch it).
    /// PlayfieldWalls listens to this to recolour the walls. The palette can be null.
    /// </summary>
    public event System.Action<KeyColorPalette> PaletteChanged;

    /// <summary>Recolours all keys and the camera background with the current palette, then tells listeners.</summary>
    private void ApplyPaletteColors()
    {
        Color far = farColor;
        Color near = nearColor;
        if (CurrentPalette != null)
        {
            far = CurrentPalette.farColor;
            near = CurrentPalette.nearColor;
        }

        foreach (Layer layer in layers)
        {
            Color c = Color.Lerp(far, near, layer.t);
            foreach (Key k in layer.keys)
                if (k.sr != null) k.sr.color = c;
        }

        if (CurrentPalette != null && CurrentPalette.overrideCameraBackground)
        {
            if (cam == null) cam = Camera.main;
            if (cam != null) cam.backgroundColor = CurrentPalette.cameraBackground;
        }

        PaletteChanged?.Invoke(CurrentPalette);
    }

    /// <summary>
    /// Requests the palette that should be used by the next Generate() call.
    /// Safe to call from PlayerSkinApplier.Awake(), before this component's Start().
    /// If the background has already been generated, it recolours immediately.
    /// </summary>
    public void SetPaletteForNextGeneration(KeyColorPalette palette)
    {
        if (palette == null)
        {
            Debug.LogWarning("KeyBackgroundGenerator: the requested skin palette is null.", this);
            return;
        }

        requestedPalette = palette;
        hasRequestedPalette = true;

        if (layers.Count > 0)
            SetPalette(palette);
    }

    /// <summary>Switch to a specific palette at any time, even mid-run. Keys, background and walls recolour together.</summary>
    public void SetPalette(KeyColorPalette palette)
    {
        CurrentPalette = palette;
        requestedPalette = palette;
        hasRequestedPalette = palette != null;

        if (palettes != null)
        {
            int index = System.Array.IndexOf(palettes, palette);
            if (index >= 0) lastPaletteIndex = index;
        }

        ApplyPaletteColors();
    }

    /// <summary>Switch to a new random palette mid-run (ignores Force Palette Index).</summary>
    [ContextMenu("Randomize Palette Now")]
    public void RandomizePalette()
    {
        if (palettes == null || palettes.Length == 0) return;

        // Explicit randomization clears the skin's fixed-palette override.
        requestedPalette = null;
        hasRequestedPalette = false;

        PickPalette(true);
        ApplyPaletteColors();
    }

    /// <summary>Switch to the next palette in the list, wrapping around.</summary>
    public void NextPalette()
    {
        if (palettes == null || palettes.Length == 0) return;
        int next = (lastPaletteIndex + 1) % palettes.Length;
        SetPalette(palettes[next]);
    }

    /// <summary>Chooses a random palette (or the forced one) and remembers it.</summary>
    private void PickPalette(bool ignoreForce = false)
    {
        CurrentPalette = null;

        if (palettes == null || palettes.Length == 0)
            return;

        int index;

        if (!ignoreForce && forcePaletteIndex >= 0)
        {
            index = Mathf.Min(forcePaletteIndex, palettes.Length - 1);
        }
        else
        {
            index = Random.Range(0, palettes.Length);

            if (avoidRepeatingLastPalette && palettes.Length > 1 && index == lastPaletteIndex)
                index = (index + 1 + Random.Range(0, palettes.Length - 1)) % palettes.Length;
        }

        lastPaletteIndex = index;
        CurrentPalette = palettes[index]; // may be null if the slot is empty -> falls back to the colours above

        if (CurrentPalette == null)
            Debug.LogWarning($"KeyBackgroundGenerator: palette slot {index} is empty, using the default colours.", this);
    }

    private void Clear()
    {
        layers.Clear();
        if (container != null) Destroy(container.gameObject);
    }

    private void LateUpdate()
    {
        UpdatePositions(Time.unscaledDeltaTime);
    }

    private void UpdatePositions(float dt)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Vector2 camPos = cam.transform.position;

        foreach (Layer layer in layers)
        {
            layer.driftOffset += drift * (layer.driftFactor * dt);
            Vector2 followPos = camPos * layer.follow;
            Vector2 half = layer.area * 0.5f;

            foreach (Key k in layer.keys)
            {
                Vector2 worldBase = followPos + k.local + layer.driftOffset - half;
                Vector2 rel = worldBase - camPos;

                // Wrap around the camera so the background is endless.
                rel.x = Mathf.Repeat(rel.x + half.x, layer.area.x) - half.x;
                rel.y = Mathf.Repeat(rel.y + half.y, layer.area.y) - half.y;

                Vector2 p = camPos + rel;
                if (snapToPixelsPerUnit > 0f)
                {
                    p.x = Mathf.Round(p.x * snapToPixelsPerUnit) / snapToPixelsPerUnit;
                    p.y = Mathf.Round(p.y * snapToPixelsPerUnit) / snapToPixelsPerUnit;
                }
                k.tf.position = new Vector3(p.x, p.y, 0f);
            }
        }
    }
}
