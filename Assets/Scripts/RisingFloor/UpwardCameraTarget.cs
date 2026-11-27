using UnityEngine;

public class UpwardCameraTarget : MonoBehaviour
{
    [SerializeField] private Transform player;

    [Header("HORIZONTAL RANGE")]
    [Tooltip("The camera follows the player on X, but never further left than this.")]
    [SerializeField] private float minX = -3f;

    [Tooltip("The camera follows the player on X, but never further right than this.")]
    [SerializeField] private float maxX = 3f;

    [Header("RISING FLOOR (optional)")]
    [Tooltip("The RisingFloor object. Its Y position is the floor's deadly top edge. " +
             "Leave empty to follow the player only.")]
    [SerializeField] private Transform risingFloor;

    [Tooltip("How far above the floor's edge the camera centre stays. " +
             "Close to the camera's Orthographic Size = the edge sits near the bottom of the screen.")]
    [SerializeField] private float risingFloorOffset = 4.4f;

    private float highestY;

    /// <summary>
    /// The lowest Y the rising floor may be at: risingFloorOffset below the camera centre.
    /// The floor reads this, so the floor and the camera always agree on the same distance
    /// (no pause where one waits for the other).
    /// </summary>
    public float LowestFloorY => highestY - risingFloorOffset;

    void Start()
    {
        highestY = transform.position.y;
    }

    void LateUpdate()
    {
        // Follow the player upward only.
        highestY = Mathf.Max(highestY, player.position.y);

        // The rising floor also pushes the camera up, so the screen keeps scrolling
        // even when the player stands still (the floor never leaves the bottom of the screen).
        if (risingFloor != null)
        {
            highestY = Mathf.Max(highestY, risingFloor.position.y + risingFloorOffset);
        }

        transform.position = new Vector3(
            Mathf.Clamp(player.position.x, minX, maxX),
            highestY,
            transform.position.z
        );
    }
}
