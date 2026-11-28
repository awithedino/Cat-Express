using System;
using System.Collections.Generic;
using CatExpress.Core.LevelData;

namespace CatExpress.Core.Layout
{
    /// <summary>Which limit set the loop car size.</summary>
    public enum CarSizeLimit
    {
        None = 0,
        Minimum = 1,
        Maximum = 2,
    }

    /// <summary>
    /// The prototype's layout() as a pure function (GDD 19.3, plan 4.3). It is evaluated at a fixed reference stage so
    /// gameplay is the same on every device. Units are reference-stage pixels as doubles, copied expression by expression
    /// from the prototype: it has pixel thresholds and a loop speed that depends on the cell size, not on the car size.
    /// Views scale this stage to the real screen.
    /// </summary>
    public sealed class ReferenceLayout
    {
        /// <summary>The stage the golden traces were recorded at (a 390 x 844 phone), in pixels.</summary>
        public const double StageWidth = 390.3999938964844;

        public const double StageHeight = 723.0;

        /// <summary>Yard speed in cells per second; the loop runs at <see cref="LoopSpeedCells"/>.</summary>
        public const double YardSpeedCells = 5.0;

        public const double LoopSpeedFactor = 1.3;

        /// <summary>Loop speed in cells per second, kept unchanged when yard exit speed changes.</summary>
        public const double LoopSpeedCells = 4.2 * LoopSpeedFactor;

        const double PortalAspect = 320.0 / 360.0;
        const double HouseAspect = 480.0 / 345.0;
        const double CellSizeLimit = 60.0;
        const double CarSizeMinimum = 16.0;
        const double CarShareOfCell = 0.8;
        const double LoopFill = 0.92;
        const int SizingPasses = 5;

        // Yard margins around the board, in cells.
        const double Above = 1.5;
        const double Below = 0.8;
        const double Side = 0.68;

        // The loop zone's share of the stage height, and the padding under the yard.
        const double TopShare = 0.31;
        const double YardPadding = 6.0;

        /// <summary>Level the layout was computed for.</summary>
        public string LevelId { get; private set; }

        public int Cap { get; private set; }

        // ---- yard ----

        /// <summary>Yard cell size in pixels.</summary>
        public double Cs { get; private set; }

        /// <summary>Left and top of the board in pixels.</summary>
        public double OriginX { get; private set; }

        public double OriginY { get; private set; }

        /// <summary>The ring of track around the board.</summary>
        public double LaneTop { get; private set; }

        public double LaneBottom { get; private set; }

        public double LaneLeft { get; private set; }

        public double LaneRight { get; private set; }

        /// <summary>Input portal: centre x, width, and the y where trains disappear into it.</summary>
        public double InX { get; private set; }

        public double InWidth { get; private set; }

        public double InMouth { get; private set; }

        // ---- loop ----

        /// <summary>Loop car length in pixels.</summary>
        public double Car { get; private set; }

        public CarSizeLimit CarLimit { get; private set; }

        public double TopHeight { get; private set; }

        public double TrackWidth { get; private set; }

        /// <summary>Radius of the loop ends, left and right x of the straights, top and bottom y.</summary>
        public double R { get; private set; }

        public double X0 { get; private set; }

        public double X1 { get; private set; }

        public double Y0 { get; private set; }

        public double Y1 { get; private set; }

        public double Yc { get; private set; }

        /// <summary>Length of one straight.</summary>
        public double Ls { get; private set; }

        /// <summary>Loop perimeter.</summary>
        public double P { get; private set; }

        /// <summary>Distance along the loop where trains leave for the depot (far right).</summary>
        public double Sw { get; private set; }

        /// <summary>Distance along the loop where the output portal joins it (top straight).</summary>
        public double Se { get; private set; }

        // ---- output portal and house ----

        public double OutX { get; private set; }

        public double OutMouth { get; private set; }

        public double OutRm { get; private set; }

        /// <summary>The x where a depot train is gone: house left edge plus 16% of its width.</summary>
        public double HouseIn { get; private set; }

        // ---- stations: drop points as distances along the loop ----

        public double[] StationTop { get; private set; }

        public double[] StationBottom { get; private set; }
        public double[] StationX { get; private set; }

        public bool PairedTunnels { get; private set; }
        /// <summary>One square on the station board. A platform fits two squares in its row.</summary>
        public double StationTileSize { get; private set; }
        public const int StationGridRows = 2;
        public const int StationGridColumns = 2 * LevelDef.DefaultStations;
        private double LeftYardPortal { get; set; }
        private double RightLoopPortal { get; set; }

        public int PortalFor(TrainDef train)
        {
            if (!PairedTunnels)
                return 0;

            var (dx, _) = train.Direction;
            return dx == 0 ? (CellCentre(train.Cells[0].X, train.Cells[0].Y).X < InX ? 0 : 1) : (dx < 0 ? 0 : 1);
        }

        public double YardPortalX(int portal) => !PairedTunnels ? InX : portal == 0 ? LeftYardPortal : 2 * InX - LeftYardPortal;
        public double LoopPortalX(int portal) => PairedTunnels && portal == 1 ? RightLoopPortal : OutX;
        public double LoopJoin(int portal) => LoopPortalX(portal) + OutRm - X0;

        /// <summary>Samples the station loop by travelled distance, with the top straight running left to right.</summary>
        public Point2 LoopPointAt(double distance)
        {
            var s = (distance % P + P) % P;
            if (s < Ls)
                return new Point2(X0 + s, Y0);

            var turn = Math.PI * R * 0.5;
            var side = PairedTunnels ? StationGridRows * StationTileSize : 0;
            var end = 2 * turn + side;
            s -= Ls;
            if (s < end)
                return LoopEnd(s, X1, Y0, turn, side, 1);
            s -= end;
            if (s < Ls)
                return new Point2(X1 - s, Y1);
            return LoopEnd(s - Ls, X0, Y1, turn, side, -1);
        }

        private Point2 LoopEnd(double distance, double x, double y, double turn, double side, int direction)
        {
            if (distance < turn)
            {
                var angle = distance / R;
                return new Point2(x + direction * R * Math.Sin(angle), y + direction * R * (1 - Math.Cos(angle)));
            }

            distance -= turn;
            if (distance < side)
                return new Point2(x + direction * R, y + direction * (R + distance));

            var endAngle = (distance - side) / R;
            return new Point2(x + direction * R * Math.Cos(endAngle),
                y + direction * (R + side + R * Math.Sin(endAngle)));
        }

        /// <summary>Loop speed in pixels per second.</summary>
        public double LoopSpeed => LoopSpeedCells * Cs;

        /// <summary>Yard speed in pixels per second.</summary>
        public double YardSpeed => YardSpeedCells * Cs;

        /// <summary>The loop speed in car lengths per second (differs by level because it follows the cell size).</summary>
        public double LoopSpeedCarsPerSecond => LoopSpeed / Car;

        /// <summary>Centre of a yard cell in pixels.</summary>
        public (double X, double Y) CellCentre(int x, int y) => (OriginX + (x + 0.5) * Cs, OriginY + (y + 0.5) * Cs);

        /// <summary>
        /// The route a train takes from its engine cell round the yard lane to the input portal (prototype exitRoute).
        /// It ends where the train's tail has just disappeared into the portal.
        /// </summary>
        public Route ExitRoute(TrainDef train)
        {
            var (hx, hy) = CellCentre(train.Cells[0].X, train.Cells[0].Y);
            var portal = PortalFor(train);
            var portalX = YardPortalX(portal);
            var side = (PairedTunnels ? portal == 0 : hx < InX) ? LaneLeft : LaneRight;
            var (dx, dy) = train.Direction;
            var pts = new List<Point2> { new Point2(hx, hy) };
            if (dy < 0)
            {
                pts.Add(new Point2(hx, LaneTop));
            }
            else if (dx < 0)
            {
                pts.Add(new Point2(LaneLeft, hy));
                pts.Add(new Point2(LaneLeft, LaneTop));
            }
            else if (dx > 0)
            {
                pts.Add(new Point2(LaneRight, hy));
                pts.Add(new Point2(LaneRight, LaneTop));
            }
            else
            {
                pts.Add(new Point2(hx, LaneBottom));
                pts.Add(new Point2(side, LaneBottom));
                pts.Add(new Point2(side, LaneTop));
            }

            if (!PairedTunnels || pts[pts.Count - 1].X != portalX)
                pts.Add(new Point2(portalX, LaneTop));
            pts.Add(new Point2(portalX, InMouth - (train.Cells.Count + 0.8) * Cs));
            return Route.Make(pts, Cs * 0.75);
        }

        /// <summary>Distance along an exit route where the train joins the shared input lane and must take turns (prototype mergeAt).</summary>
        public double MergeAt(Route exitRoute, int trainCells) =>
            exitRoute.Length - (LaneTop - (InMouth - (trainCells + 0.8) * Cs));

        /// <summary>
        /// Perimeter ring route into <paramref name="portal"/> for blocked trains lifted onto the yard rail by Treat,
        /// plus the distance along that route where the train lands.
        /// </summary>
        public Route RailEscapeRoute(TrainDef train, int portal, double staggerOffset, out double landingDistance)
        {
            var portalX = YardPortalX(portal);
            var (hx, hy) = CellCentre(train.Cells[0].X, train.Cells[0].Y);
            var nearSide = (PairedTunnels ? portal == 0 : hx < InX) ? LaneLeft : LaneRight;
            var farSide = nearSide == LaneLeft ? LaneRight : LaneLeft;
            var pts = new List<Point2>
            {
                new Point2(farSide, LaneTop),
                new Point2(farSide, LaneBottom),
                new Point2(nearSide, LaneBottom),
                new Point2(nearSide, LaneTop),
            };
            if (!PairedTunnels || Math.Abs(nearSide - portalX) > 1e-6)
                pts.Add(new Point2(portalX, LaneTop));
            var tailInTunnel = LaneTop - (InMouth - (train.Cells.Count + 0.8) * Cs);
            pts.Add(new Point2(portalX, InMouth - (train.Cells.Count + 0.8) * Cs));
            var route = Route.Make(pts, Cs * 0.75);

            var clampedHy = Math.Max(LaneTop + Cs * 0.6, Math.Min(LaneBottom - Cs * 0.4, hy));
            var topLeg = Math.Abs(portalX - nearSide);
            var nearTopDist = route.Length - tailInTunnel - topLeg;
            var desired = nearTopDist - (clampedHy - LaneTop) - Math.Max(0.0, staggerOffset);
            var minDist = (train.Cells.Count - 1) * Cs;
            var maxDist = Math.Max(minDist, route.Length - tailInTunnel - Cs * 0.5);
            landingDistance = Math.Max(minDist, Math.Min(maxDist, desired));
            return route;
        }

        /// <summary>The route from the output portal down onto the loop's top straight (prototype emergeRoute).</summary>
        public Route EmergeRoute(int trainCells, int portal = 0)
        {
            var top = OutMouth - (trainCells + 1) * Car;
            var x = LoopPortalX(portal);
            var pts = new List<Point2> { new Point2(x, top), new Point2(x, Y0 - OutRm) };
            for (var k = 1; k <= 10; k++)
            {
                var a = Math.PI - (Math.PI / 2) * k / 10;
                pts.Add(new Point2(x + OutRm + Math.Cos(a) * OutRm, Y0 - OutRm + Math.Sin(a) * OutRm));
            }

            return Route.Make(pts, 0);
        }

        /// <summary>Computes the layout of a level at the reference stage.</summary>
        public static ReferenceLayout Compute(LevelDef level) => Compute(level, StageWidth, StageHeight);

        public static ReferenceLayout ComputePaired(LevelDef level) => Compute(level, StageWidth, StageHeight, true);

        public static ReferenceLayout Compute(LevelDef level, double stageWidth, double stageHeight) =>
            Compute(level, stageWidth, stageHeight, false);

        private static ReferenceLayout Compute(LevelDef level, double stageWidth, double stageHeight, bool pairedTunnels)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            var l = new ReferenceLayout { LevelId = level.Id, Cap = level.Cap };
            var ch = stageHeight;
            var cw = Math.Min(stageWidth, ch * 0.64);

            var topH = ch * TopShare;
            var cs = Math.Min(
                Math.Min((ch - YardPadding - topH) / (level.H + Above + Below), (cw - 4) / (level.W + 2 * Side)),
                CellSizeLimit);
            var w = level.W * cs;
            var h = level.H * cs;
            var free = (ch - YardPadding - topH) - cs * (level.H + Above + Below);
            var ox = (cw - w) / 2;
            var oy = topH + cs * Above + free / 2;
            var ln = cs * 0.48;

            l.Cs = cs;
            l.OriginX = ox;
            l.OriginY = oy;
            l.LaneTop = oy - ln;
            l.LaneBottom = oy + h + ln;
            l.LaneLeft = ox - ln;
            l.LaneRight = ox + w + ln;
            l.InWidth = cs * 1.05;
            l.InX = cw / 2;
            l.PairedTunnels = pairedTunnels && level.W >= 2;
            l.LeftYardPortal = l.LaneLeft + (cs + (l.LaneRight - l.LaneLeft - cs) / level.W) / 2;
            if (l.PairedTunnels)
                l.InWidth = Math.Min(l.InWidth, (l.YardPortalX(1) - l.YardPortalX(0)) * 0.95);
            l.InMouth = l.LaneTop - cs * 0.35;
            l.TopHeight = topH;

            var matB = Math.Min(34.0, topH * 0.14);

            var cellCounts = new List<int>(level.Trains.Count);
            var maxCarriages = 0;
            for (var i = 0; i < level.Trains.Count; i++)
            {
                var cells = level.Trains[i].Cells.Count;
                cellCounts.Add(cells);
                maxCarriages = Math.Max(maxCarriages, TrainDef.CountCarriages(cells, level.EngineCells));
            }

            var reviveBuffer = pairedTunnels ? Math.Max(3, maxCarriages) : 2;
            var physMax = LoopSizing.MaxPhysicalLength(cellCounts, level.Cap + reviveBuffer, level.EngineCells);
            var lc = 30.0;
            for (var k = 0; k < SizingPasses; k++)
            {
                lc = Math.Max(CarSizeMinimum, Math.Min(cs * CarShareOfCell, Geometry(lc, cw, topH, matB).Per * LoopFill / physMax));
            }

            var g = Geometry(lc, cw, topH, matB);
            l.Car = lc;
            l.CarLimit = lc <= CarSizeMinimum + 0.01 ? CarSizeLimit.Minimum
                : lc >= cs * CarShareOfCell - 0.01 ? CarSizeLimit.Maximum
                : CarSizeLimit.None;
            l.R = g.R;
            l.X0 = g.X0;
            l.X1 = g.X1;
            l.Y0 = g.Y0;
            l.Y1 = g.Y1;
            l.Yc = (g.Y0 + g.Y1) / 2;
            l.Ls = g.Ls;
            l.TrackWidth = g.Tw;
            l.P = 2 * l.Ls + 2 * Math.PI * l.R;
            l.Sw = l.Ls + Math.PI * l.R / 2;

            l.OutRm = g.Rm;
            l.OutMouth = g.OMouth;
            l.OutX = Math.Max(l.X0 + 4, Math.Min(l.X1 - g.Rm - 4, cw * 0.26 - g.Rm));
            l.HouseIn = g.Hx + g.HW * 0.16;

            if (l.PairedTunnels)
            {
                l.BuildSquareStationLoop();
                return l;
            }

            // The reference oval keeps the prototype's station positions and timing.
            var reach = l.R * 0.55;
            var inL = l.X0 - reach;
            var inR = l.X1 + reach;
            const double gap = 8.0;
            var sw = (inR - inL - gap * 2) / LevelDef.DefaultStations;
            l.StationTileSize = (sw + gap) * 0.5;
            l.Se = l.LoopJoin(0);
            l.StationTop = new double[LevelDef.DefaultStations];
            l.StationBottom = new double[LevelDef.DefaultStations];
            l.StationX = new double[LevelDef.DefaultStations];
            for (var i = 0; i < LevelDef.DefaultStations; i++)
            {
                var stX = inL + sw / 2 + i * (sw + gap);
                var sx = Math.Min(l.X1 - 2, Math.Max(l.X0 + 2, stX));
                l.StationX[i] = sx;
                l.StationTop[i] = sx - l.X0;
                l.StationBottom[i] = l.Ls + Math.PI * l.R + (l.X1 - sx);
            }

            return l;
        }

        private void BuildSquareStationLoop()
        {
            var left = X0 - R;
            var right = X1 + R;
            var tile = (right - left) / (StationGridColumns + 1);
            StationTileSize = tile;
            R = tile * 0.5;
            X0 = left + R;
            X1 = right - R;
            Ls = X1 - X0;
            var side = StationGridRows * tile;
            Y0 -= tile * 0.25;
            Y1 = Y0 + side + 2 * R;
            Yc = (Y0 + Y1) * 0.5;
            var end = Math.PI * R + side;
            P = 2 * (Ls + end);
            Sw = Ls + end * 0.5;
            OutRm = R;
            OutMouth = Y0 - R;
            OutX = X0 + R;
            RightLoopPortal = X1 - R;
            Se = LoopJoin(0);
            StationX = new double[LevelDef.DefaultStations];
            StationTop = new double[LevelDef.DefaultStations];
            StationBottom = new double[LevelDef.DefaultStations];
            for (var i = 0; i < StationX.Length; i++)
            {
                var offset = (2 * i + 1) * tile;
                StationX[i] = X0 + offset;
                StationTop[i] = offset;
                StationBottom[i] = 2 * Ls + end - offset;
            }
        }

        struct LoopGeometry
        {
            public double Tw;
            public double OMouth;
            public double Rm;
            public double Y0;
            public double Y1;
            public double R;
            public double HW;
            public double Hx;
            public double X0;
            public double X1;
            public double Ls;
            public double Per;
        }

        // Loop geometry for a given loop-car size (the prototype's geom()).
        static LoopGeometry Geometry(double lc, double cw, double topH, double matB)
        {
            var tw = lc * 0.75;
            var oW = lc * 1.45;
            var oH = oW * PortalAspect;
            var oMouth = 2 + oH * 0.83;
            var rm = lc * 0.6;
            var y0 = oMouth + rm;
            var y1 = topH - matB * 0.55 - tw / 2;
            var r = (y1 - y0) / 2;
            var hH = lc * 2.0;
            var hW = hH * HouseAspect;
            var hx = cw - hW * 0.68;
            var x0 = 8 + matB * 0.45 + tw / 2 + r;
            var x1 = hx - lc * 0.45 - r - tw / 2;
            return new LoopGeometry
            {
                Tw = tw,
                OMouth = oMouth,
                Rm = rm,
                Y0 = y0,
                Y1 = y1,
                R = r,
                HW = hW,
                Hx = hx,
                X0 = x0,
                X1 = x1,
                Ls = x1 - x0,
                Per = 2 * (x1 - x0) + 2 * Math.PI * r,
            };
        }
    }
}
