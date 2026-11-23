using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Nudges the camera a little toward the mouse position, with a hard limit and smoothing.
/// Put it on the Main Camera in the menu scene.
/// </summary>
public class CameraMouseParallax : MonoBehaviour
{
    [Header("Limits")]
    [Tooltip("Max camera offset in world units (x = left/right, y = up/down).")]
    [SerializeField] private Vector2 maxOffset = new Vector2(0.6f, 0.3f);

    [Header("Feel")]
    [Tooltip("Higher = snappier, lower = floatier.")]
    [SerializeField] private float smoothing = 6f;
    [Tooltip("Mouse inside this fraction of the screen centre gives zero movement.")]
    [SerializeField, Range(0f, 0.5f)] private float deadZone = 0.05f;
    [Tooltip("Move opposite to the mouse instead of toward it.")]
    [SerializeField] private bool invert = false;

    [Header("Pixel art")]
    [Tooltip("Snap to the pixel grid to avoid shimmering. Set to your Pixels Per Unit (32), or 0 to disable.")]
    [SerializeField] private float snapToPixelsPerUnit = 32f;

    private Vector3 basePos;
    private Vector2 current;

    private void Start()
    {
        basePos = transform.position;
    }

    private void Update()
    {
        // Mouse position as -1..1 from the screen centre.
        Vector2 m = GetMousePosition();
        Vector2 n = new Vector2(
            (m.x / Screen.width) * 2f - 1f,
            (m.y / Screen.height) * 2f - 1f);
        n = Vector2.ClampMagnitude(n, 1f);
        n.x = Mathf.Clamp(n.x, -1f, 1f);
        n.y = Mathf.Clamp(n.y, -1f, 1f);

        n.x = ApplyDeadZone(n.x);
        n.y = ApplyDeadZone(n.y);
        if (invert) n = -n;

        Vector2 target = new Vector2(n.x * maxOffset.x, n.y * maxOffset.y);

        // Frame-rate independent smoothing; unscaled so it works if timeScale is 0.
        float t = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
        current = Vector2.Lerp(current, target, t);

        Vector3 pos = basePos + new Vector3(current.x, current.y, 0f);
        if (snapToPixelsPerUnit > 0f)
        {
            pos.x = Mathf.Round(pos.x * snapToPixelsPerUnit) / snapToPixelsPerUnit;
            pos.y = Mathf.Round(pos.y * snapToPixelsPerUnit) / snapToPixelsPerUnit;
        }
        transform.position = pos;
    }

    private float ApplyDeadZone(float v)
    {
        float a = Mathf.Abs(v);
        if (a <= deadZone) return 0f;
        return Mathf.Sign(v) * (a - deadZone) / (1f - deadZone);
    }

    private static Vector2 GetMousePosition()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width / 2f, Screen.height / 2f);
#else
        return Input.mousePosition;
#endif
    }
}
