using System;
using CatExpress.Core.Layout;
using CatExpress.Core.Sim;

namespace CatExpress.Game
{
    /// <summary>Samples the simulation's routes and stadium for the greybox views.</summary>
    internal static class TrainPath
    {
        internal static Point2 Loop(ReferenceLayout layout, double distance)
        {
            var s = (distance % layout.P + layout.P) % layout.P;
            if (s < layout.Ls)
                return new Point2(layout.X0 + s, layout.Y0);

            s -= layout.Ls;
            var half = Math.PI * layout.R;
            if (s < half)
                return Curve(layout.X1, layout.Yc, layout.R, s / layout.R - Math.PI / 2);

            s -= half;
            if (s < layout.Ls)
                return new Point2(layout.X1 - s, layout.Y1);

            return Curve(layout.X0, layout.Yc, layout.R, (s - layout.Ls) / layout.R + Math.PI / 2);
        }

        private static Point2 Curve(double x, double y, double radius, double angle) =>
            new Point2(x + radius * Math.Cos(angle), y + radius * Math.Sin(angle));

        internal static Point2 Car(Train train, ReferenceLayout layout, double offset)
        {
            switch (train.State)
            {
                case TrainState.Exit:
                    var exitDistance = train.RouteDistance - offset;
                    return exitDistance >= 0
                        ? train.Route.PointAt(exitDistance)
                        : Parked(train, layout, -exitDistance);
                case TrainState.Emerge:
                    return train.Route.PointAt(train.RouteDistance - offset);
                case TrainState.Depot:
                    if (train.DepotDistance >= offset)
                        return new Point2(layout.X1 + layout.R + train.DepotDistance - offset, layout.Yc);
                    break;
            }

            var behindJoin = offset - train.LoopDistance;
            return behindJoin > 0
                ? train.Route.PointAt(train.Route.Length - behindJoin)
                : Loop(layout, train.HeadS - offset);
        }

        internal static Point2 Parked(Train train, ReferenceLayout layout, double offset)
        {
            var cells = train.Def.Cells;
            var index = Math.Min(cells.Count - 2, Math.Max(0, (int)Math.Floor(offset / layout.Cs)));
            var t = offset / layout.Cs - index;
            var (ax, ay) = layout.CellCentre(cells[index].X, cells[index].Y);
            var (bx, by) = layout.CellCentre(cells[index + 1].X, cells[index + 1].Y);
            return new Point2(ax + (bx - ax) * t, ay + (by - ay) * t);
        }
    }
}
