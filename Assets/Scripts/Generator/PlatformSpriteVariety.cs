using UnityEngine;

/// <summary>
/// Adds visual variety to a platform prefab: random sprite, optional horizontal flip,
/// slight brightness change, and optional decorations (stains, crumbs, hair strands...).
///
/// Put this on the ROOT of each zone's platform prefab and give each zone its own sprites.
/// PlatformRowGenerator calls Apply(seed) after Initialize, using a seeded number, so the
/// same run seed always produces the same looks. Pooled platforms are re-rolled every time
/// they are reused. Allocation-free.
/// </summary>
public class PlatformSpriteVariety : MonoBehaviour
{
    [Header("Sprite")]
    [Tooltip("The renderer to change. Auto-found on this object or its children if empty.")]
    [SerializeField] private SpriteRenderer target;
    [Tooltip("Sprites to pick from. Add the same sprite twice to make it more common. " +
             "All should share the same size, pivot and slice borders as the prefab's base sprite.")]
    [SerializeField] private Sprite[] variants;
    [SerializeField] private bool allowFlipX = false;

    [Header("Shade")]
    [Tooltip("Random brightness change, e.g. 0.08 = plus or minus 8%. 0 = do not touch colour.")]
    [SerializeField, Range(0f, 0.3f)] private float brightnessJitter = 0f;

    [Header("Debug")]
    [Tooltip("Logs every time Apply runs, so you can confirm the generator is calling it.")]
    [SerializeField] private bool debugLog = false;

    [Header("Decorations")]
    [Tooltip("Optional child objects (stain, crumbs, sticker...). Each one is switched on by chance.")]
    [SerializeField] private GameObject[] decorations;
    [SerializeField, Range(0f, 1f)] private float decorationChance = 0.3f;

    private Color baseColor = Color.white;
    private bool cached;

    private void Awake()
    {
        Cache();
    }

    private void Cache()
    {
        if (cached) return;
        if (target == null) target = GetComponentInChildren<SpriteRenderer>();
        if (target != null) baseColor = target.color;
        cached = true;
    }

    /// <summary>Call after the platform's Initialize. Same seed = same look.</summary>
    public void Apply(int seed)
    {
        Cache();

        if (target == null)
            Debug.LogWarning("PlatformSpriteVariety: no Target SpriteRenderer found.", this);

        if (target != null)
        {
            if (variants != null && variants.Length > 0)
            {
                Sprite chosen = variants[(int)(Hash(seed, 1) % (uint)variants.Length)];
                target.sprite = chosen;
                if (debugLog)
                    Debug.Log($"PlatformSpriteVariety on '{name}': seed {seed} -> {(chosen != null ? chosen.name : "NULL sprite")}", this);
            }
            else if (debugLog)
            {
                Debug.Log($"PlatformSpriteVariety on '{name}': Variants list is empty.", this);
            }

            if (allowFlipX)
                target.flipX = (Hash(seed, 2) & 1u) == 0u;

            if (brightnessJitter > 0f)
            {
                float b = 1f + (Rand01(seed, 3) * 2f - 1f) * brightnessJitter;
                target.color = new Color(
                    Mathf.Clamp01(baseColor.r * b),
                    Mathf.Clamp01(baseColor.g * b),
                    Mathf.Clamp01(baseColor.b * b),
                    baseColor.a);
            }
        }

        if (decorations != null)
        {
            for (int i = 0; i < decorations.Length; i++)
            {
                if (decorations[i] != null)
                    decorations[i].SetActive(Rand01(seed, 10 + i) < decorationChance);
            }
        }
    }

    // Small deterministic integer hash (no System.Random allocation).
    private static uint Hash(int seed, int salt)
    {
        unchecked
        {
            uint h = (uint)seed * 747796405u + (uint)salt * 2891336453u;
            h ^= h >> 16;
            h *= 2246822519u;
            h ^= h >> 13;
            h *= 3266489917u;
            h ^= h >> 16;
            return h;
        }
    }

    private static float Rand01(int seed, int salt)
    {
        return (Hash(seed, salt) & 0xFFFFFFu) / (float)0x1000000;
    }
}
