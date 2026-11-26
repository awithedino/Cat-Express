using System;
using CatExpress.Core.Layout;

namespace CatExpress.Game
{
    /// <summary>A scale about a pivot, then a move to a target, on the stage plane in stage pixels.</summary>
    public readonly struct ZoneTransform
    {
        public ZoneTransform(double scale, double pivotX, double pivotY, double targetX, double targetY)
        {
            Scale = scale;
            PivotX = pivotX;
            PivotY = pivotY;
            TargetX = targetX;
            TargetY = targetY;
        }

        public double Scale { get; }
        public double PivotX { get; }
        public double PivotY { get; }
        public double TargetX { get; }
        public double TargetY { get; }

        public double X(double x) => TargetX + Scale * (x - PivotX);

        public double Y(double y) => TargetY + Scale * (y - PivotY);
    }

    /// <summary>
    /// Where the stage lands on screen. The loop zone is scaled and moved to one fixed place, the yard zone is moved so
    /// its top lane lands on one fixed line, and the ramp between them takes a linear blend. The simulation never sees it.
    /// </summary>
    public sealed class StageMap
    {
        public StageMap(ReferenceLayout layout, double blendStartY, double blendEndY, double loopCentreX,
            double loopCentreY, double loopWidth, double yardTop, double minBlendDepth)
        {
            if (layout == null)
                throw new ArgumentNullException(nameof(layout));

            BlendStartY = blendStartY;
            var outerWidth = layout.X1 - layout.X0 + 2 * layout.R;
            var scale = loopWidth / outerWidth;
            Loop = new ZoneTransform(scale, (layout.X0 + layout.X1) * 0.5, (layout.Y0 + layout.Y1) * 0.5,
                loopCentreX, loopCentreY);
            Yard = new ZoneTransform(1, layout.InX, layout.LaneTop, layout.InX, yardTop);
            // A yard that hangs high leaves the ramp no room: it ends further down, inside the yard zone.
            var shortest = (Loop.Y(blendStartY) + minBlendDepth - Yard.TargetY) / Yard.Scale + Yard.PivotY;
            BlendEndY = Math.Max(blendEndY, shortest);
        }

        public ZoneTransform Loop { get; }
        public ZoneTransform Yard { get; }
        public double BlendStartY { get; }
        public double BlendEndY { get; }

        /// <summary>How far the yard zone moves down the screen, in stage pixels (negative when it moves up).</summary>
        public double YardShift => Yard.TargetY - Yard.PivotY;

        /// <summary>Depth of the ramp zone on screen; a map is usable only while it is positive.</summary>
        public double BlendDepth => Yard.Y(BlendEndY) - Loop.Y(BlendStartY);

        /// <summary>Share of the way from the loop zone (0) to the yard zone (1) at a stage row.</summary>
        public double Blend(double stageY) => BlendEndY > BlendStartY
            ? Math.Min(Math.Max((stageY - BlendStartY) / (BlendEndY - BlendStartY), 0), 1)
            : (stageY < BlendStartY ? 0 : 1);

        /// <summary>The size factor at a stage row: the loop scale in the loop zone, 1 in the yard zone.</summary>
        public double ScaleAt(double stageY)
        {
            var t = Blend(stageY);
            return Loop.Scale + (Yard.Scale - Loop.Scale) * t;
        }

        /// <summary>Terrain height above the plateau top grows with the local scale; heights below it stay.</summary>
        public double HeightAt(double height, double plateauTop, double stageY) =>
            height + (ScaleAt(stageY) - 1) * Math.Max(height - plateauTop, 0);

        /// <summary>Stage point to screen-plane point.</summary>
        public void Map(double x, double y, out double mappedX, out double mappedY)
        {
            var t = Blend(y);
            mappedX = Loop.X(x) + (Yard.X(x) - Loop.X(x)) * t;
            var top = Loop.Y(BlendStartY);
            var bottom = Yard.Y(BlendEndY);
            if (y <= BlendStartY)
                mappedY = Loop.Y(y);
            else if (y >= BlendEndY)
                mappedY = Yard.Y(y);
            else
                mappedY = top + (bottom - top) * t;
        }

        /// <summary>Stage row of a point in the yard zone, from its row on screen.</summary>
        public double YardStageY(double mappedY) => (mappedY - Yard.TargetY) / Yard.Scale + Yard.PivotY;
    }
}
