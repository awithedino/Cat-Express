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

        [SerializeField, Range(0f, 0.4f), Tooltip("Screen height share between the bottom edge and the bottom of the yard.")]
        private float bottomViewport = 0.085f;

        [SerializeField, Range(40f, 80f), Tooltip("Downward tilt of the camera in degrees. Lower shows more of the sides of trains and buildings.")]
        private float pitch = 58f;
        [SerializeField, Min(1f), Tooltip("Distance from the camera to the board origin along its view direction, in world units.")]
        private float distance = 18f;
        [SerializeField, Tooltip("World-space Z offset applied after bottom framing. Negative shifts the camera south to show less of the top mountain.")]
        private float zOffset = 0f;

        [SerializeField, Range(0f, 1f), Tooltip("Height above the yard at which a tap is matched to a cell, in world units. Between the floor and the train roofs, so tapping a roof picks its own cell.")]
        private float pickHeight = 0.3f;

        public float BottomViewport => bottomViewport;
        public float PickHeight => pickHeight;
        public float Pitch => pitch;
        public float Distance => distance;
        public float ZOffset => zOffset;

        public bool IsValid =>
            pitch >= 40f && pitch <= 80f && distance >= 1f && pickHeight >= 0f && pickHeight <= 1f &&
            !float.IsNaN(zOffset) && !float.IsInfinity(zOffset) &&
            bottomViewport >= 0 && bottomViewport <= 0.4f &&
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
