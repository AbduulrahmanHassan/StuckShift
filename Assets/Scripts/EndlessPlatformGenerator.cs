
using System.Collections.Generic;
using UnityEngine;

public class EndlessPlatformGenerator : MonoBehaviour
{
    [Header("References")]
    public Transform player;

    [Header("World")]
    public float worldWidth = 10f;
    public float wallThickness = 0.5f;
    public float wallHeight = 100f;

    [Header("Platforms")]
    public float minPlatformWidth = 1.5f;
    public float maxPlatformWidth = 3f;
    public float platformThickness = 0.2f;

    [Header("Jump Physics")]
    public float jumpVelocity = 12f;
    public float gravity = 24.525f;
    public float horizontalSpeed = 6f;
    [Range(0.1f, 1f)]
    public float reachSafety = 0.8f;

    [Header("Vertical Generation")]
    public float minVerticalGap = 0.8f;
    public float maxVerticalGap = 1.7f;

    [Header("Endless Generation")]
    public float spawnAhead = 20f;
    public float cleanupBelow = 15f;

    [Header("Starting Platform")]
    public float startingY = 0f;
    public float startingWidth = 5f;

    private class PlatformData
    {
        public GameObject gameObject;
        public float x;
        public float y;
        public float width;
    }

    private readonly List<GameObject> spawnedPlatforms =
        new List<GameObject>();

    private PlatformData previousPlatform;

    private GameObject leftWall;
    private GameObject rightWall;

    private float highestGeneratedY;
    private Sprite runtimeSprite;

    void Start()
    {
        if (player == null)
        {
            Debug.LogError("Assign the Player in the Inspector!");
            enabled = false;
            return;
        }

        if (gravity <= 0 || jumpVelocity <= 0 ||
            horizontalSpeed <= 0 || worldWidth <= 0)
        {
            Debug.LogError("Invalid generator physics settings!");
            enabled = false;
            return;
        }

        CreateRuntimeSprite();
        CreateWalls();

        previousPlatform = CreatePlatform(
            0f,
            startingY,
            startingWidth
        );

        highestGeneratedY = startingY;

        // Generate the initial platforms.
        GenerateAhead();
    }

    void Update()
    {
        if (player == null) return;

        UpdateWalls();
        GenerateAhead();
        CleanupOldPlatforms();
    }

  

    void CreateRuntimeSprite()
    {
        Texture2D texture = new Texture2D(1, 1);

        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        texture.filterMode = FilterMode.Point;

        runtimeSprite = Sprite.Create(
            texture,
            new Rect(0, 0, 1, 1),
            new Vector2(0.5f, 0.5f),
            1f
        );
    }



    void CreateWalls()
    {
        leftWall = CreateRectangle(
            "Left Wall",
            Vector2.zero,
            new Vector2(wallThickness, wallHeight),
            true
        );

        rightWall = CreateRectangle(
            "Right Wall",
            Vector2.zero,
            new Vector2(wallThickness, wallHeight),
            true
        );
    }

    void UpdateWalls()
    {
        float y = player.position.y;

        leftWall.transform.position = new Vector2(
            -worldWidth / 2f - wallThickness / 2f,
            y
        );

        rightWall.transform.position = new Vector2(
            worldWidth / 2f + wallThickness / 2f,
            y
        );
    }

   

    PlatformData CreatePlatform(
        float x,
        float y,
        float width
    )
    {
        GameObject platform = CreateRectangle(
            "Platform",
            new Vector2(x, y),
            new Vector2(width, platformThickness),
            true
        );

        PlatformData data = new PlatformData();

        data.gameObject = platform;
        data.x = x;
        data.y = y;
        data.width = width;

        spawnedPlatforms.Add(platform);

        return data;
    }

  

    void GenerateAhead()
    {
        float targetY = player.position.y + spawnAhead;

        int safetyCounter = 0;

        while (highestGeneratedY < targetY &&
               safetyCounter < 100)
        {
            GenerateNextPlatform();
            safetyCounter++;
        }

        if (safetyCounter >= 100)
        {
            Debug.LogError(
                "Generation safety limit reached!"
            );
        }
    }

  

    void GenerateNextPlatform()
    {
        float width = Random.Range(
            minPlatformWidth,
            maxPlatformWidth
        );

      
        width = Mathf.Min(width, worldWidth);

        float maxGap = Mathf.Min(
            maxVerticalGap,
            jumpVelocity * jumpVelocity /
            (2f * gravity) * 0.75f
        );

        float minGap = Mathf.Min(
            minVerticalGap,
            maxGap
        );

        float verticalGap = Random.Range(
            minGap,
            maxGap
        );

        float horizontalReach =
            CalculateHorizontalReach(verticalGap);

        horizontalReach *= reachSafety;

        float halfWidth = width / 2f;

        float minWorldX =
            -worldWidth / 2f + halfWidth;

        float maxWorldX =
            worldWidth / 2f - halfWidth;

        float minX = Mathf.Max(
            previousPlatform.x - horizontalReach,
            minWorldX
        );

        float maxX = Mathf.Min(
            previousPlatform.x + horizontalReach,
            maxWorldX
        );

        float newX = Random.Range(minX, maxX);

        float newY =
            previousPlatform.y + verticalGap;

        previousPlatform = CreatePlatform(
            newX,
            newY,
            width
        );

        highestGeneratedY = newY;
    }



    
float CalculateHorizontalReach(float verticalGap)
{
    float discriminant =
        jumpVelocity * jumpVelocity -
        2f * gravity * verticalGap;

    if (discriminant <= 0f)
        return 0f;

    // Use the descending crossing time.
    float landingTime =
        (jumpVelocity + Mathf.Sqrt(discriminant))
        / gravity;

    return horizontalSpeed * landingTime;
}


 

    GameObject CreateRectangle(
        string objectName,
        Vector2 position,
        Vector2 size,
        bool addCollider
    )
    {
        GameObject obj = new GameObject(objectName);

        obj.transform.SetParent(transform);

        obj.transform.position = position;
        obj.transform.localScale = size;

        SpriteRenderer renderer =
            obj.AddComponent<SpriteRenderer>();

        renderer.sprite = runtimeSprite;
        renderer.color = Color.white;

        if (addCollider)
        {
            BoxCollider2D collider =
                obj.AddComponent<BoxCollider2D>();

            collider.size = Vector2.one;
        }

        return obj;
    }

  

    void CleanupOldPlatforms()
    {
        float minimumY =
            player.position.y - cleanupBelow;

        for (int i = spawnedPlatforms.Count - 1;
             i >= 0;
             i--)
        {
            GameObject platform = spawnedPlatforms[i];

            if (platform == null)
            {
                spawnedPlatforms.RemoveAt(i);
                continue;
            }

            if (platform.transform.position.y < minimumY)
            {
                Destroy(platform);
                spawnedPlatforms.RemoveAt(i);
            }
        }
    }
}
