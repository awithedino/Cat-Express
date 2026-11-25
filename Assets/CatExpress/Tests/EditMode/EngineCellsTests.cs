using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatExpress.Core.Bots;
using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;
using CatExpress.Levels;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public class EngineCellsTests
    {
        private const int ReplayTickLimit = 60 * 120;

        [Test]
        public void Gdd_5_2_EngineCellsAreExcludedFromTheCarriageCount()
        {
            var level = TwoCellLevel();
            var definition = level.Trains[0];
            var train = new Simulation(level).Trains[0];

            Assert.AreEqual((0, -1), definition.Direction);
            Assert.AreEqual(3, definition.Carriages(level.EngineCells));
            Assert.AreEqual(5, train.Length);
            Assert.AreEqual(2, train.EngineCells);
            Assert.AreEqual(3, train.Carriages);
            Assert.AreEqual(3, train.Pass);
        }

        [Test]
        public void Gdd_19_5_SettledReplayDropsOneCatPerCarriageAndWins()
        {
            var level = TwoCellLevel();
            var sim = new Simulation(level);
            var train = sim.Trains[0];
            var bot = new ReplayBot(new[] { train.Id }, TapPolicy.Settled);
            var drops = new int[train.Length];

            for (var i = 0; i < train.Length; i++)
            {
                Assert.AreEqual(i >= level.EngineCells, train.HasCat(i), "initial car " + i);
            }

            while (sim.Ticks < ReplayTickLimit && !sim.Ended)
            {
                bot.TryTap(sim);
                Assert.IsFalse(bot.Refused);
                sim.Tick();
                foreach (var flyer in sim.Flyers)
                {
                    if (flyer.LandTick == sim.Ticks + sim.Tuning.HopTicks)
                    {
                        Assert.AreEqual(train.Id, flyer.FromTrain);
                        drops[flyer.FromCar]++;
                    }
                }
            }

            Assert.IsTrue(bot.Finished);
            Assert.IsTrue(sim.Won, "replay stopped at tick " + sim.Ticks);
            Assert.AreEqual(0, train.Pass);
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 1, 1 }, drops);
        }

        [Test]
        public void Gdd_5_5_LoopSizingUsesCarriageCapacityAndPhysicalTrainLength()
        {
            var cells = new[] { 3, 3, 4 };

            Assert.AreEqual(SpacedLength(3) + LoopSizing.SpareCars,
                LoopSizing.MaxPhysicalLength(cells, 1, 2), 1e-9);
            Assert.AreEqual(2 * SpacedLength(3) + LoopSizing.SpareCars,
                LoopSizing.MaxPhysicalLength(cells, 2, 2), 1e-9);
            Assert.AreEqual(SpacedLength(3) + SpacedLength(4) + LoopSizing.SpareCars,
                LoopSizing.MaxPhysicalLength(cells, 3, 2), 1e-9);
        }

        [Test]
        public void Gdd_5_2_TwoCellEngineStillRequiresOneToFiveCarriages()
        {
            var level = new LevelDef { W = 8, H = 1, EngineCells = 2 };
            var train = TestLevels.Train(0, 0, 0, 0, 1, 0);
            level.Trains.Add(train);

            Assert.IsTrue(HasIssue(level, LevelStage.Layout, "V3", "trains[0].cells"));

            for (var x = 2; x < 7; x++)
            {
                train.Cells.Add(new Cell(x, 0));
                Assert.IsEmpty(LevelValidator.Validate(level, LevelStage.Layout));
            }

            train.Cells.Add(new Cell(7, 0));
            Assert.IsTrue(HasIssue(level, LevelStage.Layout, "V3", "trains[0].cells"));
        }

        [TestCase(0)]
        [TestCase(3)]
        public void Gdd_5_2_ValidatorRejectsUnsupportedEngineLength(int engineCells)
        {
            var level = TwoCellLevel();
            level.EngineCells = engineCells;

            Assert.IsTrue(HasIssue(level, LevelStage.Layout, "V1", "rules.engineCells"));
        }

        [Test]
        public void Gdd_5_4_TimetableAndCapacityValidationUseCarriageCounts()
        {
            var level = TwoCellLevel();
            Assert.IsEmpty(LevelValidator.Validate(level, LevelStage.Timetabled));

            level.Timetable[0].Count++;
            level.Cap--;
            Assert.IsTrue(HasIssue(level, LevelStage.Timetabled, "V6", "timetable"));
            Assert.IsTrue(HasIssue(level, LevelStage.Timetabled, "V8", "rules.cap"));
        }

        [Test]
        public void Gdd_14_1_TwoCellEngineRoundTripsThroughCanonicalJson()
        {
            var doc = new LevelDocument
            {
                Id = "lvl-0009",
                Name = "Two-cell engine",
                Origin = "hand",
                Stage = LevelStage.Timetabled,
                Def = TwoCellLevel(),
            };

            var json = LevelWriter.ToJson(doc);
            Assert.AreEqual(2, (int)JObject.Parse(json)["rules"]["engineCells"]);

            var read = Read(json);
            Assert.AreEqual(2, read.Def.EngineCells);
            Assert.AreEqual(json, LevelWriter.ToJson(read));
            Assert.IsEmpty(LevelValidator.Validate(read.Def, read.Stage));
        }

        [Test]
        public void Gdd_19_5_DefaultEngineLengthPreservesTheStoredHash()
        {
            var json = File.ReadAllText(Path.Combine(TestLevels.PrototypeDir, "lvl-0003.json"));
            var token = JObject.Parse(json);
            Assert.IsNull(token["rules"]["engineCells"]);

            var omitted = Read(json);
            Assert.AreEqual(1, omitted.Def.EngineCells);
            var hash = LevelHash.Compute(omitted.Def);
            Assert.AreEqual(omitted.SolutionFor, hash);
            Assert.AreEqual(omitted.Metrics.For, hash);

            token["rules"]["engineCells"] = 1;
            var explicitDefault = Read(token.ToString());
            Assert.AreEqual(hash, LevelHash.Compute(explicitDefault.Def));
            Assert.AreEqual(LevelWriter.ToJson(omitted), LevelWriter.ToJson(explicitDefault));

            token["rules"]["engineCells"] = 2;
            var twoCell = Read(token.ToString());
            Assert.AreNotEqual(hash, LevelHash.Compute(twoCell.Def));
        }

        private static double SpacedLength(int cells) => cells + LoopSizing.GapCars;

        private static bool HasIssue(LevelDef level, LevelStage stage, string code, string path) =>
            LevelValidator.Validate(level, stage).Any(issue => issue.Code == code && issue.Path == path);

        private static LevelDocument Read(string json)
        {
            var issues = new List<ValidationIssue>();
            var doc = LevelReader.Read(json, issues);
            Assert.IsEmpty(issues, TestLevels.Codes(issues));
            Assert.IsNotNull(doc);
            return doc;
        }

        private static LevelDef TwoCellLevel()
        {
            var level = new LevelDef { Id = "lvl-0009", W = 4, H = 4, Cap = 3, EngineCells = 2 };
            level.Trains.Add(TestLevels.Train(0, 0, 1, 0, 1, 1, 2, 1, 2, 2, 2, 3));
            level.Timetable.Add(new TimetableEntry { Color = 0 });
            return level;
        }
    }
}
