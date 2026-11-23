using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns 32x32 keyboard-key sprites that scroll downward at random speeds
/// behind the menu. No prefab needed: keys are pooled GameObjects created at runtime.
/// Put this on an empty GameObject in the menu scene.
/// </summary>
public class KeyRainSpawner : MonoBehaviour
{
    [Header("Sprites")]
    [Tooltip("Drag all your 32x32 key sprites here (A, B, Space, Shift, ...).")]
    [SerializeField] private Sprite[] keySprites;

    [Header("Spawning")]
    [SerializeField] private float spawnInterval = 0.2f;
    [SerializeField] private int maxKeys = 80;
    [Tooltip("Fill the screen with keys on Start so the menu doesn't begin empty.")]
    [SerializeField] private bool prewarm = true;

    [Header("Motion")]
    [SerializeField] private Vector2 fallSpeedRange = new Vector2(1f, 4f);   // world units / sec
    [SerializeField] private float maxSpinSpeed = 30f;                        // degrees / sec
    [SerializeField] private float maxStartTilt = 20f;                        // degrees
    [SerializeField] private float swayAmount = 0.15f;                        // horizontal wobble
    [SerializeField] private float swaySpeed = 1.5f;

    [Header("Look")]
    [SerializeField] private string sortingLayerName = "Default";
    [SerializeField] private int sortingOrder = -10;
    [Tooltip("Slower keys are drawn darker/smaller to fake depth.")]
    [SerializeField] private bool depthFake = true;
    [SerializeField] private Vector2 depthScaleRange = new Vector2(0.7f, 1.2f);
    [SerializeField] private Color nearColor = Color.white;
    [SerializeField] private Color farColor = new Color(0.45f, 0.45f, 0.55f, 1f);

    private class Key
    {
        public Transform tf;
        public SpriteRenderer sr;
        public float speed;
        public float spin;
        public float swayPhase;
        public float baseX;
    }

    private readonly List<Key> active = new List<Key>();
    private readonly Stack<Key> pool = new Stack<Key>();
    private Camera cam;
    private float timer;

    private void Start()
    {
        cam = Camera.main;

        if (keySprites == null || keySprites.Length == 0)
        {
            Debug.LogWarning("KeyRainSpawner: no key sprites assigned.", this);
            enabled = false;
            return;
        }

        if (prewarm)
        {
            GetBounds(out float left, out float right, out float bottom, out float top);
            int count = Mathf.Min(maxKeys / 2, 40);
            for (int i = 0; i < count; i++)
                Spawn(Random.Range(bottom, top));
        }
    }

    private void Update()
    {
        GetBounds(out float left, out float right, out float bottom, out float top);

        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            timer = 0f;
            if (active.Count < maxKeys)
                Spawn(top + 1f);
        }

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Key k = active[i];
            Vector3 p = k.tf.position;
            p.y -= k.speed * Time.deltaTime;
            p.x = k.baseX + Mathf.Sin(Time.time * swaySpeed + k.swayPhase) * swayAmount;
            k.tf.position = p;
            k.tf.Rotate(0f, 0f, k.spin * Time.deltaTime);

            if (p.y < bottom - 1f)
            {
                k.tf.gameObject.SetActive(false);
                pool.Push(k);
                active.RemoveAt(i);
            }
        }
    }

    private void Spawn(float y)
    {
        GetBounds(out float left, out float right, out _, out _);

        Key k = pool.Count > 0 ? pool.Pop() : CreateKey();
        k.sr.sprite = keySprites[Random.Range(0, keySprites.Length)];

        k.speed = Random.Range(fallSpeedRange.x, fallSpeedRange.y);
        k.spin = Random.Range(-maxSpinSpeed, maxSpinSpeed);
        k.swayPhase = Random.value * Mathf.PI * 2f;
        k.baseX = Random.Range(left, right);

        float t = Mathf.InverseLerp(fallSpeedRange.x, fallSpeedRange.y, k.speed); // 0 = far, 1 = near
        if (depthFake)
        {
            k.tf.localScale = Vector3.one * Mathf.Lerp(depthScaleRange.x, depthScaleRange.y, t);
            k.sr.color = Color.Lerp(farColor, nearColor, t);
            k.sr.sortingOrder = sortingOrder + Mathf.RoundToInt(t * 5f);
        }
        else
        {
            k.tf.localScale = Vector3.one;
            k.sr.color = Color.white;
            k.sr.sortingOrder = sortingOrder;
        }

        k.tf.position = new Vector3(k.baseX, y, 0f);
        k.tf.rotation = Quaternion.Euler(0f, 0f, Random.Range(-maxStartTilt, maxStartTilt));
        k.tf.gameObject.SetActive(true);
        active.Add(k);
    }

    private Key CreateKey()
    {
        var go = new GameObject("FallingKey");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = sortingLayerName;
        return new Key { tf = go.transform, sr = sr };
    }

    private void GetBounds(out float left, out float right, out float bottom, out float top)
    {
        if (cam == null) cam = Camera.main;
        float h = cam.orthographicSize;
        float w = h * cam.aspect;
        Vector3 c = cam.transform.position;
        left = c.x - w;
        right = c.x + w;
        bottom = c.y - h;
        top = c.y + h;
    }
}
