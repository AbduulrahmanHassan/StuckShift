using UnityEngine;
using StuckShift.Data;
using StuckShift.Shared;

namespace StuckShift.Player
{
    /// <summary>
    /// Drop on an empty GameObject in a test scene.
    /// Builds greybox key + platforms so Dev 2 can playtest without Dev 1/3.
    /// </summary>
    public sealed class PlayerMovementTestBootstrap : MonoBehaviour
    {
        [SerializeField] MovementSettings settings;
        [SerializeField] bool createRuntimeSettingsIfMissing = true;
        [SerializeField] int platformRows = 20;
        [SerializeField] bool enableZoneModifierHotkeys = true;
        [SerializeField] float rowHeight = 1.75f;

        PlayerMotor _motor;
        Camera _cam;
        float _camStartY;

        void Start()
        {
            if (settings == null && createRuntimeSettingsIfMissing)
                settings = ScriptableObject.CreateInstance<MovementSettings>();

            EnsureCamera();
            EnsureBackground();
            BuildPlatforms();
            _motor = BuildPlayer();
            gameObject.AddComponent<ComboBarkDebugView>();

            Debug.Log(
                "[Dev2] A/D run, Space jump. Jump height scales with speed.\n" +
                "Hotkeys: 1 clear mods, 2 soda delay, 3 coffee speed, 4 hair accel, 5 crumb squat.\n" +
                "Skip 2+ floors in one jump to see combo bark.");
        }

        void Update()
        {
            if (!enableZoneModifierHotkeys || _motor == null) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame)
                _motor.Mods.ResetToNeutral();
            if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame)
                _motor.ApplyZoneModifiers(1f, 1f, 0.12f, 0f);
            if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame)
                _motor.ApplyZoneModifiers(1.2f, 1f, 0f, 0f);
            if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame)
                _motor.ApplyZoneModifiers(1f, 0.75f, 0f, 0f);
            if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame)
                _motor.ApplyZoneModifiers(1f, 1f, 0f, 0.12f);
        }

        // Camera only ever scrolls up so you can test climbing.
        void LateUpdate()
        {
            if (_cam == null || _motor == null) return;

            float target = _motor.transform.position.y + _cam.orthographicSize * 0.15f;
            Vector3 p = _cam.transform.position;
            if (target > p.y) p.y = target;
            _cam.transform.position = p;
        }

        void EnsureCamera()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                var go = new GameObject("Main Camera");
                _cam = go.AddComponent<Camera>();
                go.tag = "MainCamera";
                go.AddComponent<AudioListener>();
            }

            _cam.orthographic = true;
            float width = settings.PlayfieldWidth;
            _cam.orthographicSize = width * 0.6f;
            _camStartY = _cam.orthographicSize * 0.35f;
            _cam.transform.position = new Vector3(0f, _camStartY, -10f);
            _cam.backgroundColor = new Color(0.12f, 0.11f, 0.14f);
        }

        void EnsureBackground()
        {
            var go = new GameObject("ShaftBounds");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CreateUnitSprite();
            sr.color = new Color(0.22f, 0.2f, 0.24f);
            sr.sortingOrder = -10;
            go.transform.position = new Vector3(0f, 30f, 0.5f);
            go.transform.localScale = new Vector3(settings.PlayfieldWidth, 80f, 1f);
        }

        PlayerMotor BuildPlayer()
        {
            // Root: collider + motor, no sprite (so squash never touches the collider).
            var go = new GameObject("Player_ShiftKey");

            go.AddComponent<PlayerRunInput>();
            var col = go.AddComponent<BoxCollider2D>();
            col.size = Vector2.one;

            // Child: the visible key.
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = CreateUnitSprite();
            sr.color = new Color(0.15f, 0.15f, 0.18f);
            sr.sortingOrder = 10;

            var motor = go.AddComponent<PlayerMotor>();
            motor.SetVisual(visual.transform);
            motor.SetSettings(settings);

            float startY = 0.25f + 0.14f + settings.KeyHeight * 0.5f;
            motor.ResetMotor(new Vector3(0f, startY, 0f), startingFloor: 0);
            return motor;
        }

        void BuildPlatforms()
        {
            float width = settings.PlayfieldWidth;
            float keyW = settings.KeyWidth;
            float platH = 0.28f;

            // Floor 0: full starter ledge.
            CreatePlatform(0f, 0.25f, width * 0.9f, platH, 0, new Color(0.45f, 0.45f, 0.5f));

            for (int floor = 1; floor <= platformRows; floor++)
            {
                float y = floor * rowHeight;
                bool two = floor % 3 != 0;
                float hole = keyW * 1.25f;
                float usable = width - hole;

                if (!two)
                {
                    float w = Mathf.Max(keyW, usable * 0.55f);
                    float side = (floor % 2 == 0) ? -1f : 1f;
                    float x = side * (width * 0.5f - w * 0.5f - 0.15f);
                    CreatePlatform(x, y, w, platH, floor, PlatformColor(floor));
                }
                else
                {
                    float w = Mathf.Max(keyW, (usable * 0.5f) - 0.1f);
                    float leftX = -width * 0.5f + w * 0.5f + 0.1f;
                    float rightX = width * 0.5f - w * 0.5f - 0.1f;
                    CreatePlatform(leftX, y, w, platH, floor, PlatformColor(floor));
                    CreatePlatform(rightX, y, w, platH, floor, PlatformColor(floor));
                }
            }
        }

        void CreatePlatform(float x, float y, float w, float h, int floor, Color color)
        {
            var go = new GameObject($"Platform_F{floor}_{x:0.0}");
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(w, h, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CreateUnitSprite();
            sr.color = color;
            sr.sortingOrder = 2;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = Vector2.one;
            col.isTrigger = true;

            var marker = go.AddComponent<PlatformFloorMarker>();
            marker.FloorIndex = floor;
        }

        static Color PlatformColor(int floor)
        {
            float t = (floor % 5) / 5f;
            return Color.Lerp(new Color(0.55f, 0.5f, 0.45f), new Color(0.35f, 0.55f, 0.6f), t);
        }

        static Sprite CreateUnitSprite()
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }
    }
}