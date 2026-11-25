using System.Linq;
using CatExpress.Core.Bots;
using CatExpress.Core.LevelData;
using CatExpress.Levels;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public class LabAnalysisTests
    {
        private const string SimVersion = "lab-test";

        [Test]
        public void Gdd_14_1_StageTracksTheHighestPassingChecks()
        {
            var lab = LabLevelTests.NewDraft();
            Assert.IsNull(lab.RefreshStage(out var issues));
            Assert.IsTrue(issues.Any(issue => issue.Path == "trains"));

            Assert.IsNull(lab.AddTrain(new Cell(0, 0), out var train));
            Assert.IsNull(lab.AppendCell(train, new Cell(0, 1)));
            Assert.AreEqual(LevelStage.Layout, lab.RefreshStage(out issues));
            Assert.IsTrue(issues.Any(issue => issue.Code == "V4"));

            Assert.IsNull(lab.SetColour(train, 0));
            Assert.AreEqual(LevelStage.Coloured, lab.RefreshStage(out issues));
            Assert.IsTrue(issues.Any(issue => issue.Path == "rules.cap"));

            Assert.IsNull(lab.SetCap(1));
            Assert.IsNull(lab.SetTimetable(new[] { new TimetableEntry { Count = 1 } }));
            Assert.AreEqual(LevelStage.Timetabled, lab.RefreshStage(out issues));
            Assert.IsTrue(issues.Any(issue => issue.Path == "solution"));

            Assert.IsEmpty(lab.RecordSolution(new[] { train }));
            Assert.AreEqual(LevelStage.Solved, lab.RefreshStage(out issues));
            Assert.IsTrue(issues.Any(issue => issue.Path == "metrics"));

            Assert.IsEmpty(lab.Measure(1, 7, SimVersion, out _));
            Assert.AreEqual(LevelStage.Ready, lab.RefreshStage(out issues));
            Assert.AreEqual(LevelStage.Ready, lab.Document.Stage);
            Assert.IsEmpty(issues);
        }

        [Test]
        public void Gdd_19_5_SolutionAcceptsOnlyAWinningSettledReplay()
        {
            var lab = TimetabledDraft();

            var invalid = lab.RecordSolution(new[] { 0, 0 });
            Assert.IsTrue(invalid.Any(issue => issue.Code == "V9"));
            Assert.IsNull(lab.Document.SolutionTaps);

            var refused = lab.RecordSolution(new[] { 1, 0 });
            Assert.IsTrue(refused.Any(issue => issue.Code == "V9" && issue.Message.Contains("settled replay refused train 1")));
            Assert.IsNull(lab.Document.SolutionFor);

            var taps = new[] { 0, 1 };
            Assert.IsEmpty(lab.RecordSolution(taps));
            taps[0] = 1;
            CollectionAssert.AreEqual(new[] { 0, 1 }, lab.Document.SolutionTaps);
            Assert.AreEqual(LevelHash.Compute(lab.Document.Def), lab.Document.SolutionFor);

            Assert.IsNotEmpty(lab.RecordSolution(taps));
            CollectionAssert.AreEqual(new[] { 0, 1 }, lab.Document.SolutionTaps);
        }

        [Test]
        public void Gdd_19_5_StageRejectsALosingStoredSolutionEvenWithTheCurrentHash()
        {
            var lab = TimetabledDraft();
            Assert.IsEmpty(lab.RecordSolution(new[] { 0, 1 }));
            lab.Document.SolutionTaps.Reverse();
            var json = lab.GetSaveText(out _);
            Assert.IsEmpty(LabLevel.Open(json, out lab));

            Assert.AreEqual(LevelStage.Timetabled, lab.RefreshStage(out var issues));
            Assert.IsTrue(issues.Any(issue => issue.Code == "V9"));
        }

        [Test]
        public void Gdd_14_2_HandEditsKeepStaleDerivedDataAndLowerTheStage()
        {
            var doc = TestLevels.SampleLevelDoc();
            doc.Origin = "generated";
            Assert.IsEmpty(LabLevel.Open(LevelWriter.ToJson(doc), out var lab));
            Assert.IsNull(lab.SetName("Renamed"));
            Assert.AreEqual("generated", lab.Document.Origin);
            Assert.AreEqual(LevelStage.Ready, lab.RefreshStage(out _));

            Assert.IsNull(lab.SetCap(doc.Def.Cap + 1));
            Assert.AreEqual("tweaked", lab.Document.Origin);
            Assert.AreEqual(LevelStage.Timetabled, lab.RefreshStage(out var issues));
            Assert.IsTrue(issues.Any(issue => issue.Code == "V10" && issue.Path == "solution.for"));
            Assert.AreEqual(doc.SolutionFor, lab.Document.SolutionFor);
            Assert.AreEqual(doc.Metrics.For, lab.Document.Metrics.For);

            Assert.IsEmpty(lab.RecordSolution(doc.SolutionTaps));
            Assert.AreEqual(LevelStage.Solved, lab.RefreshStage(out issues));
            Assert.IsTrue(issues.Any(issue => issue.Code == "V10" && issue.Path == "metrics.for"));
        }

        [Test]
        public void Gdd_14_3_MeasurementRecordsSeededRealtimeRatesAndSoftLocks()
        {
            var lab = TimetabledDraft();
            const int games = 4;
            const uint seed = uint.MaxValue - 1;
            Assert.IsEmpty(lab.Measure(games, seed, SimVersion, out var softLocks));
            var metrics = lab.Document.Metrics;
            Assert.AreEqual(LevelHash.Compute(lab.Document.Def), metrics.For);
            Assert.AreEqual(SimVersion, metrics.SimVersion);

            foreach (var policy in new[] { ProbePolicy.Random, ProbePolicy.Adversarial })
            {
                var bot = policy.ToString().ToLowerInvariant();
                var rate = metrics.Rates[bot + "WinRate"];
                var outcomes = Enumerable.Range(0, games)
                    .Select(i => SoftLockProbe.Play(lab.Document.Def, policy, unchecked(seed + (uint)i)).Outcome)
                    .ToArray();
                Assert.AreEqual("realtime", rate.Model);
                Assert.AreEqual(bot, rate.Bot);
                Assert.AreEqual(seed, rate.Seed);
                Assert.AreEqual(games, rate.Games);
                Assert.AreEqual(outcomes.Count(outcome => outcome == ProbeOutcome.Win), rate.Wins);
                Assert.AreEqual(outcomes.Count(outcome => outcome == ProbeOutcome.SoftLockTunnel || outcome == ProbeOutcome.SoftLockOther),
                    softLocks[policy]);
            }

            var json = lab.GetSaveText(out _);
            Assert.IsEmpty(lab.Measure(games, seed, SimVersion, out _));
            Assert.AreEqual(json, lab.GetSaveText(out _));
            Assert.IsEmpty(LabLevel.Open(json, out _));
        }

        [Test]
        public void Gdd_14_3_InvalidMeasurementLeavesExistingMetricsInPlace()
        {
            var lab = TimetabledDraft();
            Assert.IsEmpty(lab.Measure(1, 0, SimVersion, out _));
            var metrics = lab.Document.Metrics;

            var issues = lab.Measure(0, 0, "", out var softLocks);
            Assert.IsTrue(issues.Any(issue => issue.Path == "metrics.games"));
            Assert.IsTrue(issues.Any(issue => issue.Path == "metrics.simVersion"));
            Assert.IsNull(softLocks);
            Assert.AreSame(metrics, lab.Document.Metrics);
        }

        [Test]
        public void Gdd_19_5_PlaytestChecksOnlyPlayableDataAndRequiresACapacity()
        {
            var lab = TimetabledDraft();
            Assert.IsEmpty(lab.RecordSolution(new[] { 0, 1 }));
            Assert.IsEmpty(lab.CheckPlayable());

            Assert.IsNull(lab.SetCap(int.MaxValue));
            Assert.AreEqual(2, lab.TotalCarriages);
            Assert.IsNull(lab.CheckCapacity(), "a capacity above the carriage total is valid: the loop never fills");
            Assert.AreEqual(int.MaxValue, lab.MaxCapacity, "the field never pulls a level's own capacity down");

            Assert.IsNull(lab.SetCap(0));
            Assert.AreEqual("rules.cap", lab.CheckCapacity().Path);
            Assert.AreEqual(2, lab.MaxCapacity, "with no capacity the field offers the carriage total");

            Assert.IsNull(lab.SetCap(1));
            Assert.IsNull(lab.CheckCapacity());
            Assert.AreEqual(LevelStage.Timetabled, lab.RefreshStage(out var issues));
            Assert.IsTrue(issues.Any(issue => issue.Path == "solution.for" && issue.Code == "V10"));
            Assert.IsEmpty(lab.CheckPlayable());
        }

        private static LabLevel TimetabledDraft()
        {
            var lab = LabLevelTests.NewDraft();
            Assert.IsNull(lab.AddTrain(new Cell(0, 0), out var front));
            Assert.IsNull(lab.AppendCell(front, new Cell(0, 1)));
            Assert.IsNull(lab.SetColour(front, 0));
            Assert.IsNull(lab.AddTrain(new Cell(0, 2), out var back));
            Assert.IsNull(lab.AppendCell(back, new Cell(0, 3)));
            Assert.IsNull(lab.SetColour(back, 0));
            Assert.IsNull(lab.SetCap(2));
            Assert.IsNull(lab.SetTimetable(new[] { new TimetableEntry { Count = 2 } }));
            return lab;
        }
    }
}
