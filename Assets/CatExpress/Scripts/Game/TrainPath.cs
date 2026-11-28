using System;
using CatExpress.Core.Layout;
using CatExpress.Core.Sim;

namespace CatExpress.Game
{
    /// <summary>Samples the simulation's routes and stadium for the greybox views.</summary>
    internal static class TrainPath
    {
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
                    if (train.SkippedLoopToDepot || train.DepotDistance >= offset)
                        return new Point2(layout.X1 + layout.R + train.DepotDistance - offset, layout.Yc);
                    break;
            }

            var behindJoin = offset - train.LoopDistance;
            return behindJoin > 0
                ? train.Route.PointAt(train.Route.Length - behindJoin)
                : layout.LoopPointAt(train.HeadS - offset);
        }

        /// <summary>A car of a train being set onto its route at <c>RouteDistance</c>.</summary>
        internal static Point2 RailPlacedCar(Train train, ReferenceLayout layout, double offset) =>
            train.Route.PointAt(Math.Max(0, train.RouteDistance - offset));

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
