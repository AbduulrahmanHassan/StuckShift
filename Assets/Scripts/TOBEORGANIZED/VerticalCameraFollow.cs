
using UnityEngine;

public class VerticalCameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothSpeed = 5f;
    public float verticalOffset = 1f;

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 targetPosition = new Vector3(
            transform.position.x,
            target.position.y + verticalOffset,
            transform.position.z
        );

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            smoothSpeed * Time.deltaTime
        );
    }
}
