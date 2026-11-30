using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Centers and uniformly scales the booster bar to fit the safe bottom band below the yard.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class BoosterBarFitter : MonoBehaviour
    {
        [SerializeField, Tooltip("Camera layout config providing the bottom yard band height share.")]
        private CameraLayoutConfig cameraLayout;
        [SerializeField, Min(1f), Tooltip("Safe bottom-band height in reference canvas units at 1.0x booster scale.")]
        private float referenceBandHeight = 140f;
        [SerializeField, Min(1f), Tooltip("Minimum safe-column width in reference canvas units before width scaling kicks in.")]
        private float barWidth = 620f;
        [SerializeField, Range(0.5f, 1.2f), Tooltip("Lower clamp for uniform booster bar scale on short or narrow screens.")]
        private float minScale = 0.95f;
        [SerializeField, Range(1f, 1.5f), Tooltip("Upper clamp for uniform booster bar scale on tall screens.")]
        private float maxScale = 1.38f;

        private DrivenRectTransformTracker tracker;
        private Vector2 previousParentSize;
        private float previousBottomViewport;

        private void OnEnable()
        {
            previousParentSize = Vector2.zero;
            Apply();
        }

        private void OnDisable() => tracker.Clear();

        private void LateUpdate() => Apply();

        private void OnRectTransformDimensionsChange() => Apply();

        private void OnValidate()
        {
            if (maxScale < minScale)
                maxScale = minScale;
            previousParentSize = Vector2.zero;
            if (isActiveAndEnabled)
                Apply();
        }

        public void Refresh()
        {
            previousParentSize = Vector2.zero;
            Apply();
        }

        private void Apply()
        {
            if (cameraLayout == null || !cameraLayout.IsValid)
                return;

            var parent = transform.parent as RectTransform;
            if (parent == null)
                return;

            var parentSize = parent.rect.size;
            var bottomViewport = cameraLayout.BottomViewport;
            if (parentSize.x <= 0f || parentSize.y <= 0f ||
                (parentSize == previousParentSize && Mathf.Approximately(bottomViewport, previousBottomViewport)))
                return;

            previousParentSize = parentSize;
            previousBottomViewport = bottomViewport;

            var fit = BoardProjection.FitBoosterBar(parentSize.y, parentSize.x, bottomViewport,
                referenceBandHeight, barWidth, minScale, maxScale);

            var rect = (RectTransform)transform;
            tracker.Clear();
            tracker.Add(this, rect, DrivenTransformProperties.AnchoredPositionY | DrivenTransformProperties.Scale);
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, fit.CenterY);
            rect.localScale = new Vector3(fit.Scale, fit.Scale, 1f);
        }
    }
}
