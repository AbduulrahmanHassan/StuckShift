using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Celeste-style 2D hair: a chain of nodes. Node 0 is pinned to an anchor (the head).
/// Every other node eases toward the node before it, is pushed by gravity, and is
/// clamped to a fixed segment length.
///
/// Two tick boxes control how much you set up yourself:
///  - Use Custom Anchor: tick it and drag your own Transform into "Anchor".
///    Untick it and the object this script sits on IS the anchor (move it to the head).
///  - Use Custom Parts: tick it and drag your own objects (sprites, prefabs, anything)
///    into "Custom Parts", ordered root -> tip. Untick it and the script generates
///    outlined circles for you.
/// </summary>
public class Hair2D : MonoBehaviour
{
    [Header("Anchor")]
    public bool useCustomAnchor = false;
    public Transform anchor;               // only used when useCustomAnchor is ticked
    public Vector2 anchorOffset = new Vector2(-0.05f, 0.05f);
    public SpriteRenderer facingSource;    // optional: flipX mirrors the anchor offset

    [Header("Parts")]
    public bool useCustomParts = false;
    public List<Transform> customParts = new List<Transform>(); // root -> tip
    public bool scaleCustomParts = false;  // resize custom parts from the radius values below
    public Sprite circleSprite;            // auto parts only: white filled circle
    [Min(2)] public int nodeCount = 6;     // auto parts only
    public Color hairColor = new Color(0.67f, 0.2f, 0.2f);       // auto parts only
    public Color outlineColor = new Color(0.1f, 0.05f, 0.1f);    // auto parts only
    public float outlineSize = 0.02f;      // auto parts only

    [Header("Shape")]
    public float segmentLength = 0.09f;    // max distance between neighbouring nodes (world units)
    public float startRadius = 0.12f;
    public float endRadius = 0.05f;

    [Header("Dynamics")]
    public float followSpeed = 30f;        // higher = stiffer hair
    public Vector2 gravity = new Vector2(0f, -0.6f); // world units / sec
    [Range(0f, 1f)] public float stiffnessFalloff = 0.9f; // each node follows a bit looser than the last

    [Header("Rendering (auto parts)")]
    public string sortingLayer = "Default";
    public int sortingOrder = -1;
    public bool snapToPixelGrid = false;
    public float pixelsPerUnit = 16f;

    Vector2[] pos;
    SpriteRenderer[] fill;
    SpriteRenderer[] outline;
    int count;

    Transform AnchorTransform => useCustomAnchor && anchor != null ? anchor : transform;

    void Start()
    {
        Build();
        Reset();
    }

    void OnValidate()
    {
        nodeCount = Mathf.Max(2, nodeCount);
    }

    void Build()
    {
        if (useCustomParts)
        {
            customParts.RemoveAll(p => p == null);
            count = customParts.Count;
            if (count < 2)
            {
                Debug.LogWarning("Hair2D: Use Custom Parts is ticked but fewer than 2 parts are assigned.", this);
                enabled = false;
                return;
            }
            // detach so the chain moves in world space and isn't dragged by a parent
            foreach (var p in customParts) p.SetParent(null, true);
            pos = new Vector2[count];
            return;
        }

        if (circleSprite == null)
        {
            Debug.LogWarning("Hair2D: assign a Circle Sprite (or tick Use Custom Parts).", this);
            enabled = false;
            return;
        }

        count = nodeCount;
        pos = new Vector2[count];
        fill = new SpriteRenderer[count];
        outline = new SpriteRenderer[count];
        for (int i = 0; i < count; i++)
        {
            outline[i] = MakeRenderer("HairOutline" + i, sortingOrder - 1);
            fill[i] = MakeRenderer("HairFill" + i, sortingOrder);
        }
    }

    SpriteRenderer MakeRenderer(string n, int order)
    {
        var go = new GameObject(n);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = circleSprite;
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = order;
        return sr;
    }

    /// <summary>Recolour the cloak. Works for generated parts and custom sprite parts.</summary>
    public void SetColors(Color fillColor, Color outlineCol)
    {
        hairColor = fillColor;
        outlineColor = outlineCol;

        if (useCustomParts)
        {
            foreach (var p in customParts)
            {
                if (p == null) continue;
                var sr = p.GetComponent<SpriteRenderer>();
                if (sr != null) sr.color = fillColor;
            }
        }
    }

    /// <summary>Snap the whole chain to the anchor (call after teleporting the character).</summary>
    public void Reset()
    {
        if (pos == null) return;
        Vector2 a = AnchorWorld();
        for (int i = 0; i < count; i++) pos[i] = a;
        Render();
    }

    Vector2 AnchorWorld()
    {
        Vector2 off = anchorOffset;
        if (facingSource != null && facingSource.flipX) off.x = -off.x;
        return (Vector2)AnchorTransform.position + off;
    }

    void LateUpdate()
    {
        if (pos == null) return;
        Simulate(Time.deltaTime);
        Render();
    }

    void Simulate(float dt)
    {
        pos[0] = AnchorWorld();

        float rate = followSpeed;
        for (int i = 1; i < count; i++)
        {
            Vector2 target = pos[i - 1];

            float t = 1f - Mathf.Exp(-rate * dt);      // frame-rate independent smoothing
            Vector2 p = Vector2.Lerp(pos[i], target, t);
            p += gravity * dt;

            Vector2 d = p - target;                    // distance constraint
            float len = d.magnitude;
            if (len > segmentLength)
                p = target + d / len * segmentLength;

            pos[i] = p;
            rate *= stiffnessFalloff;
        }
    }

    void Render()
    {
        float z = AnchorTransform.position.z;

        for (int i = 0; i < count; i++)
        {
            float k = count > 1 ? i / (float)(count - 1) : 0f;
            float r = Mathf.Lerp(startRadius, endRadius, k);

            Vector3 p = pos[i];
            if (snapToPixelGrid)
            {
                p.x = Mathf.Round(p.x * pixelsPerUnit) / pixelsPerUnit;
                p.y = Mathf.Round(p.y * pixelsPerUnit) / pixelsPerUnit;
            }
            p.z = z;

            if (useCustomParts)
            {
                var part = customParts[i];
                if (part == null) continue;
                part.position = p;
                if (scaleCustomParts)
                {
                    // scale relative to the first part's authored size
                    float s = r / Mathf.Max(0.0001f, startRadius);
                    part.localScale = new Vector3(s, s, 1f);
                }
            }
            else
            {
                Place(fill[i], p, r, hairColor);
                Place(outline[i], p, r + outlineSize, outlineColor);
            }
        }
    }

    void Place(SpriteRenderer sr, Vector3 p, float radius, Color c)
    {
        float s = radius / sr.sprite.bounds.extents.x;
        sr.transform.position = p;
        sr.transform.localScale = new Vector3(s, s, 1f);
        sr.color = c;
    }

    void OnDestroy()
    {
        if (fill == null) return; // custom parts are yours; only generated ones are cleaned up
        for (int i = 0; i < fill.Length; i++)
        {
            if (fill[i]) Destroy(fill[i].gameObject);
            if (outline[i]) Destroy(outline[i].gameObject);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 a = AnchorTransform.position + (Vector3)anchorOffset;
        Gizmos.DrawWireSphere(a, 0.04f); // shows where the hair attaches, even before Play

        if (pos == null) return;
        Gizmos.color = Color.yellow;
        for (int i = 0; i < pos.Length; i++) Gizmos.DrawWireSphere(pos[i], 0.03f);
    }
}
