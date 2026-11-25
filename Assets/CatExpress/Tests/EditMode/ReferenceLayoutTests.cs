using System.Collections.Generic;
using System.IO;
using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using CatExpress.Levels;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace CatExpress.Tests
{
    /// <summary>GDD 19.3 and plan 4.3: the reference layout and loop sizing against the prototype's own numbers.</summary>
    public class ReferenceLayoutTests
    {
        // reference-layout.json rounds to 2 decimals (3 for carOverCs), so half a unit of the last place is allowed.
        const double Tol2 = 0.0051;
        const double Tol3 = 0.00051;

        static string GoldenPath(string file) =>
            Path.Combine(Application.dataPath, "CatExpress", "Data", "Levels", "Golden", file);

        static LevelDef LoadLevel(int number)
        {
            var path = Path.Combine(TestLevels.PrototypeDir, "lvl-" + number.ToString("0000") + ".json");
            var issues = new List<ValidationIssue>();
            var doc = LevelReader.Read(File.ReadAllText(path), issues);
            Assert.IsNotNull(doc, TestLevels.Codes(issues));
            return doc.Def;
        }

        [Test]
        public void LoopSizing_Knapsack_PicksTheLongestSetThatFitsTheCapacity()
        {
            // Trains of 3 and 2 cells: 2 and 1 carriages, 4.6 and 3.6 cars of track.
            var cells = new[] { 3, 2 };
            Assert.AreEqual(4.6 + 1.0, LoopSizing.MaxPhysicalLength(cells, 2), 1e-9);
            Assert.AreEqual(4.6 + 3.6 + 1.0, LoopSizing.MaxPhysicalLength(cells, 3), 1e-9);
            Assert.AreEqual(1.0, LoopSizing.MaxPhysicalLength(cells, 0), 1e-9);
        }

        [Test]
        public void LoopSizing_NoTrains_LeavesOnlyTheSpareCar()
        {
            Assert.AreEqual(1.0, LoopSizing.MaxPhysicalLength(new int[0], 5), 1e-9);
        }

        [Test]
        public void LoopSizing_EachTrainIsUsedOnce()
        {
            // One 2-cell train cannot be counted twice, even with room for two carriages.
            Assert.AreEqual(3.6 + 1.0, LoopSizing.MaxPhysicalLength(new[] { 2 }, 2), 1e-9);
        }

        [Test]
        public void Reference_AllEightLevels_MatchThePrototypeLayoutNumbers()
        {
            var golden = JObject.Parse(File.ReadAllText(GoldenPath("reference-layout.json")));
            var rows = (JArray)golden["levels"];
            Assert.AreEqual(8, rows.Count);
            Assert.AreEqual(ReferenceLayout.StageWidth, (double)golden["meta"]["stage"]["width"], 0.0);
            Assert.AreEqual(ReferenceLayout.StageHeight, (double)golden["meta"]["stage"]["height"], 0.0);

            foreach (var row in rows)
            {
                var n = (int)row["lv"];
                var l = ReferenceLayout.Compute(LoadLevel(n));
                var tag = "level " + n + ": ";

                Assert.AreEqual((int)row["cap"], l.Cap, tag + "cap");
                Assert.AreEqual((double)row["cs"], l.Cs, Tol2, tag + "cs");
                Assert.AreEqual((double)row["car"], l.Car, Tol2, tag + "car");
                Assert.AreEqual((double)row["carOverCs"], l.Car / l.Cs, Tol3, tag + "car / cs");
                Assert.AreEqual((double)row["P_cars"], l.P / l.Car, Tol2, tag + "perimeter in cars");
                Assert.AreEqual((double)row["se_cars"], l.Se / l.Car, Tol2, tag + "output portal join");
                Assert.AreEqual((double)row["sw_cars"], l.Sw / l.Car, Tol2, tag + "depot switch");
                Assert.AreEqual((double)row["Ls_cars"], l.Ls / l.Car, Tol2, tag + "straight");
                Assert.AreEqual((double)row["R_cars"], l.R / l.Car, Tol2, tag + "radius");
                Assert.AreEqual((double)row["loopSpeed_carsPerS"], l.LoopSpeedCarsPerSecond, Tol2, tag + "loop speed");

                var top = (JArray)row["st_top_cars"];
                var bottom = (JArray)row["st_bot_cars"];
                Assert.AreEqual(top.Count, l.StationTop.Length, tag + "station count");
                for (var i = 0; i < top.Count; i++)
                {
                    Assert.AreEqual((double)top[i], l.StationTop[i] / l.Car, Tol2, tag + "top drop " + i);
                    Assert.AreEqual((double)bottom[i], l.StationBottom[i] / l.Car, Tol2, tag + "bottom drop " + i);
                }

                var expectedLimit = (string)row["clamp"] == "min16" ? CarSizeLimit.Minimum
                    : (string)row["clamp"] == "max0.8cs" ? CarSizeLimit.Maximum
                    : CarSizeLimit.None;
                Assert.AreEqual(expectedLimit, l.CarLimit, tag + "car size limit");
            }
        }

        [Test]
        public void ExitRoutes_AllEightLevels_MatchThePrototypeLengths()
        {
            var golden = JObject.Parse(File.ReadAllText(GoldenPath("reference-layout.json")));
            foreach (var row in (JArray)golden["levels"])
            {
                var n = (int)row["lv"];
                var def = LoadLevel(n);
                var l = ReferenceLayout.Compute(def);
                var lengths = (JArray)row["exitLen_cells"];
                Assert.AreEqual(lengths.Count, def.Trains.Count, "level " + n + " train count");
                for (var i = 0; i < lengths.Count; i++)
                {
                    Assert.AreEqual((double)lengths[i], l.ExitRoute(def.Trains[i]).Length / l.Cs, Tol2, "level " + n + " train " + i + " exit route in cells");
                }
            }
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
            var a = ReferenceLayout.Compute(LoadLevel(8));
            var b = ReferenceLayout.Compute(LoadLevel(8));
            Assert.AreEqual(a.Car, b.Car, 0.0);
            Assert.AreEqual(a.P, b.P, 0.0);
            Assert.AreEqual(a.StationBottom[2], b.StationBottom[2], 0.0);
        }

        [Test]
        public void Reference_DropPointsLieOnTheLoop()
        {
            for (var n = 1; n <= 8; n++)
            {
                var l = ReferenceLayout.Compute(LoadLevel(n));
                for (var i = 0; i < l.StationTop.Length; i++)
                {
                    Assert.That(l.StationTop[i], Is.InRange(0.0, l.Ls), "level " + n + " top drop " + i);
                    Assert.That(l.StationBottom[i], Is.InRange(l.Ls + System.Math.PI * l.R, l.P), "level " + n + " bottom drop " + i);
                }
            }
        }
    }
}
