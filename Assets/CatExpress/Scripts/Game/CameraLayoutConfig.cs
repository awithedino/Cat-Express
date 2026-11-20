using UnityEngine;

namespace CatExpress.Game
{
    [CreateAssetMenu(menuName = "CatExpress/Presentation/Camera Layout")]
    public sealed class CameraLayoutConfig : ScriptableObject
    {
        [SerializeField, Min(0.01f), Tooltip("Orthographic half-height in board world units at the target aspect.")]
        private float baseSize = 4.5f;
        [SerializeField, Min(0.01f), Tooltip("Target portrait width divided by height.")]
        private float targetAspect = 9f / 19.5f;
        [SerializeField, Range(0, 1), Tooltip("Compensation for screens taller than the target.")]
        private float tallFactor = 0.5f;
        [SerializeField, Range(0, 1), Tooltip("Compensation for screens wider than the target.")]
        private float wideFactor = 0.5f;
        [SerializeField, Min(0.01f), Tooltip("Minimum orthographic size used by aspect compensation.")]
        private float minimumSize = 4.25f;
        [SerializeField, Min(0.01f), Tooltip("Maximum compensated size before enforcing board fit.")]
        private float maximumSize = 5.75f;

        public bool IsValid =>
            minimumSize > 0 && baseSize >= minimumSize && baseSize <= maximumSize && maximumSize < float.PositiveInfinity &&
            targetAspect > 0 && targetAspect <= BoardProjection.ColumnAspect &&
            tallFactor >= 0 && tallFactor <= 1 && wideFactor >= 0 && wideFactor <= 1;

        public float SizeFor(float aspect) =>
            BoardProjection.FitSize(aspect, targetAspect, baseSize, tallFactor, wideFactor, minimumSize, maximumSize);

        private void OnValidate()
        {
            if (!IsValid)
                Debug.LogError($"{name} needs finite camera values and a base size within the minimum and maximum.", this);
        }
    }
}
