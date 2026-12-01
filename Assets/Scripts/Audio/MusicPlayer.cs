using UnityEngine;
using StuckShift.Shared;

[RequireComponent(typeof(AudioSource))]
public class MusicPlayer : MonoBehaviour
{
    [SerializeField] private AudioClip loop;
    [SerializeField, Range(0f, 1f)] private float normalVolume = 0.4f;
    [SerializeField, Range(0f, 1f)] private float duckedVolume = 0.18f;
    [SerializeField, Range(0f, 1f)] private float deathVolume = 0.12f;
    [SerializeField, Min(0.05f)] private float fadeSeconds = 0.6f;

    private AudioSource _src;
    private float _target;
    private float _level;

    private void Awake()
    {
        _src = GetComponent<AudioSource>();
        _src.clip = loop;
        _src.loop = true;
        _src.playOnAwake = false;
        _src.spatialBlend = 0f;
        _target = normalVolume;
    }

    private void OnEnable()
    {
        GameEvents.RunStarted += OnRunStarted;
        GameEvents.GambleStarted += Duck;
        GameEvents.GambleAccepted += OnGambleAccepted;
        GameEvents.GambleIgnored += Restore;
        GameEvents.LoosenStarted += Duck;
        GameEvents.LoosenEnded += Restore;
        GameEvents.PlayerDied += OnDied;
    }

    private void OnDisable()
    {
        GameEvents.RunStarted -= OnRunStarted;
        GameEvents.GambleStarted -= Duck;
        GameEvents.GambleAccepted -= OnGambleAccepted;
        GameEvents.GambleIgnored -= Restore;
        GameEvents.LoosenStarted -= Duck;
        GameEvents.LoosenEnded -= Restore;
        GameEvents.PlayerDied -= OnDied;
    }

    private void Start()
    {
        if (loop != null) _src.Play();
    }

    private void Update()
    {
        // Unscaled time, so it still fades if a pause sets timeScale to 0.
        float step = Time.unscaledDeltaTime / fadeSeconds * Mathf.Max(0.01f, normalVolume);
        _level = Mathf.MoveTowards(_level, _target, step);
        _src.volume = _level * AudioManager.MusicGain;
    }

    private void OnRunStarted() { if (!_src.isPlaying && loop != null) _src.Play(); _target = normalVolume; }
    private void Duck() { _target = duckedVolume; }
    private void Restore() { _target = normalVolume; }
    private void OnGambleAccepted(int newMultiplier) { _target = normalVolume; }
    private void OnDied(int floor, int multiplier, int finalScore) { _target = deathVolume; }
}