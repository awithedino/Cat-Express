using CatExpress.Core.Sim;
using UnityEngine;
using UnityEngine.Pool;

namespace CatExpress.Game
{
    /// <summary>Projects the parts of the board highlighted by the tutorial into screen pixels.</summary>
    public static class TutorialTargets
    {
        public static bool TryTrainRect(BoardView board, BoardCamera cam, Simulation sim, int trainId, out Rect screenRect)
        {
            screenRect = default;
            if (board == null || cam == null || cam.Camera == null || sim == null ||
                !board.TryGetTrainRoot(trainId, out var root) || root == null)
                return false;

            Train train = null;
            foreach (var candidate in sim.Trains)
            {
                if (candidate.Id != trainId)
                    continue;

                train = candidate;
                break;
            }

            if (train == null)
                return false;

            var min = Vector2.positiveInfinity;
            var max = Vector2.negativeInfinity;
            IncludeRenderers(root, cam, ref min, ref max);

            var origin = YardCenter(board, sim, 0, 0);
            var halfX = (YardCenter(board, sim, 1, 0) - origin) * 0.5f;
            var halfY = (YardCenter(board, sim, 0, 1) - origin) * 0.5f;
            foreach (var cell in train.Def.Cells)
            {
                var center = YardCenter(board, sim, cell.X, cell.Y);
                Include(cam.WorldToScreen(center - halfX - halfY), ref min, ref max);
                Include(cam.WorldToScreen(center - halfX + halfY), ref min, ref max);
                Include(cam.WorldToScreen(center + halfX - halfY), ref min, ref max);
                Include(cam.WorldToScreen(center + halfX + halfY), ref min, ref max);
            }

            return TryMakeRect(min, max, out screenRect);
        }

        public static bool TryEnginePoint(BoardView board, BoardCamera cam, int trainId, out Vector2 screenPoint)
        {
            screenPoint = default;
            if (board == null || cam == null || cam.Camera == null || !board.TryGetEngine(trainId, out var engine) || engine == null)
                return false;

            var min = Vector2.positiveInfinity;
            var max = Vector2.negativeInfinity;
            IncludeRenderers(engine, cam, ref min, ref max);
            screenPoint = TryMakeRect(min, max, out var rect)
                ? rect.center
                : cam.WorldToScreen(engine.position);
            return true;
        }

        public static bool TryLoopSignRect(BoardView board, BoardCamera cam, out Rect screenRect)
        {
            screenRect = default;
            if (board == null || cam == null || cam.Camera == null || board.LoopSign == null)
                return false;

            var min = Vector2.positiveInfinity;
            var max = Vector2.negativeInfinity;
            IncludeRenderers(board.LoopSign.transform, cam, ref min, ref max);
            return TryMakeRect(min, max, out screenRect);
        }

        public static bool TryStationRect(BoardView board, BoardCamera cam, int stationIndex, out Rect screenRect)
        {
            screenRect = default;
            if (board == null || cam == null || cam.Camera == null || !board.TryGetStation(stationIndex, out var station) || station == null)
                return false;

            var min = Vector2.positiveInfinity;
            var max = Vector2.negativeInfinity;
            IncludeRenderers(station.transform, cam, ref min, ref max);
            return TryMakeRect(min, max, out screenRect);
        }

        public static bool TryRectTransformRect(RectTransform rect, out Rect screenRect)
        {
            screenRect = default;
            if (rect == null || !rect.gameObject.activeInHierarchy)
                return false;

            var canvas = rect.GetComponentInParent<Canvas>();
            var rootCanvas = canvas != null ? canvas.rootCanvas : null;
            var uiCamera = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? rootCanvas.worldCamera
                : null;

            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var min = Vector2.positiveInfinity;
            var max = Vector2.negativeInfinity;
            for (var i = 0; i < corners.Length; i++)
                Include(RectTransformUtility.WorldToScreenPoint(uiCamera, corners[i]), ref min, ref max);

            return TryMakeRect(min, max, out screenRect);
        }

        private static Vector3 YardCenter(BoardView board, Simulation sim, int x, int y)
        {
            var center = sim.Layout.CellCentre(x, y);
            return board.YardPoint(center.X, center.Y);
        }

        private static void IncludeRenderers(Transform root, BoardCamera cam, ref Vector2 min, ref Vector2 max)
        {
            using var buffer = ListPool<Renderer>.Get(out var renderers);
            root.GetComponentsInChildren(false, renderers);
            foreach (var renderer in renderers)
            {
                if (renderer == null || !renderer.enabled)
                    continue;

                var bounds = renderer.bounds;
                var low = bounds.min;
                var high = bounds.max;
                for (var corner = 0; corner < 8; corner++)
                {
                    var world = new Vector3(
                        (corner & 1) == 0 ? low.x : high.x,
                        (corner & 2) == 0 ? low.y : high.y,
                        (corner & 4) == 0 ? low.z : high.z);
                    Include(cam.WorldToScreen(world), ref min, ref max);
                }
            }
        }

        private static void Include(Vector2 point, ref Vector2 min, ref Vector2 max)
        {
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }

        private static bool TryMakeRect(Vector2 min, Vector2 max, out Rect rect)
        {
            if (min.x <= max.x && min.y <= max.y)
            {
                rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                return true;
            }

            rect = default;
            return false;
        }
    }
}
