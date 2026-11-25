using UnityEngine;

namespace SandDrop
{
    /// <summary>Grows this rect upward by the top safe-area inset (notch, status bar) so a backdrop inside the safe area still reaches the screen edge.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaTopFill : MonoBehaviour
    {
        float _baseTop;
        bool _ready;
        Rect _lastSafe;
        int _height;

        void OnEnable()
        {
            var rt = (RectTransform)transform;
            if (!_ready) { _baseTop = rt.offsetMax.y; _ready = true; }
            Apply();
        }

        void Update()
        {
            if (Screen.safeArea != _lastSafe || Screen.height != _height) Apply();
        }

        void Apply()
        {
            _lastSafe = Screen.safeArea;
            _height = Screen.height;
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null ? Mathf.Max(0.01f, canvas.rootCanvas.scaleFactor) : 1f;
            float inset = Mathf.Max(0f, (_height - _lastSafe.yMax) / scale);
            var rt = (RectTransform)transform;
            rt.offsetMax = new Vector2(rt.offsetMax.x, _baseTop + inset);
        }
    }
}
