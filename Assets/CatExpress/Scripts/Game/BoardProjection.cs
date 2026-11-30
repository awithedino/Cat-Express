using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Maps reference-stage coordinates to the XZ board plane.</summary>
    public static class BoardProjection
    {
        public const float WorldUnitsPerPixel = 0.01f;
        public const float ColumnAspect = 0.64f;

        public static Vector3 World(double x, double y, float height = 0f) => new Vector3(
            (float)(x - ReferenceLayout.StageWidth / 2) * WorldUnitsPerPixel,
            height,
            (float)(ReferenceLayout.StageHeight / 2 - y) * WorldUnitsPerPixel);

        public static (double x, double y) StageFromWorld(Vector3 world) => (
            world.x / WorldUnitsPerPixel + ReferenceLayout.StageWidth / 2,
            ReferenceLayout.StageHeight / 2 - world.z / WorldUnitsPerPixel);

        public static bool TryCell(Vector3 world, ReferenceLayout layout, LevelDef level, out Cell cell)
        {
            var (x, y) = StageFromWorld(world);
            cell = new Cell(
                (int)System.Math.Floor((x - layout.OriginX) / layout.Cs),
                (int)System.Math.Floor((y - layout.OriginY) / layout.Cs));
            return cell.X >= 0 && cell.X < level.W && cell.Y >= 0 && cell.Y < level.H;
        }

        public static float FitSize(float aspect, float target, float baseSize, float tall, float wide,
            float minimum, float maximum)
        {
            var column = Mathf.Min(aspect, ColumnAspect);
            var factor = column < target
                ? Mathf.Lerp(1, target / column, tall)
                : Mathf.Lerp(1, column / target, wide);
            var widthFit = (float)ReferenceLayout.StageWidth * WorldUnitsPerPixel * 0.52f / column;
            return Mathf.Max(Mathf.Clamp(baseSize * factor, minimum, maximum), widthFit);
        }

        /// <summary>The screen area the board is framed in: its aspect and its bottom and height as shares of the screen.</summary>
        public readonly struct SafeFrame
        {
            public SafeFrame(float aspect, float bottom, float height)
            {
                Aspect = aspect;
                Bottom = bottom;
                Height = height;
            }

            public float Aspect { get; }
            public float Bottom { get; }
            public float Height { get; }
        }

        public static SafeFrame FrameFor(Rect safe, Vector2Int size) =>
            new SafeFrame(safe.width / safe.height, safe.yMin / size.y, safe.height / size.y);

        /// <summary>How far to slide an orthographic camera along its up axis so a point lands at a viewport height.</summary>
        public static float AnchorShift(float anchorAlongUp, float orthographicSize, float viewportY) =>
            anchorAlongUp - (viewportY - 0.5f) * 2f * orthographicSize;

        public static Rect SafeColumnAnchors(Rect safe, Vector2Int size)
        {
            var column = Mathf.Min(size.x, ColumnAspect * size.y);
            var inset = (size.x - column) * 0.5f;
            return Rect.MinMaxRect(Mathf.Max(safe.xMin, inset) / size.x, safe.yMin / size.y,
                Mathf.Min(safe.xMax, size.x - inset) / size.x, safe.yMax / size.y);
        }

        /// <summary>Target vertical center and uniform scale for the bottom booster bar inside the safe column.</summary>
        public readonly struct BoosterBarLayout
        {
            public BoosterBarLayout(float centerY, float scale)
            {
                CenterY = centerY;
                Scale = scale;
            }

            public float CenterY { get; }
            public float Scale { get; }
        }

        /// <summary>Centers and scales the booster bar inside the bottom camera band of the safe play column.</summary>
        public static BoosterBarLayout FitBoosterBar(float safeHeight, float safeWidth, float bottomViewport,
            float referenceBandHeight, float barWidth, float minScale, float maxScale,
            float minCenterAtUnitScale = 84f)
        {
            var bandHeight = safeHeight * bottomViewport;
            var heightScale = bandHeight / referenceBandHeight;
            var widthScale = barWidth > 0f ? safeWidth / barWidth : maxScale;
            var scale = Mathf.Clamp(Mathf.Min(heightScale, widthScale), minScale, maxScale);
            var centerY = Mathf.Max(bandHeight * 0.5f, minCenterAtUnitScale * scale);
            return new BoosterBarLayout(centerY, scale);
        }
    }
}
