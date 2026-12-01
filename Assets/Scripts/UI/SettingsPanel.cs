using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Settings panel: Music volume, SFX volume and fullscreen. Values are saved.
/// The Back button is handled by MainMenu (Settings Back Button field).
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    [Header("Drag the control object (the one that has Sliding Area under it)")]
    [SerializeField] private Selectable musicControl;
    [SerializeField] private Selectable sfxControl;
    [SerializeField] private Toggle fullscreenToggle;

    private void Awake()
    {
        Hook(musicControl, v => AudioManager.Music = v);
        Hook(sfxControl, v => AudioManager.Sfx = v);

        if (fullscreenToggle != null)
            fullscreenToggle.onValueChanged.AddListener(on => Screen.fullScreen = on);
    }

    // Show the saved values every time the panel opens.
    private void OnEnable()
    {
        Show(musicControl, AudioManager.Music);
        Show(sfxControl, AudioManager.Sfx);

        if (fullscreenToggle != null)
            fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
    }

    private void OnDisable()
    {
        AudioManager.Save();
    }

    private static void Hook(Selectable control, UnityAction<float> onChanged)
    {
        if (control is Slider slider)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.onValueChanged.AddListener(onChanged);
        }
        else if (control is Scrollbar bar)
        {
            bar.numberOfSteps = 0;
            bar.size = 0.1f;
            bar.onValueChanged.AddListener(onChanged);
        }
        else if (control != null)
        {
            Debug.LogError("SettingsPanel: the control must be a Slider or a Scrollbar.", control);
        }
    }

    private static void Show(Selectable control, float value)
    {
        if (control is Slider slider) slider.SetValueWithoutNotify(value);
        else if (control is Scrollbar bar) bar.SetValueWithoutNotify(value);
    }
}