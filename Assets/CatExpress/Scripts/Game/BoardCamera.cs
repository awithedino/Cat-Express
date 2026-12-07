using UnityEngine;

namespace CatExpress.Game
{
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public sealed class BoardCamera : MonoBehaviour
    {
        [SerializeField, Tooltip("Aspect compensation, fit limits and bottom framing for the board camera.")]
        private CameraLayoutConfig layout;

        private Camera boardCamera;
        private Vector3 basePosition;
        private Vector2Int previousSize;
        private Rect previousSafe;
        private bool hasAnchor;
        private Vector3 anchor;

        public Camera Camera => boardCamera;

        public Vector2 WorldToScreen(Vector3 world) => (Vector2)boardCamera.WorldToScreenPoint(world);

        private void Awake()
        {
            if (layout == null || !layout.IsValid)
                throw new System.InvalidOperationException("BoardCamera requires a valid layout config.");

            boardCamera = GetComponent<Camera>();
            var rotation = Quaternion.Euler(layout.Pitch, 0f, 0f);
            transform.rotation = rotation;
            basePosition = rotation * new Vector3(0f, 0f, -layout.Distance);
            transform.position = basePosition;
        }

        private void LateUpdate()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            var safe = Screen.safeArea;
            if (size.x <= 0 || size.y <= 0 || safe.height <= 0 || (size == previousSize && safe == previousSafe))
                return;

            Fit(safe, size);
        }

        /// <summary>Slides the view up or down so this world point sits at the configured height above the bottom of the safe area.</summary>
        public void FrameBottom(Vector3 worldPoint)
        {
            anchor = worldPoint;
            hasAnchor = true;
            Fit(Screen.safeArea, new Vector2Int(Screen.width, Screen.height));
        }

        /// <summary>Zooms and positions the view so the board fits inside the safe area of a screen of this size.</summary>
        public void Fit(Rect safe, Vector2Int size)
        {
            previousSize = size;
            previousSafe = safe;
            var frame = BoardProjection.FrameFor(safe, size);
            var orthographicSize = layout.SizeFor(frame.Aspect) / frame.Height;
            boardCamera.orthographicSize = orthographicSize;
            var offset = new Vector3(0f, 0f, layout.ZOffset);
            if (!hasAnchor)
            {
                transform.position = basePosition + offset;
                return;
            }

            // Orthographic: moving along the view's up axis only shifts the picture, it does not change it.
            var up = transform.up;
            var viewportY = frame.Bottom + layout.BottomViewport * frame.Height;
            transform.position = basePosition + up * BoardProjection.AnchorShift(
                Vector3.Dot(anchor - basePosition, up), orthographicSize, viewportY) + offset;
        }

        public bool TryBoardPoint(Vector2 screenPoint, out Vector3 point)
        {
            var ray = boardCamera.ScreenPointToRay(screenPoint);
            if (new Plane(Vector3.up, new Vector3(0f, layout.PickHeight, 0f)).Raycast(ray, out var distance))
            {
                point = ray.GetPoint(distance);
                return true;
            }

            point = default;
            return false;
        }
    }
}
