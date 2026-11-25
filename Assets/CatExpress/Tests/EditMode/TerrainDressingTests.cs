using System;
using System.Collections.Generic;
using System.Linq;
using CatExpress.Core.Layout;
using NUnit.Framework;
using Rect = CatExpress.Core.Layout.PlateauLayout.Rect;

namespace CatExpress.Tests
{
    public class TerrainDressingTests
    {
        private static readonly DressingSpec Spec = new DressingSpec(4721u,
            new Rect(-45, -85, ReferenceLayout.StageWidth + 45, ReferenceLayout.StageHeight + 35),
            sideSlope: 56, minSpacing: 2, clearance: 1, minScale: 0.8, maxScale: 1.2, attemptsPerItem: 96,
            tree: new DressingSpec.KindSpec(0, 4, 8, 9, 3),
            bush: new DressingSpec.KindSpec(1, 5, 8, 4, 3),
            rock: new DressingSpec.KindSpec(1, 5, 6, 3, 2),
            grass: new DressingSpec.KindSpec(5, 8, 12, 1, 4),
            flower: new DressingSpec.KindSpec(4, 5, 12, 1, 3));

        [Test]
        public void Gdd_19_3_PlaylistDressingIsDeterministicAndClear()
        {
            var levels = 0;
            foreach (var document in TestLevels.ProductionLevels())
            {
                levels++;
                var layout = ReferenceLayout.ComputePaired(document.Def);
                var plateau = MakePlateau(layout);
                var items = TerrainDressing.Place(layout, plateau, Spec);
                CollectionAssert.AreEqual(items, TerrainDressing.Place(layout, plateau, Spec), document.Id);
                CheckPlacement(layout, plateau, Spec, items, document.Id);
                var populatedZones = new HashSet<DressZone>();
                foreach (var item in items)
                    populatedZones.Add(item.Zone);
                CollectionAssert.AreEquivalent(new[] { DressZone.Plateau, DressZone.Ridge, DressZone.Field },
                    populatedZones, document.Id);
            }

            Assert.Greater(levels, 0, "Playlist is empty.");
        }

        [Test]
        public void Gdd_19_3_LevelIdChangesDressingForIdenticalGeometry()
        {
            var level = TestLevels.SampleLevel();
            var first = ReferenceLayout.ComputePaired(level);
            level.Id = "lvl-9004";
            var second = ReferenceLayout.ComputePaired(level);
            var plateau = MakePlateau(first);
            var firstItems = TerrainDressing.Place(first, plateau, Spec);
            var secondItems = TerrainDressing.Place(second, plateau, Spec);
            Assert.IsNotEmpty(firstItems);
            Assert.IsNotEmpty(secondItems);
            CollectionAssert.AreNotEqual(firstItems, secondItems);
        }

        [Test]
        public void Gdd_19_3_PlaylistCliffDressingIsDeterministicAndClear()
        {
            var cliffSpec = new DressingSpec(Spec.Seed, Spec.FieldBounds, Spec.SideSlope, Spec.MinSpacing,
                Spec.Clearance, Spec.MinScale, Spec.MaxScale, Spec.AttemptsPerItem,
                Spec.For(DressKind.Tree), CliffRule(DressKind.Bush, 4), CliffRule(DressKind.Rock, 5),
                CliffRule(DressKind.Grass, 10), Spec.For(DressKind.Flower), cliffApron: 12, cliffWallDepth: 22);
            var levels = 0;
            foreach (var document in TestLevels.ProductionLevels())
            {
                levels++;
                var layout = ReferenceLayout.ComputePaired(document.Def);
                var plateau = MakePlateau(layout);
                var baseline = TerrainDressing.Place(layout, plateau, Spec);
                var items = TerrainDressing.Place(layout, plateau, cliffSpec);
                CollectionAssert.AreEqual(items, TerrainDressing.Place(layout, plateau, cliffSpec), document.Id);
                CollectionAssert.AreEqual(baseline, items.Take(baseline.Count), document.Id);
                Assert.Greater(items.Count, baseline.Count, document.Id + " has no cliff items.");
                Assert.IsTrue(items.Skip(baseline.Count).All(item => item.Zone == DressZone.Cliff), document.Id);
                CheckPlacement(layout, plateau, cliffSpec, items, document.Id);
            }

            Assert.Greater(levels, 0, "Playlist is empty.");
        }

        private static DressingSpec.KindSpec CliffRule(DressKind kind, int count)
        {
            var rule = Spec.For(kind);
            return new DressingSpec.KindSpec(rule.PlateauCount, rule.RidgeCount, rule.FieldCount,
                rule.Radius, rule.VariantCount, cliffCount: count);
        }

        private static PlateauLayout MakePlateau(ReferenceLayout layout)
        {
            var yardDepth = layout.Cs * (0.84 * 0.65 + 0.7) * 0.8;
            var outputDepth = layout.Car * (0.84 * 0.65 + 0.7);
            var spec = new PlateauSpec(0.5, 100, 0.01, 0, 5, 20, yardDepth,
                layout.InWidth * 1.30 * 0.5, outputDepth, layout.Car * 1.8, layout.Car * 1.8);
            return new PlateauLayout(layout, spec);
        }

        private static void CheckPlacement(ReferenceLayout layout, PlateauLayout plateau, DressingSpec spec,
            IReadOnlyList<DressItem> items, string levelId)
        {
            var back = plateau.BackHillside;
            var ridge = new Rect(back.MinX - spec.SideSlope, back.MinY, back.MaxX + spec.SideSlope, back.MaxY);
            var footprint = new Rect(ridge.MinX, ridge.MinY, ridge.MaxX, plateau.Ramp.MaxY);
            var top = plateau.FlatTop;
            var frontCliff = new Rect(top.MinX, plateau.Ramp.MinY, top.MaxX, plateau.Ramp.MaxY + spec.CliffApron);
            var backCliff = new Rect(top.MinX, layout.OutMouth - spec.CliffWallDepth, top.MaxX,
                layout.OutMouth + spec.CliffApron);
            var counts = new Dictionary<(DressKind, DressZone), int>();

            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var label = $"{levelId} item {i} ({item.Kind}, {item.Zone})";
                var rule = spec.For(item.Kind);
                var key = (item.Kind, item.Zone);
                counts.TryGetValue(key, out var previous);
                counts[key] = previous + 1;
                Assert.LessOrEqual(counts[key], rule.Count(item.Zone), label);
                Assert.That(item.Scale, Is.InRange(spec.MinScale, spec.MaxScale), label);
                Assert.AreEqual(rule.Radius * item.Scale, item.Radius, label);
                Assert.That(item.YawDegrees, Is.GreaterThanOrEqualTo(0).And.LessThan(360), label);
                Assert.That(item.Variant, Is.GreaterThanOrEqualTo(0).And.LessThan(rule.VariantCount), label);

                AssertInside(item, spec.FieldBounds, label);
                switch (item.Zone)
                {
                    case DressZone.Plateau:
                        AssertInside(item, plateau.FlatTop, label);
                        break;
                    case DressZone.Ridge:
                        AssertInside(item, ridge, label);
                        break;
                    case DressZone.Field:
                        AssertOutside(item, footprint, spec.Clearance, label);
                        break;
                    case DressZone.Cliff:
                        Assert.IsTrue(IsInside(item, frontCliff) || IsInside(item, backCliff),
                            label + " is outside both cliff bands.");
                        break;
                    default:
                        Assert.Fail(label + " has an unknown zone.");
                        break;
                }

                foreach (var keepOut in plateau.KeepOuts)
                    AssertOutside(item, keepOut, spec.Clearance, label);

                for (var j = 0; j < i; j++)
                {
                    var other = items[j];
                    var dx = item.X - other.X;
                    var dy = item.Y - other.Y;
                    Assert.GreaterOrEqual(Math.Sqrt(dx * dx + dy * dy) + 1e-9,
                        item.Radius + other.Radius + spec.MinSpacing, label + $" overlaps item {j}.");
                }
            }
        }

        private static void AssertInside(DressItem item, Rect bounds, string label)
        {
            Assert.That(item.X, Is.InRange(bounds.MinX + item.Radius - 1e-9,
                bounds.MaxX - item.Radius + 1e-9), label);
            Assert.That(item.Y, Is.InRange(bounds.MinY + item.Radius - 1e-9,
                bounds.MaxY - item.Radius + 1e-9), label);
        }

        private static bool IsInside(DressItem item, Rect bounds) =>
            item.X - item.Radius >= bounds.MinX - 1e-9 && item.X + item.Radius <= bounds.MaxX + 1e-9 &&
            item.Y - item.Radius >= bounds.MinY - 1e-9 && item.Y + item.Radius <= bounds.MaxY + 1e-9;

        private static void AssertOutside(DressItem item, Rect bounds, double clearance, string label)
        {
            var nearestX = Math.Max(bounds.MinX, Math.Min(bounds.MaxX, item.X));
            var nearestY = Math.Max(bounds.MinY, Math.Min(bounds.MaxY, item.Y));
            var dx = item.X - nearestX;
            var dy = item.Y - nearestY;
            Assert.GreaterOrEqual(Math.Sqrt(dx * dx + dy * dy) + 1e-9, item.Radius + clearance, label);
        }
    }
}
