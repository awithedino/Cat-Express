using System.Linq;
using CatExpress.Core.Layout;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public class ReferenceLayoutTests
    {
        [Test]
        public void LoopSizing_Knapsack_PicksTheLongestSetThatFitsTheCapacity()
        {
            // Trains of 4 and 3 cells: 2 and 1 carriages, 5.6 and 4.6 cars of track.
            var cells = new[] { 4, 3 };
            Assert.AreEqual(5.6 + 1.0, LoopSizing.MaxPhysicalLength(cells, 2, 2), 1e-9);
            Assert.AreEqual(5.6 + 4.6 + 1.0, LoopSizing.MaxPhysicalLength(cells, 3, 2), 1e-9);
            Assert.AreEqual(1.0, LoopSizing.MaxPhysicalLength(cells, 0, 2), 1e-9);
        }

        [Test]
        public void LoopSizing_NoTrains_LeavesOnlyTheSpareCar()
        {
            Assert.AreEqual(1.0, LoopSizing.MaxPhysicalLength(new int[0], 5, 2), 1e-9);
        }

        [Test]
        public void LoopSizing_EachTrainIsUsedOnce()
        {
            // One train with one carriage cannot be counted twice, even with room for two carriages.
            Assert.AreEqual(4.6 + 1.0, LoopSizing.MaxPhysicalLength(new[] { 3 }, 2, 2), 1e-9);
        }

        [Test]
        public void Route_WalksByDistanceAndClampsAtTheEnds()
        {
            var pts = new[] { new Point2(0, 0), new Point2(10, 0), new Point2(10, 10) };
            var straight = Route.Make(pts, 0);
            Assert.AreEqual(20.0, straight.Length, 1e-9);
            Assert.AreEqual(5.0, straight.PointAt(5).X, 1e-9);
            Assert.AreEqual(10.0, straight.PointAt(15).X, 1e-9);
            Assert.AreEqual(5.0, straight.PointAt(15).Y, 1e-9);
            Assert.AreEqual(10.0, straight.PointAt(99).Y, 1e-9);
            Assert.AreEqual(0.0, straight.PointAt(-3).X, 1e-9);

            var rounded = Route.Make(pts, 4);
            Assert.Less(rounded.Length, 20.0, "a rounded corner is shorter than a sharp one");
            Assert.Greater(rounded.Length, 18.0);
        }

        [Test]
        public void Reference_IsDeterministic()
        {
            var level = TestLevels.ProductionLevels().Last().Def;
            var a = ReferenceLayout.ComputePaired(level);
            var b = ReferenceLayout.ComputePaired(level);
            Assert.AreEqual(a.Car, b.Car, 0.0);
            Assert.AreEqual(a.P, b.P, 0.0);
            CollectionAssert.AreEqual(a.StationTop, b.StationTop);
            CollectionAssert.AreEqual(a.StationBottom, b.StationBottom);
        }

        [Test]
        public void PairedLayout_DropPointsAndPortalJoinsLieOnTheLoop()
        {
            foreach (var document in TestLevels.ProductionLevels())
            {
                var layout = ReferenceLayout.ComputePaired(document.Def);
                Assert.That(layout.LoopJoin(0), Is.InRange(0.0, layout.Ls), document.Id);
                Assert.That(layout.LoopJoin(1), Is.InRange(layout.LoopJoin(0), layout.Ls), document.Id);
                for (var i = 0; i < layout.StationTop.Length; i++)
                {
                    Assert.That(layout.StationTop[i], Is.InRange(0.0, layout.Ls), document.Id + " top drop " + i);
                    Assert.That(layout.StationBottom[i], Is.InRange(layout.Ls + System.Math.PI * layout.R, layout.P),
                        document.Id + " bottom drop " + i);
                }
            }
        }
    }
}
