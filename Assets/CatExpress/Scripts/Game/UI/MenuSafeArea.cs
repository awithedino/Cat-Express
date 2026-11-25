using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Fits menu content to the screen safe area and the centered play column.</summary>
    [DisallowMultipleComponent]
    public sealed class MenuSafeArea : MonoBehaviour
    {
        [SerializeField, Tooltip("Content root to fit to the safe play column.")]
        private RectTransform safeArea;

        private Vector2Int previousSize;
        private Rect previousSafe;

        private void OnEnable()
        {
            previousSize = Vector2Int.zero;
            Apply();
        }

        private void LateUpdate() => Apply();

        private void Apply()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            var safe = Screen.safeArea;
            if (size.x <= 0 || size.y <= 0 || (size == previousSize && safe == previousSafe))
                return;
            if (safeArea == null)
                throw new System.InvalidOperationException("MenuSafeArea.safeArea is not set.");

            previousSize = size;
            previousSafe = safe;
            var anchors = BoardProjection.SafeColumnAnchors(safe, size);
            safeArea.anchorMin = anchors.min;
            safeArea.anchorMax = anchors.max;
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;
        }
    }
}
