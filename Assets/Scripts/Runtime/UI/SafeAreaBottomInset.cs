using UnityEngine;

namespace SandDrop
{
    /// <summary>Lets a bottom bar reach the screen edge: it grows by the bottom safe-area inset and lifts its content parts by the same amount.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaBottomInset : MonoBehaviour
    {
        [Tooltip("The bar's height when there is no inset.")]
        [SerializeField, Min(0f)] float baseHeight = 280f;
        [Tooltip("Stretched children that hold the bar's content; each is raised by the inset. Backgrounds and highlights stay outside them.")]
        [SerializeField] RectTransform[] raised;
        [Tooltip("Bottom-anchored parts (the selected-tab highlights) that grow taller by the inset so they still reach above the raised content.")]
        [SerializeField] RectTransform[] grown;

        float[] _grownBase;
        Rect _lastSafe;
        int _height;

        void OnEnable()
        {
            if (raised == null || raised.Length == 0) throw new System.InvalidOperationException(name + " (SafeAreaBottomInset): the field 'raised' is empty.");
            foreach (var part in raised)
                if (part == null) throw new System.InvalidOperationException(name + " (SafeAreaBottomInset): an entry of 'raised' is empty.");
            if (grown == null) grown = System.Array.Empty<RectTransform>();
            foreach (var part in grown)
                if (part == null) throw new System.InvalidOperationException(name + " (SafeAreaBottomInset): an entry of 'grown' is empty.");
            if (_grownBase == null)
            {
                _grownBase = new float[grown.Length];
                for (int i = 0; i < grown.Length; i++) _grownBase[i] = grown[i].sizeDelta.y;
            }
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
            float inset = Mathf.Max(0f, _lastSafe.yMin / scale);
            var rt = (RectTransform)transform;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, baseHeight + inset);
            foreach (var part in raised) part.offsetMin = new Vector2(part.offsetMin.x, inset);
            for (int i = 0; i < grown.Length; i++) grown[i].sizeDelta = new Vector2(grown[i].sizeDelta.x, _grownBase[i] + inset);
        }
    }
}
