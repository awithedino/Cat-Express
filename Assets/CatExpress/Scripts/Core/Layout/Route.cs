using System;
using System.Collections.Generic;

namespace CatExpress.Core.Layout
{
    /// <summary>A point in reference-stage pixels.</summary>
    public readonly struct Point2
    {
        public readonly double X;
        public readonly double Y;

        public Point2(double x, double y)
        {
            X = x;
            Y = y;
        }

        public override string ToString() => "(" + X + ", " + Y + ")";
    }

    /// <summary>
    /// A polyline with rounded corners, walked by distance (prototype makeRoute and routeAt).
    /// The simulation only needs the length; views use <see cref="PointAt"/> to place a train.
    /// </summary>
    public sealed class Route
    {
        const int CornerSteps = 8;

        public IReadOnlyList<Point2> Points { get; }

        public IReadOnlyList<double> Cumulative { get; }

        public double Length { get; }

        Route(List<Point2> points, List<double> cumulative)
        {
            Points = points;
            Cumulative = cumulative;
            Length = cumulative[cumulative.Count - 1];
        }

        static double Dist(Point2 a, Point2 b)
        {
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Builds a route through <paramref name="pts"/>, rounding each corner with a quadratic curve of radius up to <paramref name="radius"/>.</summary>
        public static Route Make(IReadOnlyList<Point2> pts, double radius)
        {
            var output = new List<Point2> { pts[0] };
            for (var i = 1; i < pts.Count - 1; i++)
            {
                var a = pts[i - 1];
                var b = pts[i];
                var c = pts[i + 1];
                var l1 = Dist(a, b);
                var l2 = Dist(b, c);
                var rr = Math.Min(radius, Math.Min(l1 / 2, l2 / 2));
                if (rr < 1)
                {
                    output.Add(b);
                    continue;
                }

                var p = new Point2(b.X + (a.X - b.X) / l1 * rr, b.Y + (a.Y - b.Y) / l1 * rr);
                var q = new Point2(b.X + (c.X - b.X) / l2 * rr, b.Y + (c.Y - b.Y) / l2 * rr);
                for (var k = 0; k <= CornerSteps; k++)
                {
                    double u = (double)k / CornerSteps;
                    var m = 1 - u;
                    output.Add(new Point2(
                        m * m * p.X + 2 * m * u * b.X + u * u * q.X,
                        m * m * p.Y + 2 * m * u * b.Y + u * u * q.Y));
                }
            }

            output.Add(pts[pts.Count - 1]);
            var cum = new List<double> { 0 };
            for (var i = 1; i < output.Count; i++)
            {
                cum.Add(cum[i - 1] + Dist(output[i - 1], output[i]));
            }

            return new Route(output, cum);
        }

        /// <summary>The point at distance <paramref name="d"/> along the route, clamped to its ends.</summary>
        public Point2 PointAt(double d)
        {
            d = Math.Max(0, Math.Min(Length, d));
            var i = 1;
            while (i < Cumulative.Count - 1 && Cumulative[i] < d)
            {
                i++;
            }

            var a = Points[i - 1];
            var b = Points[i];
            var seg = Cumulative[i] - Cumulative[i - 1];
            if (seg == 0)
            {
                seg = 1;
            }

            var f = (d - Cumulative[i - 1]) / seg;
            return new Point2(a.X + (b.X - a.X) * f, a.Y + (b.Y - a.Y) * f);
        }
    }
}
