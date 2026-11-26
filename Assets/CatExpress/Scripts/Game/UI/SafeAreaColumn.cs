using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Stretches this RectTransform over the screen safe area and the centered play column, in Edit mode and in Play mode.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaColumn : MonoBehaviour
    {
        private DrivenRectTransformTracker tracker;
        private Vector2Int previousSize;
        private Rect previousSafe;

        private void OnEnable()
        {
            previousSize = Vector2Int.zero;
            Apply();
        }

        private void OnDisable() => tracker.Clear();

        private void LateUpdate() => Apply();

        private void OnRectTransformDimensionsChange() => Apply();

        private void Apply()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            var safe = Screen.safeArea;
            if (size.x <= 0 || size.y <= 0 || safe.width <= 0 || safe.height <= 0 || (size == previousSize && safe == previousSafe))
                return;

            previousSize = size;
            previousSafe = safe;
            var rect = (RectTransform)transform;
            tracker.Clear();
            tracker.Add(this, rect, DrivenTransformProperties.Anchors | DrivenTransformProperties.AnchoredPosition |
                DrivenTransformProperties.SizeDelta);
            var anchors = BoardProjection.SafeColumnAnchors(safe, size);
            rect.anchorMin = anchors.min;
            rect.anchorMax = anchors.max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
