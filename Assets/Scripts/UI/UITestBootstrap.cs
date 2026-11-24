using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using TMPro;
using StuckShift.Shared;

namespace StuckShift.UI
{
    public sealed class UITestBootstrap : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private UISettings settings;

        [Header("Components to Wire")]
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private HUDController hudController;
        [SerializeField] private ZoneLabelController zoneLabelController;
        [SerializeField] private GambleCountdownController gambleController;
        [SerializeField] private DeathCardController deathCardController;
        [SerializeField] private SplashCutsceneController splashController;
        [SerializeField] private ComboBarkManager comboBarkManager;
        [SerializeField] private CameraShake cameraShake;
        [SerializeField] private SFXManager sfxManager;

        [Header("Simulation State")]
        [SerializeField] private int simulatedFloor = 0;
        [SerializeField] private int simulatedMultiplier = 1;
        [SerializeField] private string activeZone = "Clean";

        private Canvas mainCanvas;

        private void Awake()
        {
            EnsureEventSystem();
            EnsureManagers();
            EnsureUIHierarchy();
        }

        private void Start()
        {
            PrintInstructions();
        }

        private void Update()
        {
            HandleSimulationHotkeys();
        }

        private void OnGUI()
        {
            DrawDebugOverlay();
        }

        private void EnsureEventSystem()
        {
            EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                eventSystem = esObj.AddComponent<EventSystem>();
                esObj.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void EnsureManagers()
        {
            if (scoreManager == null)
            {
                scoreManager = FindFirstObjectByType<ScoreManager>();
                if (scoreManager == null)
                {
                    GameObject go = new GameObject("ScoreManager");
                    scoreManager = go.AddComponent<ScoreManager>();
                }
            }

            if (cameraShake == null)
            {
                cameraShake = FindFirstObjectByType<CameraShake>();
                if (cameraShake == null && Camera.main != null)
                {
                    cameraShake = Camera.main.gameObject.AddComponent<CameraShake>();
                }
            }

            if (sfxManager == null)
            {
                sfxManager = FindFirstObjectByType<SFXManager>();
                if (sfxManager == null)
                {
                    GameObject go = new GameObject("SFXManager");
                    sfxManager = go.AddComponent<SFXManager>();
                }
            }
        }

        private void EnsureUIHierarchy()
        {
            mainCanvas = FindFirstObjectByType<Canvas>();
            if (mainCanvas == null)
            {
                GameObject canvasObj = new GameObject("UI_Canvas");
                mainCanvas = canvasObj.AddComponent<Canvas>();
                mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                mainCanvas.sortingOrder = 100;

                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;

                canvasObj.AddComponent<GraphicRaycaster>();
            }

            Transform root = mainCanvas.transform;

            EnsureHUD(root);
            EnsureZoneLabel(root);
            EnsureGambleCountdown(root);
            EnsureDeathCard(root);
            EnsureSplashCutscene(root);
            EnsureComboBark(root);
        }

        private void EnsureHUD(Transform root)
        {
            if (hudController != null)
            {
                return;
            }

            hudController = FindFirstObjectByType<HUDController>();
            if (hudController != null)
            {
                return;
            }

            GameObject hudObj = new GameObject("HUD_Panel");
            hudObj.transform.SetParent(root, false);

            RectTransform rt = hudObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 100f);

            TextMeshProUGUI floorTMP = CreateText(hudObj.transform, "FloorText", "Floor: 0", 28, new Vector2(0f, 0.5f), new Vector2(150f, 0f), TextAlignmentOptions.Left);
            TextMeshProUGUI multTMP = CreateText(hudObj.transform, "MultiplierText", "x1", 32, new Vector2(0.5f, 0.5f), Vector2.zero, TextAlignmentOptions.Center);
            TextMeshProUGUI prodTMP = CreateText(hudObj.transform, "ProductText", "0", 36, new Vector2(1f, 0.5f), new Vector2(-150f, 0f), TextAlignmentOptions.Right);

            hudController = hudObj.AddComponent<HUDController>();
            SetPrivateField(hudController, "floorText", floorTMP);
            SetPrivateField(hudController, "multiplierText", multTMP);
            SetPrivateField(hudController, "productText", prodTMP);
        }

        private void EnsureZoneLabel(Transform root)
        {
            if (zoneLabelController != null)
            {
                return;
            }

            zoneLabelController = FindFirstObjectByType<ZoneLabelController>();
            if (zoneLabelController != null)
            {
                return;
            }

            GameObject zoneObj = new GameObject("ZoneLabel_Popup");
            zoneObj.transform.SetParent(root, false);

            RectTransform rt = zoneObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.6f);
            rt.anchorMax = new Vector2(0.5f, 0.6f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(600f, 120f);

            CanvasGroup cg = zoneObj.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            TextMeshProUGUI labelTMP = CreateText(zoneObj.transform, "LabelText", "", 52, new Vector2(0.5f, 0.5f), Vector2.zero, TextAlignmentOptions.Center);
            labelTMP.fontStyle = FontStyles.Bold;
            labelTMP.color = new Color(1f, 0.85f, 0.4f);

            zoneLabelController = zoneObj.AddComponent<ZoneLabelController>();
            SetPrivateField(zoneLabelController, "labelText", labelTMP);
            SetPrivateField(zoneLabelController, "canvasGroup", cg);
            SetPrivateField(zoneLabelController, "settings", settings);
        }

        private void EnsureGambleCountdown(Transform root)
        {
            if (gambleController != null)
            {
                return;
            }

            gambleController = FindFirstObjectByType<GambleCountdownController>();
            if (gambleController != null)
            {
                return;
            }

            GameObject gambleObj = new GameObject("GambleCountdown_Panel");
            gambleObj.transform.SetParent(root, false);

            RectTransform rt = gambleObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -80f);
            rt.sizeDelta = new Vector2(400f, 90f);

            GameObject contentRoot = new GameObject("ContentRoot");
            contentRoot.transform.SetParent(gambleObj.transform, false);
            RectTransform contentRt = contentRoot.AddComponent<RectTransform>();
            contentRt.anchorMin = Vector2.zero;
            contentRt.anchorMax = Vector2.one;
            contentRt.sizeDelta = Vector2.zero;

            GameObject barBg = new GameObject("BarBg");
            barBg.transform.SetParent(contentRoot.transform, false);
            RectTransform barBgRt = barBg.AddComponent<RectTransform>();
            barBgRt.anchorMin = new Vector2(0.1f, 0.6f);
            barBgRt.anchorMax = new Vector2(0.9f, 0.85f);
            barBgRt.sizeDelta = Vector2.zero;
            Image bgImg = barBg.AddComponent<Image>();
            bgImg.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);

            GameObject barFill = new GameObject("BarFill");
            barFill.transform.SetParent(barBg.transform, false);
            RectTransform fillRt = barFill.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.sizeDelta = Vector2.zero;
            Image fillImg = barFill.AddComponent<Image>();
            fillImg.color = Color.yellow;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 1f;

            TextMeshProUGUI countTMP = CreateText(contentRoot.transform, "CountdownText", "1.5", 22, new Vector2(0.5f, 0.72f), Vector2.zero, TextAlignmentOptions.Center);
            TextMeshProUGUI promptTMP = CreateText(contentRoot.transform, "PromptText", "SHIFT to gamble", 20, new Vector2(0.5f, 0.3f), Vector2.zero, TextAlignmentOptions.Center);
            TextMeshProUGUI resultTMP = CreateText(contentRoot.transform, "ResultText", "", 24, new Vector2(0.5f, 0.3f), Vector2.zero, TextAlignmentOptions.Center);

            gambleController = gambleObj.AddComponent<GambleCountdownController>();
            SetPrivateField(gambleController, "countdownRoot", contentRoot);
            SetPrivateField(gambleController, "countdownBar", fillImg);
            SetPrivateField(gambleController, "countdownText", countTMP);
            SetPrivateField(gambleController, "promptText", promptTMP);
            SetPrivateField(gambleController, "resultText", resultTMP);
            SetPrivateField(gambleController, "settings", settings);

            contentRoot.SetActive(false);
        }

        private void EnsureDeathCard(Transform root)
        {
            if (deathCardController != null)
            {
                return;
            }

            deathCardController = FindFirstObjectByType<DeathCardController>();
            if (deathCardController != null)
            {
                return;
            }

            GameObject cardObj = new GameObject("DeathCard_Panel");
            cardObj.transform.SetParent(root, false);

            RectTransform rt = cardObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            GameObject contentRoot = new GameObject("ContentRoot");
            contentRoot.transform.SetParent(cardObj.transform, false);
            RectTransform contentRt = contentRoot.AddComponent<RectTransform>();
            contentRt.anchorMin = Vector2.zero;
            contentRt.anchorMax = Vector2.one;
            contentRt.sizeDelta = Vector2.zero;

            Image darkBg = contentRoot.AddComponent<Image>();
            darkBg.color = new Color(0f, 0f, 0f, 0.85f);

            CanvasGroup cg = contentRoot.AddComponent<CanvasGroup>();

            TextMeshProUGUI titleTMP = CreateText(contentRoot.transform, "Title", "STICKY SITUATION", 48, new Vector2(0.5f, 0.75f), Vector2.zero, TextAlignmentOptions.Center);
            titleTMP.color = Color.red;

            TextMeshProUGUI floorTMP = CreateText(contentRoot.transform, "Floors", "Floors: 0", 28, new Vector2(0.5f, 0.62f), Vector2.zero, TextAlignmentOptions.Center);
            TextMeshProUGUI multTMP = CreateText(contentRoot.transform, "Multiplier", "Multiplier: x1", 28, new Vector2(0.5f, 0.54f), Vector2.zero, TextAlignmentOptions.Center);
            TextMeshProUGUI scoreTMP = CreateText(contentRoot.transform, "FinalScore", "Final Score: 0", 34, new Vector2(0.5f, 0.44f), Vector2.zero, TextAlignmentOptions.Center);
            scoreTMP.color = Color.yellow;

            TextMeshProUGUI bestScoreTMP = CreateText(contentRoot.transform, "BestScore", "Best Score: 0", 24, new Vector2(0.5f, 0.35f), Vector2.zero, TextAlignmentOptions.Center);
            TextMeshProUGUI bestFloorTMP = CreateText(contentRoot.transform, "BestFloor", "Best Floor: 0", 24, new Vector2(0.5f, 0.28f), Vector2.zero, TextAlignmentOptions.Center);

            TextMeshProUGUI promptTMP = CreateText(contentRoot.transform, "Prompt", "Press Shift to stick again", 26, new Vector2(0.5f, 0.16f), Vector2.zero, TextAlignmentOptions.Center);
            promptTMP.color = Color.cyan;

            deathCardController = cardObj.AddComponent<DeathCardController>();
            SetPrivateField(deathCardController, "cardRoot", contentRoot);
            SetPrivateField(deathCardController, "canvasGroup", cg);
            SetPrivateField(deathCardController, "floorResultText", floorTMP);
            SetPrivateField(deathCardController, "multiplierResultText", multTMP);
            SetPrivateField(deathCardController, "scoreResultText", scoreTMP);
            SetPrivateField(deathCardController, "bestScoreResultText", bestScoreTMP);
            SetPrivateField(deathCardController, "bestFloorResultText", bestFloorTMP);
            SetPrivateField(deathCardController, "restartPromptText", promptTMP);
            SetPrivateField(deathCardController, "settings", settings);

            contentRoot.SetActive(false);
            cardObj.SetActive(true);
        }

        private void EnsureSplashCutscene(Transform root)
        {
            if (splashController != null)
            {
                return;
            }

            splashController = FindFirstObjectByType<SplashCutsceneController>();
            if (splashController != null)
            {
                return;
            }

            GameObject splashObj = new GameObject("SplashCutscene_Panel");
            splashObj.transform.SetParent(root, false);

            RectTransform rt = splashObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            Image bg = splashObj.AddComponent<Image>();
            bg.color = new Color(0.1f, 0.08f, 0.12f, 1f);

            TextMeshProUGUI title = CreateText(splashObj.transform, "Title", "STUCK SHIFT", 64, new Vector2(0.5f, 0.6f), Vector2.zero, TextAlignmentOptions.Center);
            title.color = Color.white;
            title.fontStyle = FontStyles.Bold;

            TextMeshProUGUI subtitle = CreateText(splashObj.transform, "Subtitle", "A soda spill jams your shift key. Climb or drown.", 26, new Vector2(0.5f, 0.48f), Vector2.zero, TextAlignmentOptions.Center);
            subtitle.color = new Color(0.8f, 0.8f, 0.8f);

            TextMeshProUGUI prompt = CreateText(splashObj.transform, "Prompt", "Press Shift to stick", 30, new Vector2(0.5f, 0.25f), Vector2.zero, TextAlignmentOptions.Center);
            prompt.color = Color.yellow;

            splashController = splashObj.AddComponent<SplashCutsceneController>();
            SetPrivateField(splashController, "splashRoot", splashObj);
            SetPrivateField(splashController, "promptText", prompt);
        }

        private void EnsureComboBark(Transform root)
        {
            if (comboBarkManager != null)
            {
                return;
            }

            comboBarkManager = FindFirstObjectByType<ComboBarkManager>();
            if (comboBarkManager != null)
            {
                return;
            }

            GameObject barkObj = new GameObject("ComboBark_Manager");
            barkObj.transform.SetParent(root, false);

            comboBarkManager = barkObj.AddComponent<ComboBarkManager>();
            SetPrivateField(comboBarkManager, "settings", settings);
        }

        private TextMeshProUGUI CreateText(Transform parent, string name, string initialText, float fontSize, Vector2 anchor, Vector2 offset, TextAlignmentOptions alignment)
        {
            GameObject textObj = new GameObject(name);
            textObj.transform.SetParent(parent, false);

            RectTransform rt = textObj.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset;
            rt.sizeDelta = new Vector2(500f, 60f);

            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = initialText;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = Color.white;

            return tmp;
        }

        private void SetPrivateField(object target, string fieldName, object value)
        {
            if (target == null) return;
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }

        private void HandleSimulationHotkeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
            {
                simulatedFloor++;
                GameEvents.RaiseFloorChanged(simulatedFloor);
            }

            if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
            {
                simulatedFloor += 10;
                GameEvents.RaiseFloorChanged(simulatedFloor);
            }

            if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
            {
                string[] zones = { "Soda", "Coffee", "Dust", "Hair", "Crumbs" };
                activeZone = zones[Random.Range(0, zones.Length)];
                GameEvents.RaiseZoneChanged(activeZone);
            }

            if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame)
            {
                GameEvents.RaiseGambleStarted();
            }

            if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame)
            {
                simulatedMultiplier *= 2;
                GameEvents.RaiseGambleAccepted(simulatedMultiplier);
            }

            if (keyboard.digit6Key.wasPressedThisFrame || keyboard.numpad6Key.wasPressedThisFrame)
            {
                GameEvents.RaiseGambleIgnored();
            }

            if (keyboard.digit7Key.wasPressedThisFrame || keyboard.numpad7Key.wasPressedThisFrame)
            {
                int skipped = Random.Range(2, 7);
                string word = PlayerGameplayEvents.BarkWordForSkip(skipped);
                Vector3 mockPlayerPosition = Camera.main != null ? Camera.main.transform.position + Vector3.forward * 10f : Vector3.zero;
                PlayerGameplayEvents.RaiseComboBark(skipped, mockPlayerPosition, word);
            }

            if (keyboard.digit8Key.wasPressedThisFrame || keyboard.numpad8Key.wasPressedThisFrame)
            {
                GameEvents.RaiseLoosenStarted();
            }

            if (keyboard.digit9Key.wasPressedThisFrame || keyboard.numpad9Key.wasPressedThisFrame)
            {
                int finalScore = simulatedFloor * simulatedMultiplier;
                GameEvents.RaisePlayerDied(simulatedFloor, simulatedMultiplier, finalScore);
            }

            if (keyboard.digit0Key.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame)
            {
                simulatedFloor = 0;
                simulatedMultiplier = 1;
                activeZone = "Clean";
                GameEvents.RaiseRunStarted();
            }

            // [C] Clear / Reset Saved Scores
            if (keyboard.cKey.wasPressedThisFrame)
            {
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.ResetAllScores();
                }
            }
        }

        private void DrawDebugOverlay()
        {
            float panelWidth = 480f;
            float panelHeight = 330f;
            float margin = 15f;
            Rect panelRect = new Rect(margin, Screen.height - panelHeight - margin, panelWidth, panelHeight);

            GUI.Box(panelRect, GUIContent.none);
            GUILayout.BeginArea(panelRect, GUI.skin.box);

            GUILayout.Label("<b><size=13>[Dev 6] UI Test Simulation Controller</size></b>");
            int bestScore = ScoreManager.Instance != null ? ScoreManager.Instance.BestScore : 0;
            int bestFloor = ScoreManager.Instance != null ? ScoreManager.Instance.BestFloor : 0;
            GUILayout.Label($"<b>Run:</b> Floor {simulatedFloor} | Mult x{simulatedMultiplier} | Score {simulatedFloor * simulatedMultiplier} | Zone: {activeZone}");
            GUILayout.Label($"<b>Saved Best:</b> Score {bestScore} | Floor {bestFloor}");
            GUILayout.Space(3);

            // Row 1 buttons
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1 Floor (1)"))
            {
                simulatedFloor++;
                GameEvents.RaiseFloorChanged(simulatedFloor);
            }
            if (GUILayout.Button("+10 Floors (2)"))
            {
                simulatedFloor += 10;
                GameEvents.RaiseFloorChanged(simulatedFloor);
            }
            if (GUILayout.Button("Random Zone (3)"))
            {
                string[] zones = { "Soda", "Coffee", "Dust", "Hair", "Crumbs" };
                activeZone = zones[Random.Range(0, zones.Length)];
                GameEvents.RaiseZoneChanged(activeZone);
            }
            GUILayout.EndHorizontal();

            // Row 2 buttons
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Gamble (4)"))
            {
                GameEvents.RaiseGambleStarted();
            }
            if (GUILayout.Button("Accept x2 (5)"))
            {
                simulatedMultiplier *= 2;
                GameEvents.RaiseGambleAccepted(simulatedMultiplier);
            }
            if (GUILayout.Button("Ignore Gamble (6)"))
            {
                GameEvents.RaiseGambleIgnored();
            }
            GUILayout.EndHorizontal();

            // Row 3 buttons
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Combo Bark (7)"))
            {
                int skipped = Random.Range(2, 7);
                string word = PlayerGameplayEvents.BarkWordForSkip(skipped);
                Vector3 mockPos = Camera.main != null ? Camera.main.transform.position + Vector3.forward * 10f : Vector3.zero;
                PlayerGameplayEvents.RaiseComboBark(skipped, mockPos, word);
            }
            if (GUILayout.Button("Loosen Beat (8)"))
            {
                GameEvents.RaiseLoosenStarted();
            }
            if (GUILayout.Button("Simulate Death (9)"))
            {
                int finalScore = simulatedFloor * simulatedMultiplier;
                GameEvents.RaisePlayerDied(simulatedFloor, simulatedMultiplier, finalScore);
            }
            GUILayout.EndHorizontal();

            // Row 4 buttons
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset Run (0)"))
            {
                simulatedFloor = 0;
                simulatedMultiplier = 1;
                activeZone = "Clean";
                GameEvents.RaiseRunStarted();
            }
            if (GUILayout.Button("Reset Best Scores (C)"))
            {
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.ResetAllScores();
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(5);
            GUILayout.Label("<b>Keyboard Controls Overlay:</b>");
            GUILayout.Label("  [1] +1 Floor        [2] +10 Floors       [3] Random Zone");
            GUILayout.Label("  [4] Gamble Start    [5] Gamble Accept    [6] Gamble Ignore");
            GUILayout.Label("  [7] Combo Bark      [8] Loosen Beat      [9] Simulate Death");
            GUILayout.Label("  [0] Reset Run       [Shift] Restart      [C] Reset All Scores");

            GUILayout.EndArea();
        }

        private void PrintInstructions()
        {
            Debug.Log("[UITestBootstrap] Ready for testing!\n" +
                      "Hotkeys:\n" +
                      "  1: +1 Floor\n" +
                      "  2: +10 Floors\n" +
                      "  3: Random Zone Change (Soda/Coffee/Dust/Hair/Crumbs)\n" +
                      "  4: Start Gamble Countdown (1.5s)\n" +
                      "  5: Accept Gamble (x2)\n" +
                      "  6: Ignore Gamble\n" +
                      "  7: Trigger Combo Bark\n" +
                      "  8: Loosen Beat\n" +
                      "  9: Simulate Death\n" +
                      "  0: New Run Started\n" +
                      "  Shift: Restart from Death Card or Dismiss Splash");
        }
    }
}
