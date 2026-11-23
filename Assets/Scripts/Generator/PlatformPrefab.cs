using UnityEngine;
using StuckShift.Shared;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class PlatformPrefab : MonoBehaviour
{
    [Header("PHYSICS")]
    [Min(0.01f)]
    [SerializeField] private float platformThickness = 0.2f;

    [Header("VISUALS")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("COLLISION")]
    [Tooltip("Size and offset are NOT overwritten by code. Set them on the prefab. " +
             "They are in local units, so they scale with (width, platformThickness).")]
    [SerializeField] private BoxCollider2D platformCollider;

    [SerializeField] private PlatformFloorMarker floorMarker;

    public PlatformData CurrentData { get; private set; }

    public float Width { get; private set; }

    private void Awake()
    {
        CacheComponents();
    }

    private void Reset()
    {
        CacheComponents();
    }

    private void CacheComponents()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (platformCollider == null)
            platformCollider = GetComponent<BoxCollider2D>();

        if (floorMarker == null)
            floorMarker = GetComponent<PlatformFloorMarker>();
    }

    public void Initialize(PlatformData data)
    {
        if (data == null)
        {
            Debug.LogError(
                "Cannot initialize platform: PlatformData is null.",
                this
            );

            return;
        }

        CacheComponents();

        CurrentData = data;
        Width = data.width;

        if (floorMarker != null)
        {
            floorMarker.FloorIndex = data.floorIndex;
        }
        else
        {
            Debug.LogError(
                "PlatformPrefab is missing PlatformFloorMarker.",
                this
            );
        }

        transform.position = new Vector3(
            data.position.x,
            data.position.y,
            0f
        );

        transform.localScale = new Vector3(
            data.width,
            platformThickness,
            1f
        );
    }

    public void SetVisual(Sprite sprite)
    {
        CacheComponents();

        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = sprite;
        }
    }

    public void SetSortingOrder(int order)
    {
        CacheComponents();

        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = order;
        }
    }

    public void ResetPlatform()
    {
        CurrentData = null;
        Width = 0f;

        gameObject.SetActive(false);
    }
}
