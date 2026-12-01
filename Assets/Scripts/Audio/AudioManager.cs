using System;
using UnityEngine;


public static class AudioManager
{
    private const string MusicKey = "MusicVolume";
    private const string SfxKey = "SfxVolume";

    private static bool _loaded;
    private static float _music = 1f;
    private static float _sfx = 1f;

    public static event Action Changed;

    public static float Music
    {
        get { Load(); return _music; }
        set
        {
            Load();
            _music = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicKey, _music);
            Changed?.Invoke();
        }
    }

    public static float Sfx
    {
        get { Load(); return _sfx; }
        set
        {
            Load();
            _sfx = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxKey, _sfx);
            Changed?.Invoke();
        }
    }

    
    public static float MusicGain { get { Load(); return _music * _music; } }
    public static float SfxGain { get { Load(); return _sfx * _sfx; } }

    public static void Save()
    {
        PlayerPrefs.Save();
    }

    private static void Load()
    {
        if (_loaded) return;
        _music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
        _sfx = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 1f));
        _loaded = true;
    }

    // Keeps the editor honest when "Enter Play Mode" skips the domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _loaded = false;
        Changed = null;
    }
}