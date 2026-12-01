using UnityEngine;


[RequireComponent(typeof(AudioSource))]
[DefaultExecutionOrder(-100)]
public class MusicVolumeLink : MonoBehaviour
{
    private AudioSource _src;
    private float _baseVolume;

    private void Awake()
    {
        _src = GetComponent<AudioSource>();
        _baseVolume = _src.volume;
        _src.loop = true;
        Apply();
    }

    private void OnEnable()
    {
        AudioManager.Changed += Apply;
        if (_src != null) Apply();
    }

    private void OnDisable()
    {
        AudioManager.Changed -= Apply;
    }

    private void Apply()
    {
        _src.volume = _baseVolume * AudioManager.MusicGain;
    }
}