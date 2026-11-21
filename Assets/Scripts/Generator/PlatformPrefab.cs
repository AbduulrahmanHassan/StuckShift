
using UnityEngine;
using StuckShift.Shared;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(PlatformEffector2D))]
public class PlatformPrefab : MonoBehaviour
{
    [Header("PHYSICS")]
    [Min(0.01f)]
    [SerializeField] private float platformThickness = 0.2f;

    [Header("VISUALS")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("COLLISION")]
    [SerializeField] private BoxCollider2D platformCollider;

    [SerializeField] private PlatformEffector2D platformEffector;
    [SerializeField] private PlatformFloorMarker floorMarker;

    public PlatformData CurrentData { get; private set; }

    public float Width { get; private set; }

    private void Awake()
    {
        CacheComponents();
        ConfigureCollision();
    }

    private void Reset()
    {
        CacheComponents();
        ConfigureCollision();
    }

    private void CacheComponents()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (platformCollider == null)
            platformCollider = GetComponent<BoxCollider2D>();

        if (platformEffector == null)
            platformEffector = GetComponent<PlatformEffector2D>();

        if (floorMarker == null)
            floorMarker = GetComponent<PlatformFloorMarker>();
    }

    private void ConfigureCollision()
    {
        if (platformCollider == null ||
            platformEffector == null)
            return;

        platformCollider.size = Vector2.one;
        platformCollider.usedByEffector = true;

        platformEffector.useOneWay = true;
        platformEffector.useSideFriction = false;
        platformEffector.useSideBounce = false;
        platformEffector.surfaceArc = 180f;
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

        ConfigureCollision();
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
