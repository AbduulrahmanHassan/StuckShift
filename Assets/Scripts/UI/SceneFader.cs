using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fades the screen to a colour, loads a scene, then fades back in.
///
/// Use it from anywhere:   SceneFader.FadeToScene("MainScene");
///
/// No setup needed: the first call creates a persistent full-screen overlay by itself.
/// If you want to tweak the look, add this component to an empty object in your menu scene
/// and change the settings. It then survives scene changes.
/// </summary>
public class SceneFader : MonoBehaviour
{
    [Header("Fade")]
    [SerializeField, Min(0f)] private float fadeOutTime = 0.6f;
    [SerializeField, Min(0f)] private float fadeInTime = 0.6f;
    [Tooltip("Colour of the screen during the fade.")]
    [SerializeField] private Color fadeColor = Color.black;
    [Tooltip("Shape of the fade. 0 = start, 1 = end.")]
    [SerializeField] private AnimationCurve curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Tooltip("Pause on the fully faded screen before and after loading (seconds).")]
    [SerializeField, Min(0f)] private float holdTime = 0.1f;
    [Tooltip("Fade in when the very first scene starts too.")]
    [SerializeField] private bool fadeInOnFirstScene = false;

    private static SceneFader instance;
    private CanvasGroup group;
    private bool busy;

    public static bool IsFading => instance != null && instance.busy;

    private static SceneFader Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("SceneFader");
                instance = go.AddComponent<SceneFader>();
            }
            return instance;
        }
    }

    /// <summary>Fade out, load the scene by name, fade in.</summary>
    public static void FadeToScene(string sceneName)
    {
        Instance.Begin(sceneName);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject); // keep the first one (it persists across scenes)
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        BuildOverlay();

        if (fadeInOnFirstScene)
        {
            group.alpha = 1f;
            StartCoroutine(FadeIn());
        }
    }

    private void BuildOverlay()
    {
        var canvasGo = new GameObject("FadeCanvas");
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue; // on top of everything

        group = canvasGo.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var imageGo = new GameObject("FadeImage");
        imageGo.transform.SetParent(canvasGo.transform, false);

        var image = imageGo.AddComponent<Image>();
        image.color = fadeColor;
        image.raycastTarget = true;

        RectTransform rt = image.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private void Begin(string sceneName)
    {
        if (busy)
            return; // ignore double clicks

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"SceneFader: scene '{sceneName}' is not in Build Settings or the name is wrong.", this);
            return;
        }

        StartCoroutine(Transition(sceneName));
    }

    private IEnumerator Transition(string sceneName)
    {
        busy = true;
        group.blocksRaycasts = true; // no clicking during the fade

        yield return Fade(group.alpha, 1f, fadeOutTime);
        yield return Wait(holdTime);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        while (!op.isDone)
            yield return null;

        yield return null; // let the new scene run its Start methods behind the black screen
        yield return Wait(holdTime);

        yield return FadeIn();
    }

    private IEnumerator FadeIn()
    {
        busy = true;
        yield return Fade(group.alpha, 0f, fadeInTime);
        group.blocksRaycasts = false;
        busy = false;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            group.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime; // works even if the game is paused
            float k = curve.Evaluate(Mathf.Clamp01(elapsed / duration));
            group.alpha = Mathf.Lerp(from, to, k);
            yield return null;
        }

        group.alpha = to;
    }

    private IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }
}
