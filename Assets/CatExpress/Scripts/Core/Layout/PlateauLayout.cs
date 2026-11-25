using System;
using System.Collections.Generic;

namespace CatExpress.Core.Layout
{
    /// <summary>Stage-space terrain and conservative dressing exclusions.</summary>
    public sealed class PlateauLayout
    {
        /// <summary>Axis-aligned stage-space rectangle, with increasing Y toward the yard.</summary>
        public readonly struct Rect
        {
            public double MinX { get; }
            public double MinY { get; }
            public double MaxX { get; }
            public double MaxY { get; }

            public Rect(double minX, double minY, double maxX, double maxY)
            {
                MinX = minX; MinY = minY; MaxX = maxX; MaxY = maxY;
            }
        }

        public Rect FlatTop { get; }
        public Rect Ramp { get; }
        public Rect BackHillside { get; }
        public double RampDepth { get; }
        public bool IsValid { get; }
        public IReadOnlyList<Rect> KeepOuts { get; }
        public Rect YardGrid { get; }
        public Rect Depot { get; }
        public double Height { get; }

        public PlateauLayout(ReferenceLayout layout, PlateauSpec spec)
        {
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            if (!layout.PairedTunnels) throw new ArgumentException("Paired layout required.", nameof(layout));
            var values = new[] { spec.Height, spec.RampDepth, spec.MinRampDepth, spec.FrontMargin,
                spec.SideMargin, spec.BackDepth, spec.YardArchRearOffset, spec.ArchHalfWidth,
                spec.OutputArchRearOffset, spec.DepotWidth, spec.DepotDepth };
            foreach (var value in values)
                if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                    throw new ArgumentOutOfRangeException(nameof(spec));

            Height = spec.Height;
            var halfTile = layout.StationTileSize * 0.5;
            var left = Math.Min(layout.X0 - layout.R - halfTile, layout.HouseIn - spec.DepotWidth * 0.5) - spec.SideMargin;
            var right = Math.Max(layout.X1 + layout.R + halfTile, layout.HouseIn + spec.DepotWidth * 0.5) + spec.SideMargin;
            var flatFront = layout.Y1 + halfTile;
            var flatBack = Math.Min(layout.Y0 - halfTile, layout.OutMouth);
            // BoardView.PlaceTunnel scales the shell behind InMouth; caller supplies that rear offset.
            var rear = layout.InMouth - spec.YardArchRearOffset - spec.FrontMargin;
            RampDepth = Math.Max(0, Math.Min(spec.RampDepth, rear - flatFront));
            IsValid = RampDepth > 0 && RampDepth >= spec.MinRampDepth;
            FlatTop = new Rect(left, flatBack, right, flatFront);
            Ramp = new Rect(left, flatFront, right, flatFront + RampDepth);
            BackHillside = new Rect(left, layout.OutMouth - spec.OutputArchRearOffset - spec.BackDepth,
                right, flatBack);

            var keep = new List<Rect>();
            AddRing(keep, layout.X0 - layout.R, layout.Y0, layout.X1 + layout.R, layout.Y1, halfTile);
            keep.Add(new Rect(Math.Min(layout.X1 + 2 * layout.R, layout.HouseIn), layout.Yc - halfTile,
                Math.Max(layout.X1 + 2 * layout.R, layout.HouseIn), layout.Yc + halfTile));
            AddRing(keep, layout.LaneLeft, layout.LaneTop, layout.LaneRight, layout.LaneBottom, layout.Cs * 0.5);
            YardGrid = new Rect(layout.OriginX, layout.OriginY,
                layout.LaneRight - (layout.OriginX - layout.LaneLeft),
                layout.LaneBottom - (layout.OriginY - layout.LaneTop));
            keep.Add(YardGrid);
            for (var i = 0; i < layout.StationX.Length; i++)
                keep.Add(new Rect(layout.StationX[i] - layout.StationTileSize, layout.Yc - layout.StationTileSize,
                    layout.StationX[i] + layout.StationTileSize, layout.Yc + layout.StationTileSize));
            for (var i = 0; i < 2; i++)
            {
                var x = layout.YardPortalX(i);
                keep.Add(new Rect(x - spec.ArchHalfWidth, layout.InMouth - spec.YardArchRearOffset,
                    x + spec.ArchHalfWidth, layout.InMouth));
                x = layout.LoopPortalX(i);
                keep.Add(new Rect(x - spec.ArchHalfWidth, layout.OutMouth - spec.OutputArchRearOffset,
                    x + spec.ArchHalfWidth, layout.OutMouth));
            }
            Depot = new Rect(layout.HouseIn - spec.DepotWidth * 0.5, layout.Yc - spec.DepotDepth * 0.5,
                layout.HouseIn + spec.DepotWidth * 0.5, layout.Yc + spec.DepotDepth * 0.5);
            keep.Add(Depot);
            KeepOuts = keep.AsReadOnly();
        }

        public double HeightAt(double stageY)
        {
            if (stageY <= Ramp.MinY) return Height;
            if (RampDepth <= 0 || stageY >= Ramp.MaxY) return 0;
            return Height * (Ramp.MaxY - stageY) / RampDepth;
        }

        private static void AddRing(List<Rect> list, double left, double top, double right, double bottom, double half)
        {
            list.Add(new Rect(left - half, top - half, right + half, top + half));
            list.Add(new Rect(left - half, bottom - half, right + half, bottom + half));
            list.Add(new Rect(left - half, top + half, left + half, bottom - half));
            list.Add(new Rect(right - half, top + half, right + half, bottom - half));
        }
    }
}
