using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Emits "Z" sprites from a point (e.g. the character's head). Each Z floats up,
/// sways, grows a little and fades out, giving a Z z z effect.
///
/// Setup:
///  1. Create an empty child of the player at the head/mouth position, add this script.
///  2. Assign your Z sprite(s).
///  3. On the player's AfkSleep component:
///       On Fall Asleep -> ZzzEmitter.StartEmitting
///       On Wake Up     -> ZzzEmitter.StopEmitting
///     (Leave AfkSleep's "Zzz Object" empty when using this.)
/// Z's that are already floating finish fading after you stop emitting.
/// </summary>
public class ZzzEmitter : MonoBehaviour
{
    [Header("Sprites")]
    [Tooltip("One or more Z sprites. A random one is picked each time.")]
    [SerializeField] private Sprite[] zSprites;

    [Header("Emission")]
    [SerializeField] private float spawnInterval = 0.9f;
    [SerializeField] private bool emitOnStart = false;
    [Tooltip("On: all Z's vanish instantly when StopEmitting is called (player wakes up). Off: they finish fading.")]
    [SerializeField] private bool vanishOnStop = true;
    [Tooltip("Random offset around the emitter position.")]
    [SerializeField] private Vector2 spawnJitter = new Vector2(0.05f, 0.05f);

    [Header("Motion")]
    [SerializeField] private float lifetime = 2f;
    [SerializeField] private Vector2 riseSpeedRange = new Vector2(0.5f, 0.8f);
    [Tooltip("Constant drift. Positive x drifts right, negative left (flip it if your character faces the other way).")]
    [SerializeField] private float driftX = 0.25f;
    [SerializeField] private float swayAmount = 0.1f;
    [SerializeField] private float swaySpeed = 3f;
    [SerializeField] private float maxTilt = 12f;

    [Header("Look")]
    [SerializeField] private float startScale = 0.6f;
    [SerializeField] private float endScale = 1.2f;
    [Tooltip("Alpha over the Z's life (0 = spawn, 1 = end).")]
    [SerializeField] private AnimationCurve alphaOverLife =
        new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.6f, 1f), new Keyframe(1f, 0f));
    [SerializeField] private Color tint = Color.white;
    [SerializeField] private string sortingLayerName = "Default";
    [SerializeField] private int sortingOrder = 20;

    private class Z
    {
        public Transform tf;
        public SpriteRenderer sr;
        public float age;
        public float rise;
        public float swayPhase;
        public float tilt;
        public Vector3 pos;
    }

    private readonly List<Z> active = new List<Z>();
    private readonly Stack<Z> pool = new Stack<Z>();
    private Transform root;
    private bool emitting;
    private float timer;

    // Unscaled so the effect still moves if the menu sets Time.timeScale = 0.
    private static float Dt => Time.unscaledDeltaTime;

    private void Awake()
    {
        if (zSprites == null || zSprites.Length == 0)
            Debug.LogWarning("ZzzEmitter: no Z Sprites assigned, nothing will spawn.", this);
        // Keep Z's in world space so they don't follow the player when it moves/flips.
        root = new GameObject("ZzzParticles").transform;
        emitting = emitOnStart;
    }

    private void OnDestroy()
    {
        if (root != null) Destroy(root.gameObject);
    }

    public void StartEmitting()
    {
        Debug.Log("ZzzEmitter: StartEmitting called", this);
        emitting = true;
        timer = spawnInterval; // spawn the first Z right away
    }

    public void StopEmitting()
    {
        emitting = false;
        if (vanishOnStop) ClearAll();
    }

    /// <summary>Instantly removes every floating Z.</summary>
    public void ClearAll()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            active[i].tf.gameObject.SetActive(false);
            pool.Push(active[i]);
        }
        active.Clear();
    }

    private void Update()
    {
        if (emitting && zSprites != null && zSprites.Length > 0)
        {
            timer += Dt;
            if (timer >= spawnInterval)
            {
                timer = 0f;
                Spawn();
            }
        }

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Z z = active[i];
            z.age += Dt;
            float t = z.age / lifetime;

            if (t >= 1f)
            {
                z.tf.gameObject.SetActive(false);
                pool.Push(z);
                active.RemoveAt(i);
                continue;
            }

            z.pos.y += z.rise * Dt;
            z.pos.x += driftX * Dt;
            float sway = Mathf.Sin(z.age * swaySpeed + z.swayPhase) * swayAmount;
            z.tf.position = new Vector3(z.pos.x + sway, z.pos.y, z.pos.z);
            z.tf.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);

            Color c = tint;
            c.a *= alphaOverLife.Evaluate(t);
            z.sr.color = c;
        }
    }

    private void Spawn()
    {
        Z z = pool.Count > 0 ? pool.Pop() : Create();
        z.sr.sprite = zSprites[Random.Range(0, zSprites.Length)];
        z.age = 0f;
        z.rise = Random.Range(riseSpeedRange.x, riseSpeedRange.y);
        z.swayPhase = Random.value * Mathf.PI * 2f;
        z.tilt = Random.Range(-maxTilt, maxTilt);

        Vector3 p = transform.position;
        p.x += Random.Range(-spawnJitter.x, spawnJitter.x);
        p.y += Random.Range(-spawnJitter.y, spawnJitter.y);
        z.pos = p;

        z.tf.position = p;
        z.tf.rotation = Quaternion.Euler(0f, 0f, z.tilt);
        z.tf.localScale = Vector3.one * startScale;
        Color c = tint; c.a = 0f;
        z.sr.color = c;
        z.tf.gameObject.SetActive(true);
        active.Add(z);
    }

    private Z Create()
    {
        var go = new GameObject("Z");
        go.transform.SetParent(root, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = sortingLayerName;
        sr.sortingOrder = sortingOrder;
        return new Z { tf = go.transform, sr = sr };
    }
}
