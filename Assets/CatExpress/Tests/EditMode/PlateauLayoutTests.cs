using System;
using CatExpress.Core.Layout;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public class PlateauLayoutTests
    {
        [Test]
        public void Gdd_19_3_PlaylistPlateausHaveClearRamps()
        {
            var minimum = double.PositiveInfinity;
            var tightest = "";
            foreach (var document in TestLevels.ProductionLevels())
            {
                var l = ReferenceLayout.ComputePaired(document.Def);
                // BoardView: 0.84 interior cars, 0.65 paired depth, 0.7 overhang, 0.8 yard length.
                var yardDepth = l.Cs * (0.84 * 0.65 + 0.7) * 0.8;
                var outputDepth = l.Car * (0.84 * 0.65 + 0.7);
                var spec = new PlateauSpec(0.5, 100, 0.01, 0, 5, 20, yardDepth,
                    l.InWidth * 1.30 * 0.5, outputDepth, l.Car * 1.8, l.Car * 1.8);
                var p = new PlateauLayout(l, spec);
                Assert.IsTrue(p.IsValid, document.Id + " has no usable ramp");
                Assert.Greater(p.RampDepth, 0, document.Id);
                Assert.LessOrEqual(p.Ramp.MaxY, l.InMouth - yardDepth + 1e-9, document.Id);
                Assert.LessOrEqual(p.Ramp.MaxY, l.LaneTop - l.Cs * 0.5 + 1e-9, document.Id);
                Assert.LessOrEqual(p.Ramp.MaxY, p.YardGrid.MinY + 1e-9, document.Id);
                Assert.LessOrEqual(p.FlatTop.MinX, l.X0 - l.R - l.StationTileSize * 0.5);
                Assert.GreaterOrEqual(p.FlatTop.MaxX, l.X1 + l.R + l.StationTileSize * 0.5);
                Assert.GreaterOrEqual(p.FlatTop.MaxY, l.Y1 + l.StationTileSize * 0.5);
                foreach (var x in l.StationX)
                    Assert.IsTrue(x >= p.FlatTop.MinX && x <= p.FlatTop.MaxX);
                Assert.IsTrue(p.Depot.MinX >= p.FlatTop.MinX && p.Depot.MaxX <= p.FlatTop.MaxX);
                Assert.IsTrue(p.Depot.MinY >= p.FlatTop.MinY && p.Depot.MaxY <= p.FlatTop.MaxY);
                Assert.LessOrEqual(p.BackHillside.MaxY, l.OutMouth + 1e-9);
                Assert.AreEqual(0, p.HeightAt(l.InMouth), 1e-9);
                Assert.AreEqual(spec.Height, p.HeightAt(l.Yc), 1e-9);
                Assert.AreEqual(spec.Height, p.HeightAt(p.Ramp.MinY), 1e-9);
                Assert.GreaterOrEqual(p.HeightAt((p.Ramp.MinY + p.Ramp.MaxY) * 0.5), p.HeightAt(p.Ramp.MaxY));
                Assert.LessOrEqual(p.KeepOuts[0].MaxY, p.KeepOuts[1].MinY);
                Assert.LessOrEqual(p.KeepOuts[5].MaxY, p.KeepOuts[6].MinY);
                if (p.RampDepth < minimum) { minimum = p.RampDepth; tightest = document.Id; }
            }
            Assert.IsFalse(double.IsPositiveInfinity(minimum), "Playlist is empty");
            TestContext.WriteLine("Tightest ramp: {0}, {1:F3} stage px, {2:F5} world units",
                tightest, minimum, minimum * 0.01);
        }
    }
}
