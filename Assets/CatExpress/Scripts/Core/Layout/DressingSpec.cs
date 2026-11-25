using System;

namespace CatExpress.Core.Layout
{
    /// <summary>Placement settings in stage pixels, with counts per kind and zone.</summary>
    public readonly struct DressingSpec
    {
        public readonly struct KindSpec
        {
            public int PlateauCount { get; }
            public int RidgeCount { get; }
            public int FieldCount { get; }
            public int CliffCount { get; }
            public double Radius { get; }
            public int VariantCount { get; }

            public KindSpec(int plateauCount, int ridgeCount, int fieldCount, double radius, int variantCount,
                int cliffCount = 0)
            {
                if (plateauCount < 0 || ridgeCount < 0 || fieldCount < 0)
                    throw new ArgumentOutOfRangeException(nameof(plateauCount), "Zone counts must be non-negative.");
                if (cliffCount < 0)
                    throw new ArgumentOutOfRangeException(nameof(cliffCount));
                if (!IsFinite(radius) || radius <= 0)
                    throw new ArgumentOutOfRangeException(nameof(radius));
                if (variantCount <= 0)
                    throw new ArgumentOutOfRangeException(nameof(variantCount));

                PlateauCount = plateauCount;
                RidgeCount = ridgeCount;
                FieldCount = fieldCount;
                CliffCount = cliffCount;
                Radius = radius;
                VariantCount = variantCount;
            }

            public int Count(DressZone zone) => zone switch
            {
                DressZone.Plateau => PlateauCount,
                DressZone.Ridge => RidgeCount,
                DressZone.Field => FieldCount,
                DressZone.Cliff => CliffCount,
                _ => throw new ArgumentOutOfRangeException(nameof(zone)),
            };
        }

        public uint Seed { get; }
        public PlateauLayout.Rect FieldBounds { get; }
        /// <summary>Horizontal run of the terrain's side slopes, in stage pixels.</summary>
        public double SideSlope { get; }
        /// <summary>Additional gap between the edges of two item footprints.</summary>
        public double MinSpacing { get; }
        public double Clearance { get; }
        public double MinScale { get; }
        public double MaxScale { get; }
        public int AttemptsPerItem { get; }
        /// <summary>Extra band depth toward the yard from each slope edge, in stage pixels.</summary>
        public double CliffApron { get; }
        /// <summary>Back wall band depth behind the output mouths, in stage pixels.</summary>
        public double CliffWallDepth { get; }
        private readonly KindSpec tree;
        private readonly KindSpec bush;
        private readonly KindSpec rock;
        private readonly KindSpec grass;
        private readonly KindSpec flower;

        public DressingSpec(uint seed, PlateauLayout.Rect fieldBounds, double sideSlope,
            double minSpacing, double clearance, double minScale, double maxScale, int attemptsPerItem,
            KindSpec tree, KindSpec bush, KindSpec rock, KindSpec grass, KindSpec flower,
            double cliffApron = 0, double cliffWallDepth = 0)
        {
            if (!IsFinite(fieldBounds.MaxX - fieldBounds.MinX) || fieldBounds.MaxX <= fieldBounds.MinX ||
                !IsFinite(fieldBounds.MaxY - fieldBounds.MinY) || fieldBounds.MaxY <= fieldBounds.MinY)
                throw new ArgumentOutOfRangeException(nameof(fieldBounds));
            if (!IsFinite(sideSlope) || sideSlope < 0)
                throw new ArgumentOutOfRangeException(nameof(sideSlope));
            if (!IsFinite(minSpacing) || minSpacing < 0)
                throw new ArgumentOutOfRangeException(nameof(minSpacing));
            if (!IsFinite(clearance) || clearance < 0)
                throw new ArgumentOutOfRangeException(nameof(clearance));
            if (!IsFinite(minScale) || !IsFinite(maxScale) || minScale <= 0 || maxScale < minScale)
                throw new ArgumentOutOfRangeException(nameof(minScale), "Scale must be a finite positive range.");
            if (attemptsPerItem <= 0)
                throw new ArgumentOutOfRangeException(nameof(attemptsPerItem));
            if (!IsFinite(cliffApron) || cliffApron < 0)
                throw new ArgumentOutOfRangeException(nameof(cliffApron));
            if (!IsFinite(cliffWallDepth) || cliffWallDepth < 0)
                throw new ArgumentOutOfRangeException(nameof(cliffWallDepth));

            Seed = seed;
            FieldBounds = fieldBounds;
            SideSlope = sideSlope;
            MinSpacing = minSpacing;
            Clearance = clearance;
            MinScale = minScale;
            MaxScale = maxScale;
            AttemptsPerItem = attemptsPerItem;
            CliffApron = cliffApron;
            CliffWallDepth = cliffWallDepth;
            this.tree = tree;
            this.bush = bush;
            this.rock = rock;
            this.grass = grass;
            this.flower = flower;
        }

        public KindSpec For(DressKind kind) => kind switch
        {
            DressKind.Tree => tree,
            DressKind.Bush => bush,
            DressKind.Rock => rock,
            DressKind.Grass => grass,
            DressKind.Flower => flower,
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
