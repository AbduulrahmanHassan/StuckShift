
using UnityEngine;

public class PlayfieldWalls : MonoBehaviour
{
    [Header("SETTINGS")]
    [SerializeField] private GeneratorSettings settings;
    [SerializeField] private Transform targetCamera;

    [Header("VISUALS")]
    [SerializeField] private Sprite wallSprite;
    [SerializeField] private Color wallColor = Color.white;
    [SerializeField] private int sortingOrder = -1;

    [Header("DIMENSIONS")]
    [SerializeField] private float wallThickness = 0.5f;
    [SerializeField] private float wallHeight = 40f;

    private Transform leftWall;
    private Transform rightWall;

    private void Start()
    {
        if (settings == null || wallSprite == null)
        {
            Debug.LogError(
                "PlayfieldWalls: Missing Settings or Wall Sprite.",
                this
            );
            return;
        }

        if (targetCamera == null && Camera.main != null)
            targetCamera = Camera.main.transform;

        if (targetCamera == null)
        {
            Debug.LogError("Main Camera not found.", this);
            return;
        }

        CreateWalls();
        UpdateWalls();
    }

    private void LateUpdate()
    {
        if (leftWall != null && rightWall != null)
            UpdateWalls();
    }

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

        SpriteRenderer renderer =
            wall.AddComponent<SpriteRenderer>();

        renderer.sprite = wallSprite;
        renderer.color = wallColor;
        renderer.sortingOrder = sortingOrder;

        return wall.transform;
    }

    private void CreateWalls()
    {
        leftWall = CreateWall("LeftWall");
        rightWall = CreateWall("RightWall");
    }

    private void UpdateWalls()
    {
        float halfWidth = settings.worldWidth / 2f;

        float cameraY = targetCamera.position.y;

        leftWall.position = new Vector3(
            -halfWidth - wallThickness / 2f,
            cameraY,
            0f
        );

        rightWall.position = new Vector3(
            halfWidth + wallThickness / 2f,
            cameraY,
            0f
        );
    }
}
