using UnityEngine;
using StuckShift.Shared;

namespace StuckShift.Player
{
    /// <summary>Temp on-screen bark until Dev 6 / Art 5 UI exists.</summary>
    public sealed class ComboBarkDebugView : MonoBehaviour
    {
        [SerializeField] float lifetime = 0.7f;

        string _text;
        float _timer;
        Vector3 _worldPos;

        void OnEnable() => PlayerGameplayEvents.ComboBark += OnBark;
        void OnDisable() => PlayerGameplayEvents.ComboBark -= OnBark;

        void OnBark(int skipped, Vector3 at, string word)
        {
            _text = word;
            _worldPos = at + Vector3.up * 0.8f;
            _timer = lifetime;
        }

        void Update()
        {
            if (_timer > 0f) _timer -= Time.deltaTime;
        }

        void OnGUI()
        {
            if (_timer <= 0f || string.IsNullOrEmpty(_text)) return;
            var cam = Camera.main;
            if (cam == null) return;

            Vector3 sp = cam.WorldToScreenPoint(_worldPos);
            if (sp.z < 0f) return;

            float y = Screen.height - sp.y;
            var rect = new Rect(sp.x - 60f, y - 30f, 120f, 40f);
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 22,
                fontStyle = FontStyle.Bold
            };
            style.normal.textColor = Color.white;
            GUI.Label(rect, _text, style);
        }
    }
}
