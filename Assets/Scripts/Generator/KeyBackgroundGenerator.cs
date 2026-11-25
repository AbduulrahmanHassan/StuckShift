using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generates a random, endless parallax background of keyboard keys.
/// Far layers = smaller, darker, denser, and move less with the camera.
/// Near layers = bigger, brighter, sparser, and move more.
///
/// Put this on an empty GameObject in your gameplay scene. It builds its keys
/// at runtime (SpriteRenderers, no prefab needed) and keeps them wrapped around
/// the camera so the background never runs out.
/// </summary>
public class KeyBackgroundGenerator : MonoBehaviour
{
    [Header("Sprites")]
    [Tooltip("Normal 32x32 key sprites.")]
    [SerializeField] private Sprite[] keySprites;
    [Tooltip("Optional wider keys (Shift, Enter, Space...). Leave empty to skip.")]
    [SerializeField] private Sprite[] wideKeySprites;
    [SerializeField, Range(0f, 1f)] private float wideKeyChance = 0.08f;

    [Header("Layers (index 0 = farthest)")]
    [SerializeField, Range(1, 8)] private int layerCount = 4;
    [Tooltip("World size the keys are spread over. Must be bigger than the camera view.")]
    [SerializeField] private Vector2 coverageArea = new Vector2(48f, 28f);

    [Header("Size (far -> near)")]
    [SerializeField] private float farScale = 0.5f;
    [SerializeField] private float nearScale = 1.25f;
    [Tooltip("Random size variation per key, e.g. 0.15 = plus or minus 15%.")]
    [SerializeField, Range(0f, 0.5f)] private float sizeJitter = 0.15f;

    [Header("Shade (far -> near)")]
    [SerializeField] private Color farColor = new Color(0.10f, 0.11f, 0.22f, 1f);
    [SerializeField] private Color nearColor = new Color(0.50f, 0.56f, 0.85f, 1f);
    [Tooltip("Random brightness variation per key.")]
    [SerializeField, Range(0f, 0.3f)] private float brightnessJitter = 0.08f;

    [Header("Density (far -> near)")]
    [Tooltip("Cell size as a multiple of key size. Bigger = more space between keys.")]
    [SerializeField] private float farSpacing = 1.3f;
    [SerializeField] private float nearSpacing = 3.0f;
    [Tooltip("Chance a cell contains a key.")]
    [SerializeField, Range(0f, 1f)] private float farFill = 0.85f;
    [SerializeField, Range(0f, 1f)] private float nearFill = 0.35f;
    [Tooltip("Offset every other row by half a cell, like a real keyboard.")]
    [SerializeField] private bool staggerRows = true;

    [Header("Parallax (far -> near)")]
    [Tooltip("How much a layer follows the camera. 1 = glued to the screen, 0 = fixed in the world.")]
    [SerializeField, Range(0f, 1f)] private float farFollow = 0.92f;
    [SerializeField, Range(0f, 1f)] private float nearFollow = 0.55f;
    [Tooltip("Slow constant drift in world units per second (scaled by depth). Zero for none.")]
    [SerializeField] private Vector2 drift = Vector2.zero;

    [Header("Look")]
    [SerializeField] private string sortingLayerName = "Default";
    [SerializeField] private int baseSortingOrder = -50;
    [SerializeField] private float maxTilt = 0f;
    [Tooltip("Snap positions to the pixel grid to avoid shimmer. 0 = off.")]
    [SerializeField] private float snapToPixelsPerUnit = 32f;

    [Header("Randomness")]
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int seed = 12345;

    private class Key
    {
        public Transform tf;
        public Vector2 local; // position inside the coverage area (0..area)
    }

    private class Layer
    {
        public List<Key> keys = new List<Key>();
        public float follow;
        public float driftFactor;
        public Vector2 driftOffset;
    }

    private readonly List<Layer> layers = new List<Layer>();
    private Transform container;
    private Camera cam;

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

        int s = useRandomSeed ? Random.Range(int.MinValue, int.MaxValue) : seed;
        var rng = new System.Random(s);
        float R() => (float)rng.NextDouble();

        float baseSize = keySprites[0].bounds.size.x;

        for (int i = 0; i < layerCount; i++)
        {
            float t = layerCount == 1 ? 1f : i / (layerCount - 1f); // 0 far, 1 near
            float scale = Mathf.Lerp(farScale, nearScale, t);
            float spacing = Mathf.Lerp(farSpacing, nearSpacing, t);
            float fill = Mathf.Lerp(farFill, nearFill, t);
            Color layerColor = Color.Lerp(farColor, nearColor, t);

            var layer = new Layer
            {
                follow = Mathf.Lerp(farFollow, nearFollow, t),
                driftFactor = Mathf.Lerp(0.2f, 1f, t)
            };

            float cell = Mathf.Max(0.1f, baseSize * scale * spacing);
            int cols = Mathf.Max(1, Mathf.RoundToInt(coverageArea.x / cell));
            int rows = Mathf.Max(1, Mathf.RoundToInt(coverageArea.y / cell));
            float cw = coverageArea.x / cols;
            float ch = coverageArea.y / rows;

            for (int r = 0; r < rows; r++)
            {
                int skip = 0;
                float rowOffset = (staggerRows && r % 2 == 1) ? cw * 0.5f : 0f;

                for (int c = 0; c < cols; c++)
                {
                    if (skip > 0) { skip--; continue; }
                    if (R() > fill) continue;

                    float sizeMul = 1f + (R() * 2f - 1f) * sizeJitter;
                    float keyScale = scale * sizeMul;

                    Sprite sprite = keySprites[(int)(R() * keySprites.Length) % keySprites.Length];
                    int span = 1;

                    if (wideKeySprites != null && wideKeySprites.Length > 0 && R() < wideKeyChance)
                    {
                        Sprite wide = wideKeySprites[(int)(R() * wideKeySprites.Length) % wideKeySprites.Length];
                        int wideSpan = Mathf.Max(1, Mathf.CeilToInt(wide.bounds.size.x * keyScale / cw));
                        if (c + wideSpan <= cols)
                        {
                            sprite = wide;
                            span = wideSpan;
                            skip = span - 1;
                        }
                    }

                    float x = c * cw + span * cw * 0.5f + rowOffset;
                    float y = (r + 0.5f) * ch;
                    if (span == 1)
                    {
                        x += (R() - 0.5f) * cw * 0.2f;
                        y += (R() - 0.5f) * ch * 0.2f;
                    }

                    var go = new GameObject("Key");
                    go.transform.SetParent(container, false);
                    go.transform.localScale = Vector3.one * keyScale;
                    go.transform.rotation = Quaternion.Euler(0f, 0f, (R() * 2f - 1f) * maxTilt);

                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    sr.sortingLayerName = sortingLayerName;
                    sr.sortingOrder = baseSortingOrder + i;

                    float b = 1f + (R() * 2f - 1f) * brightnessJitter;
                    sr.color = new Color(
                        Mathf.Clamp01(layerColor.r * b),
                        Mathf.Clamp01(layerColor.g * b),
                        Mathf.Clamp01(layerColor.b * b),
                        layerColor.a);

                    layer.keys.Add(new Key { tf = go.transform, local = new Vector2(x, y) });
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

        UpdatePositions(0f);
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
        Vector2 half = coverageArea * 0.5f;

        foreach (Layer layer in layers)
        {
            layer.driftOffset += drift * (layer.driftFactor * dt);
            Vector2 followPos = camPos * layer.follow;

            foreach (Key k in layer.keys)
            {
                Vector2 worldBase = followPos + k.local + layer.driftOffset - half;
                Vector2 rel = worldBase - camPos;

                // Wrap around the camera so the background is endless.
                rel.x = Mathf.Repeat(rel.x + half.x, coverageArea.x) - half.x;
                rel.y = Mathf.Repeat(rel.y + half.y, coverageArea.y) - half.y;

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
