using UnityEngine;

namespace CatExpress.Game
{
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public sealed class BoardCamera : MonoBehaviour
    {
        [SerializeField, Tooltip("Aspect compensation and fit limits for the board camera.")]
        private CameraLayoutConfig layout;

        private Camera boardCamera;
        private float previousAspect;

        private void Awake()
        {
            if (layout == null || !layout.IsValid)
                throw new System.InvalidOperationException("BoardCamera requires a valid layout config.");

            boardCamera = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            var aspect = boardCamera.aspect;
            if (aspect <= 0 || Mathf.Approximately(aspect, previousAspect))
                return;

            boardCamera.orthographicSize = layout.SizeFor(aspect);
            previousAspect = aspect;
        }

        public bool TryBoardPoint(Vector2 screenPoint, out Vector3 point)
        {
            var ray = boardCamera.ScreenPointToRay(screenPoint);
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var distance))
            {
                point = ray.GetPoint(distance);
                return true;
            }

            point = default;
            return false;
        }
    }
}
