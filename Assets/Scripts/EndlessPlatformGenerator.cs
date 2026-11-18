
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

    [Header("Platform Settings")]
    public float minPlatformWidth = 1.5f;
    public float maxPlatformWidth = 3f;
    public float platformThickness = 0.2f;

    [Header("Player Physics")]
    public float jumpVelocity = 12f;
    public float gravity = 24.525f;
    public float horizontalSpeed = 6f;

    public float playerWidth = 0.6f;
    public float playerHeight = 1f;

    [Range(0.1f, 1f)]
    public float reachSafety = 0.7f;

    [Header("Vertical Spacing")]
    public float minVerticalGap = 1.4f;
    public float maxVerticalGap = 2f;

    [Header("Endless Generation")]
    public float spawnAbove = 20f;
    public float spawnBelow = 20f;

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

    private List<GameObject> spawnedPlatforms =
        new List<GameObject>();

    private PlatformData highestPlatform;
    private PlatformData lowestPlatform;

    private float highestGeneratedY;
    private float lowestGeneratedY;

    private GameObject leftWall;
    private GameObject rightWall;

    private Sprite runtimeSprite;

    void Start()
    {
        if (player == null)
        {
            Debug.LogError("Assign Player in Inspector!");
            enabled = false;
            return;
        }

        if (gravity <= 0 || jumpVelocity <= 0 ||
            horizontalSpeed <= 0 || worldWidth <= 0 ||
            maxPlatformWidth <= 0)
        {
            Debug.LogError("Invalid generator settings!");
            enabled = false;
            return;
        }

        CreateRuntimeSprite();

        CreateWalls();

        // Starting platform
        PlatformData startingPlatform = CreatePlatform(
            0f,
            startingY,
            startingWidth
        );

        highestPlatform = startingPlatform;
        lowestPlatform = startingPlatform;

        highestGeneratedY = startingY;
        lowestGeneratedY = startingY;

        // Generate initial world in both directions.
        GenerateAbove();
        GenerateBelow();
    }

    void Update()
    {
        if (player == null) return;

        UpdateWalls();

        GenerateAbove();

        GenerateBelow();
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
            false
        );

        rightWall = CreateRectangle(
            "Right Wall",
            Vector2.zero,
            new Vector2(wallThickness, wallHeight),
            false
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

        // Make the platform one-way.
        BoxCollider2D collider =
            platform.GetComponent<BoxCollider2D>();

        PlatformEffector2D effector =
            platform.AddComponent<PlatformEffector2D>();

        collider.usedByEffector = true;

        effector.useOneWay = true;
        effector.useSideFriction = false;
        effector.useSideBounce = false;
        effector.surfaceArc = 180f;

        PlatformData data = new PlatformData();

        data.gameObject = platform;
        data.x = x;
        data.y = y;
        data.width = width;

        spawnedPlatforms.Add(platform);

        return data;
    }

    

    void GenerateAbove()
    {
        float targetY = player.position.y + spawnAbove;

        int safetyCounter = 0;

        while (highestGeneratedY < targetY &&
               safetyCounter < 100)
        {
            GenerateNextAbove();
            safetyCounter++;
        }

        if (safetyCounter >= 100)
        {
            Debug.LogError("Upward generation limit reached!");
        }
    }

    void GenerateNextAbove()
    {
        float width = GetRandomWidth();

        float gap = GetRandomGap();

        float horizontalReach =
            CalculateUpwardReach(gap);

        float newX = GetValidX(
            highestPlatform,
            width,
            horizontalReach
        );

        float newY = highestPlatform.y + gap;

        highestPlatform = CreatePlatform(
            newX,
            newY,
            width
        );

        highestGeneratedY = newY;
    }



    void GenerateBelow()
    {
        float targetY = player.position.y - spawnBelow;

        int safetyCounter = 0;

        while (lowestGeneratedY > targetY &&
               safetyCounter < 100)
        {
            GenerateNextBelow();
            safetyCounter++;
        }

        if (safetyCounter >= 100)
        {
            Debug.LogError("Downward generation limit reached!");
        }
    }

    
    void GenerateNextBelow()
    {
        float width = GetRandomWidth();

        float gap = GetRandomGap();

        // Even when generating downward, the lower platform must be climbable back to the platform above it.

        float horizontalReach =
            CalculateUpwardReach(gap);

        float newX = GetValidX(
            lowestPlatform,
            width,
            horizontalReach
        );

        float newY = lowestPlatform.y - gap;

        lowestPlatform = CreatePlatform(
            newX,
            newY,
            width
        );

        lowestGeneratedY = newY;
    }


  

    float CalculateUpwardReach(float verticalGap)
    {
        float discriminant =
            jumpVelocity * jumpVelocity -
            2f * gravity * verticalGap;

        if (discriminant <= 0f)
            return 0f;

        float landingTime =
            (jumpVelocity + Mathf.Sqrt(discriminant))
            / gravity;

        return horizontalSpeed * landingTime * reachSafety;
    }

    float CalculateDownwardReach(float verticalGap)
    {
        // Assumes the player begins falling from rest.
        float fallingTime = Mathf.Sqrt(
            2f * verticalGap / gravity
        );

        return horizontalSpeed *
               fallingTime *
               reachSafety;
    }

   

    
    float GetValidX(
        PlatformData previous,
        float newWidth,
        float horizontalReach
    )
    {
        float halfWidth = newWidth / 2f;

        float minWorldX =
            -worldWidth / 2f + halfWidth;

        float maxWorldX =
            worldWidth / 2f - halfWidth;

        // Calculate a conservative landing allowance.
        float landingAllowance =
            halfWidth + playerWidth / 2f;

        float totalReach =
            horizontalReach + landingAllowance;

        float minX = Mathf.Max(
            previous.x - totalReach,
            minWorldX
        );

        float maxX = Mathf.Min(
            previous.x + totalReach,
            maxWorldX
        );

        if (minX > maxX)
            return Mathf.Clamp(
                previous.x,
                minWorldX,
                maxWorldX
            );

        return Random.Range(minX, maxX);
    }


    float GetRandomWidth()
    {
        return Random.Range(
            minPlatformWidth,
            maxPlatformWidth
        );
    }

    float GetRandomGap()
    {
        float theoreticalMaxHeight =
            jumpVelocity * jumpVelocity /
            (2f * gravity);

        float safeMaximum = Mathf.Min(
            maxVerticalGap,
            theoreticalMaxHeight * 0.75f
        );

        float safeMinimum = Mathf.Min(
            minVerticalGap,
            safeMaximum
        );

        return Random.Range(safeMinimum, safeMaximum);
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


     
    void OnDrawGizmos()
    {
        if (highestPlatform != null)
        {
            Gizmos.color = Color.green;

            Gizmos.DrawWireSphere(
                new Vector3(
                    highestPlatform.x,
                    highestPlatform.y,
                    0
                ),
                0.35f
            );
        }

        if (lowestPlatform != null)
        {
            Gizmos.color = Color.blue;

            Gizmos.DrawWireSphere(
                new Vector3(
                    lowestPlatform.x,
                    lowestPlatform.y,
                    0
                ),
                0.35f
            );
        }

        if (player != null)
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawWireCube(
                player.position,
                new Vector3(
                    playerWidth,
                    playerHeight,
                    0
                )
            );
        }
    }


}
