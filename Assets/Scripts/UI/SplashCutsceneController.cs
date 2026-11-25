using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using StuckShift.Shared;

namespace StuckShift.UI
{
    public sealed class SplashCutsceneController : MonoBehaviour
    {
        private const string CUTSCENE_SEEN_KEY = "StuckShift_CutsceneSeen";
        private const string DEFAULT_PROMPT = "Press Shift to stick";

        [Header("Root")]
        [SerializeField] private GameObject splashRoot;

        [Header("Prompt")]
        [SerializeField] private TextMeshProUGUI promptText;

        [Header("Options")]
        [SerializeField] private bool forceShowInTest;

        private bool isAwaitingInput;

        public bool HasSeenCutscene => PlayerPrefs.GetInt(CUTSCENE_SEEN_KEY, 0) == 1;

        private void Awake()
        {
            if (splashRoot == null)
            {
                splashRoot = gameObject;
            }
        }

        private void Start()
        {
            EvaluateCutscenePresentation();
        }

        private void Update()
        {
            if (!isAwaitingInput)
            {
                return;
            }

            CheckShiftInput();
        }

        public void ResetCutsceneFlag()
        {
            PlayerPrefs.DeleteKey(CUTSCENE_SEEN_KEY);
            PlayerPrefs.Save();
        }

        private void EvaluateCutscenePresentation()
        {
            if (HasSeenCutscene && !forceShowInTest)
            {
                DismissCutscene(false);
                return;
            }

            PresentCutscene();
        }

        private void PresentCutscene()
        {
            isAwaitingInput = true;
            if (splashRoot != null)
            {
                splashRoot.SetActive(true);
            }

            if (promptText != null)
            {
                promptText.text = DEFAULT_PROMPT;
            }
        }

        private void CheckShiftInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            bool shiftPressed = keyboard.leftShiftKey.wasPressedThisFrame ||
                               keyboard.rightShiftKey.wasPressedThisFrame;

            if (shiftPressed)
            {
                DismissCutscene(true);
            }
        }

        private void DismissCutscene(bool markAsSeen)
        {
            isAwaitingInput = false;

            if (markAsSeen)
            {
                PlayerPrefs.SetInt(CUTSCENE_SEEN_KEY, 1);
                PlayerPrefs.Save();
            }

            if (splashRoot != null)
            {
                splashRoot.SetActive(false);
            }

            GameEvents.RaiseRunStarted();
        }
    }
}
