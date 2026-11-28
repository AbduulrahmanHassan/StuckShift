using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pixel-art friendly steam / smoke for a coffee cup. Wisps spawn at this object's position,
/// rise, sway, grow slightly and fade out. Wisps live in world space, so they trail behind
/// if the cup moves.
///
/// Setup: make an empty child of the cup at the rim, add this script, drag in 2-4 small
/// wisp sprites (soft grey/white blobs, Point filter), and leave Play On Start ticked.
/// </summary>
public class SteamEmitter : MonoBehaviour
{
    [Header("Sprites")]
    [Tooltip("Small wisp sprites. One is picked at random for each puff.")]
    [SerializeField] private Sprite[] wispSprites;

    [Header("Emission")]
    [SerializeField] private bool playOnStart = true;
    [Tooltip("Seconds between puffs (random between the two values).")]
    [SerializeField] private Vector2 spawnIntervalRange = new Vector2(0.25f, 0.6f);
    [Tooltip("Puffs appear randomly inside this box around the emitter (world units).")]
    [SerializeField] private Vector2 spawnArea = new Vector2(0.15f, 0.02f);
    [SerializeField, Min(1)] private int maxWisps = 20;

    [Header("Motion")]
    [SerializeField] private Vector2 lifetimeRange = new Vector2(1.6f, 2.6f);
    [SerializeField] private Vector2 riseSpeedRange = new Vector2(0.35f, 0.6f);
    [Tooltip("Sideways wobble amount (world units) and speed.")]
    [SerializeField] private float swayAmount = 0.08f;
    [SerializeField] private float swaySpeed = 2.5f;
    [Tooltip("Constant drift, e.g. (0.05, 0) for a slight breeze to the right.")]
    [SerializeField] private Vector2 wind = Vector2.zero;
    [SerializeField] private bool useUnscaledTime = false;

    [Header("Look")]
    [SerializeField] private float startScale = 0.6f;
    [SerializeField] private float endScale = 1.3f;
    [Tooltip("Alpha over a puff's life (0 = spawn, 1 = end).")]
    [SerializeField] private AnimationCurve alphaOverLife =
        new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(0.6f, 0.6f), new Keyframe(1f, 0f));
    [SerializeField] private Color tint = new Color(1f, 1f, 1f, 0.75f);
    [Tooltip("Randomly mirror puffs so they don't all look the same.")]
    [SerializeField] private bool randomFlip = true;
    [SerializeField] private string sortingLayerName = "Default";
    [SerializeField] private int sortingOrder = 10;
    [Tooltip("Snap to the pixel grid so the steam stays crisp. 0 = off.")]
    [SerializeField] private float snapToPixelsPerUnit = 32f;

    private class Wisp
    {
        public Transform tf;
        public SpriteRenderer sr;
        public Vector2 pos;     // base position (before sway)
        public float age;
        public float life;
        public float rise;
        public float phase;
    }

    private readonly List<Wisp> active = new List<Wisp>();
    private readonly Stack<Wisp> pool = new Stack<Wisp>();
    private Transform root;
    private bool emitting;
    private float timer;
    private float nextInterval;

    private float Dt => useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

    private void Awake()
    {
        root = new GameObject("SteamWisps").transform;
        emitting = playOnStart;
        nextInterval = Random.Range(spawnIntervalRange.x, spawnIntervalRange.y);

        if (wispSprites == null || wispSprites.Length == 0)
            Debug.LogWarning("SteamEmitter: no Wisp Sprites assigned, nothing will spawn.", this);
    }

    private void OnDestroy()
    {
        if (root != null) Destroy(root.gameObject);
    }

    public void Play() => emitting = true;

    /// <summary>Stops new puffs. Puffs already in the air finish fading.</summary>
    public void Stop() => emitting = false;

    private void Update()
    {
        float dt = Dt;

        if (emitting && wispSprites != null && wispSprites.Length > 0 && active.Count < maxWisps)
        {
            timer += dt;
            if (timer >= nextInterval)
            {
                timer = 0f;
                nextInterval = Random.Range(spawnIntervalRange.x, spawnIntervalRange.y);
                Spawn();
            }
        }

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Wisp w = active[i];
            w.age += dt;
            float t = w.age / w.life;

            if (t >= 1f)
            {
                w.tf.gameObject.SetActive(false);
                pool.Push(w);
                active.RemoveAt(i);
                continue;
            }

            w.pos.y += w.rise * dt;
            w.pos += wind * dt;

            // Sway grows a little as the steam rises.
            float sway = Mathf.Sin(w.age * swaySpeed + w.phase) * swayAmount * Mathf.Lerp(0.4f, 1f, t);
            Vector2 p = new Vector2(w.pos.x + sway, w.pos.y);

            if (snapToPixelsPerUnit > 0f)
            {
                p.x = Mathf.Round(p.x * snapToPixelsPerUnit) / snapToPixelsPerUnit;
                p.y = Mathf.Round(p.y * snapToPixelsPerUnit) / snapToPixelsPerUnit;
            }

            w.tf.position = new Vector3(p.x, p.y, transform.position.z);
            w.tf.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);

            Color c = tint;
            c.a *= alphaOverLife.Evaluate(t);
            w.sr.color = c;
        }
    }

    private void Spawn()
    {
        Wisp w = pool.Count > 0 ? pool.Pop() : Create();

        w.sr.sprite = wispSprites[Random.Range(0, wispSprites.Length)];
        w.sr.flipX = randomFlip && Random.value < 0.5f;
        w.age = 0f;
        w.life = Random.Range(lifetimeRange.x, lifetimeRange.y);
        w.rise = Random.Range(riseSpeedRange.x, riseSpeedRange.y);
        w.phase = Random.value * Mathf.PI * 2f;

        Vector2 origin = transform.position;
        w.pos = new Vector2(
            origin.x + Random.Range(-spawnArea.x, spawnArea.x) * 0.5f,
            origin.y + Random.Range(-spawnArea.y, spawnArea.y) * 0.5f);

        w.tf.position = new Vector3(w.pos.x, w.pos.y, transform.position.z);
        w.tf.localScale = Vector3.one * startScale;
        Color c = tint; c.a = 0f;
        w.sr.color = c;
        w.tf.gameObject.SetActive(true);
        active.Add(w);
    }

    private Wisp Create()
    {
        var go = new GameObject("Wisp");
        go.transform.SetParent(root, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = sortingLayerName;
        sr.sortingOrder = sortingOrder;
        return new Wisp { tf = go.transform, sr = sr };
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.white;
        Gizmos.DrawWireCube(transform.position, new Vector3(spawnArea.x, Mathf.Max(spawnArea.y, 0.02f), 0.01f));
    }
}
