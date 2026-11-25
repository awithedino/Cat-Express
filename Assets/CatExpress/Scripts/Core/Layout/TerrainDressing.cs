using System;
using System.Collections.Generic;
using System.Text;
using Rect = CatExpress.Core.Layout.PlateauLayout.Rect;

namespace CatExpress.Core.Layout
{
    public enum DressKind { Tree = 0, Bush = 1, Rock = 2, Grass = 3, Flower = 4 }

    public enum DressZone { Plateau = 0, Ridge = 1, Field = 2, Cliff = 3 }

    public readonly struct DressItem
    {
        public DressKind Kind { get; }
        public DressZone Zone { get; }
        public double X { get; }
        public double Y { get; }
        /// <summary>Footprint radius after scaling, in stage pixels.</summary>
        public double Radius { get; }
        public double YawDegrees { get; }
        public double Scale { get; }
        public int Variant { get; }

        public DressItem(DressKind kind, DressZone zone, double x, double y, double radius,
            double yawDegrees, double scale, int variant)
        {
            Kind = kind;
            Zone = zone;
            X = x;
            Y = y;
            Radius = radius;
            YawDegrees = yawDegrees;
            Scale = scale;
            Variant = variant;
        }
    }

    /// <summary>Scatters dressing in stage space without changing the simulation layout.</summary>
    public static class TerrainDressing
    {
        public static IReadOnlyList<DressItem> Place(ReferenceLayout layout, PlateauLayout plateau, DressingSpec spec)
        {
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            if (plateau == null) throw new ArgumentNullException(nameof(plateau));
            if (spec.AttemptsPerItem <= 0) throw new ArgumentException("A dressing spec is required.", nameof(spec));

            var rng = new RandomStream(LevelHash(layout.LevelId) ^ spec.Seed);
            var field = spec.FieldBounds;
            var top = plateau.FlatTop;
            var back = plateau.BackHillside;
            var ridge = new Rect(back.MinX - spec.SideSlope, back.MinY, back.MaxX + spec.SideSlope, back.MaxY);
            var footprint = new Rect(ridge.MinX, ridge.MinY, ridge.MaxX, plateau.Ramp.MaxY);
            var items = new List<DressItem>();

            var kinds = Enum.GetValues(typeof(DressKind));
            foreach (DressKind kind in kinds)
            {
                Scatter(kind, DressZone.Plateau, top);
                Scatter(kind, DressZone.Ridge, ridge);
                Scatter(kind, DressZone.Field, field);
            }

            var frontCliff = new Rect(top.MinX, plateau.Ramp.MinY, top.MaxX, plateau.Ramp.MaxY + spec.CliffApron);
            var backCliff = new Rect(top.MinX, layout.OutMouth - spec.CliffWallDepth, top.MaxX,
                layout.OutMouth + spec.CliffApron);
            foreach (DressKind kind in kinds)
                Scatter(kind, DressZone.Cliff, frontCliff, backCliff);

            return items.AsReadOnly();

            void Scatter(DressKind kind, DressZone zone, Rect bounds, Rect? alternateBounds = null)
            {
                var rule = spec.For(kind);
                var count = rule.Count(zone);
                if (count == 0)
                    return;

                var primary = Intersect(bounds, field);
                var alternate = alternateBounds.HasValue ? Intersect(alternateBounds.Value, field) : default;
                var biased = (zone == DressZone.Ridge || zone == DressZone.Field) &&
                    (kind == DressKind.Tree || kind == DressKind.Rock);
                for (var i = 0; i < count; i++)
                {
                    var scale = spec.MinScale + (spec.MaxScale - spec.MinScale) * rng.NextUnit();
                    var radius = rule.Radius * scale;
                    var fitsPrimary = CanFit(primary, radius);
                    var fitsAlternate = alternateBounds.HasValue && CanFit(alternate, radius);
                    if (!fitsPrimary && !fitsAlternate)
                        continue;

                    var bestScore = double.PositiveInfinity;
                    var bestX = 0.0;
                    var bestY = 0.0;
                    for (var trial = 0; trial < spec.AttemptsPerItem; trial++)
                    {
                        var search = fitsPrimary && (!fitsAlternate || rng.NextUnit() < 0.5) ? primary : alternate;
                        var x = search.MinX + radius + (search.MaxX - search.MinX - 2 * radius) * rng.NextUnit();
                        var y = search.MinY + radius + (search.MaxY - search.MinY - 2 * radius) * rng.NextUnit();
                        var buffer = radius + spec.Clearance;
                        if (zone == DressZone.Field && Intersects(footprint, x, y, buffer))
                            continue;
                        if (!IsClear(x, y, radius, spec, plateau.KeepOuts, items))
                            continue;

                        var score = biased ? Preference(kind, zone, x, y, field, ridge, footprint, top) : 0;
                        if (score >= bestScore)
                            continue;
                        bestScore = score;
                        bestX = x;
                        bestY = y;
                        if (!biased)
                            break;
                    }

                    if (bestScore < double.PositiveInfinity)
                        items.Add(new DressItem(kind, zone, bestX, bestY, radius, rng.NextUnit() * 360,
                            scale, (int)(rng.NextUnit() * rule.VariantCount)));
                }
            }
        }

        private static bool CanFit(Rect bounds, double radius) =>
            bounds.MaxX - bounds.MinX >= 2 * radius && bounds.MaxY - bounds.MinY >= 2 * radius;

        private static double Preference(DressKind kind, DressZone zone, double x, double y,
            Rect field, Rect ridge, Rect footprint, Rect top)
        {
            if (kind == DressKind.Tree)
            {
                if (zone == DressZone.Field)
                    return Math.Min(Math.Min(x - field.MinX, field.MaxX - x),
                        Math.Min(y - field.MinY, field.MaxY - y));
                return Math.Max(0, Math.Max(top.MinX - x, x - top.MaxX)) +
                    Math.Abs(y - (ridge.MinY + ridge.MaxY) * 0.5);
            }

            if (zone == DressZone.Field)
                return DistanceSquared(footprint, x, y);
            return Math.Min(y - ridge.MinY, Math.Min(x - ridge.MinX, ridge.MaxX - x));
        }

        private static bool IsClear(double x, double y, double radius, DressingSpec spec,
            IReadOnlyList<Rect> keepOuts, List<DressItem> items)
        {
            foreach (var rect in keepOuts)
                if (Intersects(rect, x, y, radius + spec.Clearance))
                    return false;

            foreach (var item in items)
            {
                var dx = x - item.X;
                var dy = y - item.Y;
                var gap = radius + item.Radius + spec.MinSpacing;
                if (dx * dx + dy * dy < gap * gap)
                    return false;
            }

            return true;
        }

        private static Rect Intersect(Rect a, Rect b) => new Rect(Math.Max(a.MinX, b.MinX), Math.Max(a.MinY, b.MinY),
            Math.Min(a.MaxX, b.MaxX), Math.Min(a.MaxY, b.MaxY));

        private static bool Intersects(Rect rect, double x, double y, double radius) =>
            DistanceSquared(rect, x, y) < radius * radius;

        private static double DistanceSquared(Rect rect, double x, double y)
        {
            var dx = x - Math.Min(Math.Max(x, rect.MinX), rect.MaxX);
            var dy = y - Math.Min(Math.Max(y, rect.MinY), rect.MaxY);
            return dx * dx + dy * dy;
        }

        private static uint LevelHash(string levelId)
        {
            unchecked
            {
                var hash = 2166136261u;
                foreach (var value in Encoding.UTF8.GetBytes(levelId ?? string.Empty))
                    hash = (hash ^ value) * 16777619u;
                return hash;
            }
        }

        private struct RandomStream
        {
            private uint state;

            public RandomStream(uint seed) => state = seed != 0 ? seed : 0x6D2B79F5u;

            public double NextUnit()
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return state / 4294967296.0;
            }
        }
    }
}
