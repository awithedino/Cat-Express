using System.Linq;
using CatExpress.Core.LevelData;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>Semantic rules V0 to V8 (docs/LEVEL_DATA_DESIGN.md section 6.2): one passing case and one failing case per rule.</summary>
    public class LevelValidatorTests
    {
        private static bool Has(System.Collections.Generic.List<ValidationIssue> issues, string code) =>
            issues.Any(i => i.Code == code && !i.IsWarning);

        [Test]
        public void ValidLevelPassesAtEveryStage()
        {
            foreach (LevelStage stage in System.Enum.GetValues(typeof(LevelStage)))
            {
                var issues = LevelValidator.Validate(TestLevels.SampleLevel(), stage);
                Assert.IsEmpty(issues, stage + ": " + TestLevels.Codes(issues));
            }
        }

        [Test]
        public void DirectionIsEngineMinusFirstCarriage()
        {
            var t = TestLevels.Train(0, 0, 1, 1, 0, 1, 0, 2);
            Assert.AreEqual((1, 0), t.Direction);
            var down = TestLevels.Train(1, 0, 2, 4, 2, 3);
            Assert.AreEqual((0, 1), down.Direction);
        }

        [Test]
        public void V0_LevelWithoutTrainsFails()
        {
            var d = TestLevels.SampleLevel();
            d.Trains.Clear();
            Assert.IsTrue(Has(LevelValidator.Validate(d, LevelStage.Layout), "V0"));
        }

        [Test]
        public void V0_TimetabledStageNeedsCapacityAndTimetable()
        {
            var d = TestLevels.SampleLevel();
            d.Cap = 0;
            d.Timetable.Clear();
            var issues = LevelValidator.Validate(d, LevelStage.Timetabled);
            Assert.AreEqual(2, issues.Count(i => i.Code == "V0"), TestLevels.Codes(issues));
            Assert.IsFalse(Has(LevelValidator.Validate(d, LevelStage.Coloured), "V0"), "the coloured stage does not need them");
        }

        [Test]
        public void V1_GridOutOfRangeFails()
        {
            var d = TestLevels.SampleLevel();
            d.W = LevelValidator.MaxGrid + 1;
            Assert.IsTrue(Has(LevelValidator.Validate(d, LevelStage.Layout), "V1"));
        }

        [Test]
        public void V1_DuplicateTrainIdFails()
        {
            var d = TestLevels.SampleLevel();
            d.Trains[1].Id = d.Trains[0].Id;
            Assert.IsTrue(Has(LevelValidator.Validate(d, LevelStage.Layout), "V1"));
        }

        [Test]
        public void V1_NegativeCapacityAndZeroCountFail()
        {
            var d = TestLevels.SampleLevel();
            d.Cap = -1;
            d.Timetable[0].Count = 0;
            Assert.AreEqual(2, LevelValidator.Validate(d, LevelStage.Layout).Count(i => i.Code == "V1"));
        }

        [Test]
        public void V2_CellOutsideTheGridFails()
        {
            var d = TestLevels.SampleLevel();
            d.Trains[3] = TestLevels.Train(3, 0, 5, 4, 4, 4, 3, 4);
            Assert.IsTrue(Has(LevelValidator.Validate(d, LevelStage.Layout), "V2"));
        }

        [Test]
        public void V2_TwoTrainsOnOneCellFail()
        {
            var d = TestLevels.SampleLevel();
            d.Trains[3] = TestLevels.Train(3, 0, 1, 1, 1, 0, 0, 0);   // Overlaps trains 0 and 1.
            Assert.IsTrue(Has(LevelValidator.Validate(d, LevelStage.Layout), "V2"));
        }

        [Test]
        public void V3_TrainOfOneCellFails()
        {
            var d = TestLevels.SampleLevel();
            d.Trains[3] = TestLevels.Train(3, 0, 2, 4);
            Assert.IsTrue(Has(LevelValidator.Validate(d, LevelStage.Layout), "V3"));
        }

        [Test]
        public void V3_CellsThatDoNotTouchFail()
        {
            var d = TestLevels.SampleLevel();
            d.Trains[3] = TestLevels.Train(3, 0, 2, 4, 2, 5, 4, 5);
            Assert.IsTrue(Has(LevelValidator.Validate(d, LevelStage.Layout), "V3"));
        }

        [Test]
        public void V4_ColourOutOfRangeFailsFromTheColouredStage()
        {
            var d = TestLevels.SampleLevel();
            d.Trains[0].Color = Palette.ColourCount;
            Assert.IsFalse(Has(LevelValidator.Validate(d, LevelStage.Layout), "V4"), "the layout stage ignores colours");
            Assert.IsTrue(Has(LevelValidator.Validate(d, LevelStage.Coloured), "V4"));
        }

        [Test]
        public void V4_UnsetColourFailsFromTheColouredStage()
        {
            var d = TestLevels.SampleLevel();
            d.Trains[0].Color = -1;
            Assert.IsTrue(Has(LevelValidator.Validate(d, LevelStage.Coloured), "V4"));
        }

        [Test]
        public void V6_TimetableMustMatchCarriagesPerColour()
        {
            var d = TestLevels.SampleLevel();
            d.Timetable.RemoveAt(0);
            Assert.IsFalse(Has(LevelValidator.Validate(d, LevelStage.Coloured), "V6"), "the coloured stage has no timetable yet");
            Assert.IsTrue(Has(LevelValidator.Validate(d, LevelStage.Timetabled), "V6"));
        }

        [Test]
        public void V6_BusyPlatformCountsTowardTheTotal()
        {
            var d = TestLevels.SampleLevel();
            // Colour 1 has 6 carriages (two trains of 3), so one request of 6 replaces two requests of 3.
            d.Timetable.Clear();
            d.Timetable.Add(new TimetableEntry { Color = 1, Count = 6 });
            d.Timetable.Add(new TimetableEntry { Color = 2 });
            d.Timetable.Add(new TimetableEntry { Color = 0 });
            Assert.IsFalse(Has(LevelValidator.Validate(d, LevelStage.Timetabled), "V6"));
        }

        [Test]
        public void V8_CapacityBelowTheLongestTrainFails()
        {
            var d = TestLevels.SampleLevel();
            d.Cap = 2;   // the longest train has 3 carriages
            Assert.IsTrue(Has(LevelValidator.Validate(d, LevelStage.Timetabled), "V8"));
        }
    }
}
