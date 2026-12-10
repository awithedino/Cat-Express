using System.Collections.Generic;
using System.Linq;
using CatExpress.Core.Bots;
using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;
using CatExpress.Levels;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>Key and padlock trains (OBSTACLE_IDEAS section 1; Docs/LOCKED_TRAIN_PLAN.md).</summary>
    public class LockedTrainTests
    {
        private const int Key = 0;
        private const int Locked = 1;
        private const int Extra = 2;

        // Row 0 holds the key train, row 1 the locked one. Both lanes are clear unless a blocker stands at (0,0).
        private static LevelDef Yard(int cap = 6, bool blockKey = false)
        {
            var d = new LevelDef { Id = "lvl-9101", W = 4, H = 3, Cap = cap, EngineCells = 2 };
            d.Trains.Add(TestLevels.Train(Key, 0, 1, 0, 2, 0, 3, 0));
            d.Trains.Add(TestLevels.Train(Locked, 1, 3, 1, 2, 1, 1, 1));
            d.Trains[Locked].LockedBy = Key;
            if (blockKey)
                d.Trains.Add(TestLevels.Train(Extra, 2, 0, 0, 0, 1, 0, 2));
            d.Timetable.Add(new TimetableEntry { Color = 0, Count = 1 });
            d.Timetable.Add(new TimetableEntry { Color = 1, Count = 1 });
            if (blockKey)
                d.Timetable.Add(new TimetableEntry { Color = 2, Count = 1 });
            return d;
        }

        // The key train drives right into the train it unlocks, so neither can ever leave.
        private static LevelDef DeadlockYard()
        {
            var d = new LevelDef { Id = "lvl-9102", W = 4, H = 3, Cap = 6, EngineCells = 2 };
            d.Trains.Add(TestLevels.Train(Key, 0, 2, 0, 1, 0, 0, 0));
            d.Trains.Add(TestLevels.Train(Locked, 1, 3, 0, 3, 1, 3, 2));
            d.Trains[Locked].LockedBy = Key;
            d.Timetable.Add(new TimetableEntry { Color = 0, Count = 1 });
            d.Timetable.Add(new TimetableEntry { Color = 1, Count = 1 });
            return d;
        }

        private static Simulation Sim(LevelDef level) => new Simulation(level, ReferenceLayout.ComputePaired(level));

        private static List<SimEvent> Drain(Simulation sim)
        {
            var list = new List<SimEvent>();
            while (sim.TryDequeueEvent(out var e))
                list.Add(e);
            return list;
        }

        private static Train TrainOf(Simulation sim, int id) => sim.Trains.Single(t => t.Id == id);

        private static int StationOf(Simulation sim, int colour) => sim.Stations.Single(s => s.Color == colour).Index;

        private static void AssertUnlocked(Simulation sim, IEnumerable<SimEvent> events)
        {
            var unlock = events.Single(e => e.Kind == SimEventKind.TrainUnlocked);
            Assert.AreEqual(Locked, unlock.Subject);
            Assert.AreEqual(Key, unlock.Other);
            Assert.IsFalse(sim.IsLocked(TrainOf(sim, Locked)));
        }

        [Test]
        public void LockedTap_SpendsNothing_CountsNoToot_AndNamesTheKey()
        {
            var sim = Sim(Yard());
            Assert.IsTrue(sim.IsLocked(TrainOf(sim, Locked)));
            Assert.AreEqual(TapResult.Locked, sim.Tap(Locked));
            Assert.AreEqual(TrainState.Idle, TrainOf(sim, Locked).State);
            Assert.AreEqual(0, sim.Load);
            Assert.AreEqual(0, sim.Toots);
            var e = Drain(sim).Single();
            Assert.AreEqual(SimEventKind.TrainLocked, e.Kind);
            Assert.AreEqual(Locked, e.Subject);
            Assert.AreEqual(Key, e.Other);
        }

        [Test]
        public void LockedTap_IsCheckedBeforeNoRoom()
        {
            var sim = Sim(Yard(cap: 0));
            Assert.AreEqual(TapResult.Locked, sim.Tap(Locked));
        }

        [Test]
        public void Crane_CannotLiftALockedTrain_AndStaysArmed()
        {
            var sim = Sim(Yard());
            Assert.IsFalse(sim.CanCraneLift(TrainOf(sim, Locked)));
            Assert.IsTrue(sim.ArmCrane());
            Assert.AreEqual(TapResult.Locked, sim.Tap(Locked));
            Assert.IsTrue(sim.CraneArmed);
            Assert.AreEqual(1, sim.CraneBoosters);
        }

        [Test]
        public void KeyDeparting_OpensTheLock()
        {
            var sim = Sim(Yard());
            Assert.AreEqual(TapResult.Departed, sim.Tap(Key));
            AssertUnlocked(sim, Drain(sim));
            Assert.AreEqual(TapResult.Departed, sim.Tap(Locked));
        }

        [Test]
        public void CraneLiftingTheKey_OpensTheLock()
        {
            var sim = Sim(Yard());
            Assert.IsTrue(sim.ArmCrane());
            Assert.AreEqual(TapResult.CraneLifted, sim.Tap(Key));
            AssertUnlocked(sim, Drain(sim));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TreatEmptyingTheKey_OpensTheLock_WhetherItDrivesOutOrIsLifted(bool blockKey)
        {
            var sim = Sim(Yard(blockKey: blockKey));
            Assert.AreEqual(!blockKey, sim.Probe(TrainOf(sim, Key), out _));
            Assert.IsTrue(sim.UseTreat(StationOf(sim, 0)));
            Assert.IsTrue(sim.IsLocked(TrainOf(sim, Locked)), "The padlock holds while the key train waits for its cats.");
            for (var i = 0; i < sim.Tuning.HopTicks + sim.Tuning.TreatSettleTicks; i++)
                sim.Tick();
            Assert.AreNotEqual(TrainState.Idle, TrainOf(sim, Key).State);
            AssertUnlocked(sim, Drain(sim));
        }

        [Test]
        public void Treat_RefusesAStationItCannotFinishWithoutLockedCats_AndIsNotUsed()
        {
            var sim = Sim(Yard());
            var station = StationOf(sim, 1);
            Assert.IsTrue(sim.IsTreatBlockedByLocks(station));
            Assert.IsFalse(sim.CanTreatStation(station));
            Assert.IsFalse(sim.UseTreat(station));
            Assert.AreEqual(1, sim.TreatBoosters);
            Assert.AreEqual(1, TrainOf(sim, Locked).Pass);
        }

        [Test]
        public void Treat_ServesAStationFromUnlockedCats_AndLeavesTheLockedTrainAlone()
        {
            var level = Yard();
            level.Trains.Add(TestLevels.Train(Extra, 1, 3, 2, 2, 2, 1, 2));
            var sim = Sim(level);
            var station = StationOf(sim, 1);
            Assert.IsFalse(sim.IsTreatBlockedByLocks(station));
            Assert.IsTrue(sim.UseTreat(station));
            Assert.AreEqual(1, TrainOf(sim, Locked).Pass);
            Assert.AreEqual(TrainState.Idle, TrainOf(sim, Locked).State);
        }

        [Test]
        public void HintAndReviveCount_SkipALockedTrain()
        {
            var sim = Sim(Yard());
            Assert.IsFalse(sim.CanLeaveYard(TrainOf(sim, Locked)));
            Assert.AreEqual(Key, sim.RequestHint());
        }

        [Test]
        public void KeyBlockedByItsOwnLock_IsStuck_AndEndsTheLevel()
        {
            var sim = Sim(DeadlockYard());
            Assert.IsTrue(sim.IsStuck());
            for (var i = 0; i < 600 && !sim.Ended; i++)
                sim.Tick();
            Assert.IsTrue(sim.Ended);
            Assert.IsFalse(sim.Won);
        }

        [Test]
        public void Replay_RefusesASolutionThatTapsTheLockedTrainBeforeItsKey()
        {
            var sim = Sim(Yard());
            var bot = new ReplayBot(new[] { Locked, Key }, TapPolicy.Settled);
            Assert.AreEqual(-1, bot.TryTap(sim));
            Assert.IsTrue(bot.Refused);
        }

        [Test]
        public void V14_AcceptsAChain()
        {
            var level = Yard();
            level.Trains.Add(TestLevels.Train(Extra, 1, 3, 2, 2, 2, 1, 2));
            level.Trains[Extra].LockedBy = Locked;
            Assert.IsEmpty(V14(level));
        }

        [TestCase(Locked, "own key")]
        [TestCase(7, "does not exist")]
        public void V14_RejectsABadKey(int keyId, string expected)
        {
            var level = Yard();
            level.Trains[Locked].LockedBy = keyId;
            StringAssert.Contains(expected, V14(level).Single().Message);
        }

        [Test]
        public void V14_RejectsOneKeyForTwoLocks()
        {
            var level = Yard();
            level.Trains.Add(TestLevels.Train(Extra, 1, 3, 2, 2, 2, 1, 2));
            level.Trains[Extra].LockedBy = Key;
            StringAssert.Contains("already opens", V14(level).Single().Message);
        }

        [Test]
        public void V14_RejectsACycle()
        {
            var level = Yard();
            level.Trains[Key].LockedBy = Locked;
            Assert.IsTrue(V14(level).Any(issue => issue.Message.Contains("cycle")));
        }

        [Test]
        public void LockedBy_SurvivesWritingAndReading()
        {
            var doc = TestLevels.SampleLevelDoc();
            doc.Def.Trains[1].LockedBy = 4;
            var json = LevelWriter.ToJson(doc);
            StringAssert.Contains("\"lockedBy\": 4", json);

            var issues = new List<ValidationIssue>();
            var read = LevelReader.Read(json, issues);
            Assert.IsEmpty(issues, TestLevels.Codes(issues));
            Assert.AreEqual(4, read.Def.Trains[1].LockedBy);
            Assert.AreEqual(TrainDef.NoKey, read.Def.Trains[0].LockedBy);
        }

        [Test]
        public void LockedBy_ChangesTheHashOnlyWhenSet()
        {
            var level = TestLevels.SampleLevel();
            var before = LevelHash.CompactSortedText(level);
            StringAssert.DoesNotContain("lockedBy", before);

            level.Trains[1].LockedBy = 4;
            Assert.AreNotEqual(before, LevelHash.CompactSortedText(level));

            level.Trains[1].LockedBy = TrainDef.NoKey;
            Assert.AreEqual(before, LevelHash.CompactSortedText(level));
        }

        [Test]
        public void TrialLevel_Lvl0037_ReplaysStoredSolutionToAWin()
        {
            const string path = "Assets/CatExpress/Data/Levels/Drafts/lvl-0037.json";
            var issues = new List<ValidationIssue>();
            var doc = LevelReader.Read(System.IO.File.ReadAllText(path), issues);
            Assert.IsNotNull(doc);
            issues.AddRange(LevelFileChecks.Check(doc, "lvl-0037.json"));
            Assert.IsEmpty(issues.Where(i => !i.IsWarning).ToList(), TestLevels.Codes(issues));
            Assert.AreEqual(LevelStage.Ready, doc.Stage);
            Assert.IsTrue(doc.Def.Trains.Any(t => t.LockedBy != TrainDef.NoKey), "Trial level needs at least one locked train.");

            var sim = new Simulation(doc.Def, ReferenceLayout.ComputePaired(doc.Def));
            var bot = new ReplayBot(doc.SolutionTaps, TapPolicy.Settled);
            for (var tick = 0; tick < SoftLockProbe.MaxTicks && !sim.Ended; tick++)
            {
                bot.TryTap(sim);
                Assert.IsFalse(bot.Refused, $"Stored solution tap refused at tick {sim.Ticks}.");
                sim.Tick();
            }

            Assert.IsTrue(sim.Won, "Trial level solution must replay to a win.");
            Assert.IsTrue(bot.Finished, "All stored solution taps must be consumed.");
        }

        private static List<ValidationIssue> V14(LevelDef level) =>
            LevelValidator.Validate(level, LevelStage.Layout).Where(issue => issue.Code == "V14").ToList();
    }
}
