using UnityEngine;

public class PlayfieldWalls : MonoBehaviour
{
    [Header("SETTINGS")]
    [SerializeField] private GeneratorSettings settings;
    [SerializeField] private Transform targetCamera;

    [Header("VISUALS")]
    [SerializeField] private Sprite wallSprite;
    [SerializeField] private Color wallColor = Color.white;
    [Tooltip("Must match a Sorting Layer name in Project Settings > Tags and Layers. " +
             "Only used for walls this script creates itself.")]
    [SerializeField] private string sortingLayerName = "Default";
    [SerializeField] private int sortingOrder = -1;

    [Header("EXISTING WALL OBJECTS (optional)")]
    [Tooltip("Assign your own wall objects to edit their SpriteRenderer (sorting layer, order, material...) " +
             "in the Inspector. This script then only sizes and moves them. " +
             "Tip: right-click this component > 'Create Wall Objects (editable)' to make them for you.")]
    [SerializeField] private Transform leftWallObject;
    [SerializeField] private Transform rightWallObject;

    [Header("DIMENSIONS")]
    [SerializeField] private float wallThickness = 0.5f;
    [SerializeField] private float wallHeight = 40f;

    private Transform leftWall;
    private Transform rightWall;

    private void Start()
    {
        if (settings == null)
        {
            Debug.LogError("PlayfieldWalls: Missing Settings.", this);
            return;
        }

        bool needsSprite = leftWallObject == null || rightWallObject == null;
        if (needsSprite && wallSprite == null)
        {
            Debug.LogError(
                "PlayfieldWalls: Missing Wall Sprite (needed to create walls).",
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

        leftWall = leftWallObject != null
            ? PrepareExistingWall(leftWallObject)
            : CreateWall("LeftWall");

        rightWall = rightWallObject != null
            ? PrepareExistingWall(rightWallObject)
            : CreateWall("RightWall");

        UpdateWalls();
    }

    private void LateUpdate()
    {
        if (leftWall != null && rightWall != null)
            UpdateWalls();
    }

    /// <summary>Creates a wall with a collider and a SpriteRenderer.</summary>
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
        renderer.sortingLayerName = sortingLayerName;
        renderer.sortingOrder = sortingOrder;

        return wall.transform;
    }

    /// <summary>
    /// Uses a wall object you made yourself. Only makes sure it has the components it needs
    /// and sets its size. Sorting layer, order, colour and material stay whatever you set.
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
        if (renderer == null)
        {
            renderer = wall.gameObject.AddComponent<SpriteRenderer>();
            renderer.color = wallColor;
            renderer.sortingLayerName = sortingLayerName;
            renderer.sortingOrder = sortingOrder;
        }

        // Only fill in the sprite if you left it empty.
        if (renderer.sprite == null)
            renderer.sprite = wallSprite;

        return wall;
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

        if (wallSprite == null)
        {
            Debug.LogError("PlayfieldWalls: assign a Wall Sprite first.", this);
            return;
        }

        leftWallObject = CreateWall("LeftWall");
        rightWallObject = CreateWall("RightWall");

        if (settings != null)
        {
            float halfWidth = settings.worldWidth / 2f;
            leftWallObject.position = new Vector3(-halfWidth - wallThickness / 2f, 0f, 0f);
            rightWallObject.position = new Vector3(halfWidth + wallThickness / 2f, 0f, 0f);
        }

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCreatedObjectUndo(leftWallObject.gameObject, "Create Left Wall");
        UnityEditor.Undo.RegisterCreatedObjectUndo(rightWallObject.gameObject, "Create Right Wall");
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
}
