using CatExpress.Core.Layout;
using CatExpress.Game;
using NUnit.Framework;
using UnityEditor;

namespace CatExpress.Tests
{
    public sealed class StageMapTests
    {
        private const double CentreX = 195.2;
        private const double CentreY = 102;
        private const double Width = 275;
        private const double YardTop = 280;
        private const double MinBlend = 14;
        private const double Tolerance = 0.0001;

        private static StageMap Build(ReferenceLayout layout)
        {
            var start = layout.Y1 + layout.StationTileSize * 0.5;
            return new StageMap(layout, start, start + 22, CentreX, CentreY, Width, YardTop, MinBlend);
        }

        private static ReferenceLayout[] Layouts()
        {
            var database = AssetDatabase.LoadAssetAtPath<LevelDatabase>("Assets/CatExpress/Data/LevelDatabase.asset");
            var layouts = new ReferenceLayout[database.Count];
            for (var i = 0; i < layouts.Length; i++)
                layouts[i] = ReferenceLayout.ComputePaired(database.Load(i).Def);

            return layouts;
        }

        [Test]
        public void EveryLevelsLoopLandsOnTheSameRectangle()
        {
            foreach (var layout in Layouts())
            {
                var map = Build(layout);
                var left = map.Loop.X(layout.X0 - layout.R);
                var right = map.Loop.X(layout.X1 + layout.R);
                var top = map.Loop.Y(layout.Y0);
                var bottom = map.Loop.Y(layout.Y1);
                Assert.That(right - left, Is.EqualTo(Width).Within(Tolerance), layout.LevelId);
                Assert.That((left + right) * 0.5, Is.EqualTo(CentreX).Within(Tolerance), layout.LevelId);
                Assert.That((top + bottom) * 0.5, Is.EqualTo(CentreY).Within(Tolerance), layout.LevelId);
                Assert.That(bottom - top, Is.EqualTo(Width * 3 / 7).Within(0.5), layout.LevelId);
            }
        }

        [Test]
        public void EveryLevelsYardTopLandsOnTheSameLineAndTheArchMouthsNearlyDo()
        {
            foreach (var layout in Layouts())
            {
                var map = Build(layout);
                Assert.That(map.Yard.Y(layout.LaneTop), Is.EqualTo(YardTop).Within(Tolerance), layout.LevelId);
                Assert.That(map.Yard.Y(layout.InMouth), Is.EqualTo(YardTop - 21).Within(3), layout.LevelId);
                Assert.That(map.Yard.X(layout.InX), Is.EqualTo(layout.InX).Within(Tolerance), layout.LevelId);
                Assert.That(map.Yard.Scale, Is.EqualTo(1).Within(Tolerance), layout.LevelId);
                Assert.That(map.YardStageY(map.Yard.Y(layout.InMouth)), Is.EqualTo(layout.InMouth).Within(Tolerance), layout.LevelId);
            }
        }

        [Test]
        public void TheRampBlendIsContinuousAndNeverFoldsBack()
        {
            foreach (var layout in Layouts())
            {
                var map = Build(layout);
                Assert.That(map.BlendDepth, Is.GreaterThanOrEqualTo(MinBlend - Tolerance), layout.LevelId);
                map.Map(100, map.BlendStartY, out var startX, out var startY);
                Assert.That(startY, Is.EqualTo(map.Loop.Y(map.BlendStartY)).Within(Tolerance), layout.LevelId);
                Assert.That(startX, Is.EqualTo(map.Loop.X(100)).Within(Tolerance), layout.LevelId);
                map.Map(100, map.BlendEndY, out var endX, out var endY);
                Assert.That(endY, Is.EqualTo(map.Yard.Y(map.BlendEndY)).Within(Tolerance), layout.LevelId);
                Assert.That(endX, Is.EqualTo(map.Yard.X(100)).Within(Tolerance), layout.LevelId);

                var previous = double.NegativeInfinity;
                for (var y = -50.0; y <= 723; y += 1)
                {
                    map.Map(100, y, out _, out var mapped);
                    Assert.That(mapped, Is.GreaterThan(previous), $"{layout.LevelId} at stage row {y}");
                    previous = mapped;
                }
            }
        }

        [Test]
        public void SizesFollowTheZoneAndHeightsOnlyGrowAboveThePlateauTop()
        {
            var layout = Layouts()[0];
            var map = Build(layout);
            Assert.That(map.ScaleAt(map.BlendStartY - 10), Is.EqualTo(map.Loop.Scale).Within(Tolerance));
            Assert.That(map.ScaleAt(map.BlendEndY + 10), Is.EqualTo(1).Within(Tolerance));
            Assert.That(map.HeightAt(0.3, 0.5, map.BlendStartY - 10), Is.EqualTo(0.3).Within(Tolerance));
            Assert.That(map.HeightAt(1.5, 0.5, map.BlendStartY - 10), Is.EqualTo(0.5 + map.Loop.Scale).Within(Tolerance));
            Assert.That(map.HeightAt(1.5, 0.5, map.BlendEndY + 10), Is.EqualTo(1.5).Within(Tolerance));
        }
    }
}
