using UnityEngine;

namespace SandDrop
{
    /// <summary>Stretches this RectTransform over Screen.safeArea; the parent Canvas must be full screen.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect _lastSafe;
        int _width, _height;

        /// <summary>Anchors (0..1) of the safe area inside a width x height pixel screen.</summary>
        public static (Vector2 min, Vector2 max) Anchors(Rect safe, int width, int height)
        {
            if (width <= 0 || height <= 0) return (Vector2.zero, Vector2.one);
            var min = new Vector2(Mathf.Clamp01(safe.xMin / width), Mathf.Clamp01(safe.yMin / height));
            var max = new Vector2(Mathf.Clamp01(safe.xMax / width), Mathf.Clamp01(safe.yMax / height));
            if (max.x <= min.x || max.y <= min.y) return (Vector2.zero, Vector2.one);
            return (min, max);
        }

        void OnEnable() => Apply();

        void Update()
        {
            if (Screen.safeArea != _lastSafe || Screen.width != _width || Screen.height != _height) Apply();
        }

        void Apply()
        {
            _lastSafe = Screen.safeArea;
            _width = Screen.width;
            _height = Screen.height;
            var (min, max) = Anchors(_lastSafe, _width, _height);
            var rt = (RectTransform)transform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
