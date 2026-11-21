using System.Collections.Generic;
using CatExpress.Core.Sim;
using CatExpress.Game.Feedback;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>GDD 12.1 "Moving engines": a puff every 0.26-0.34 s from moving engines, none in portals or the cat house.</summary>
    public class FeedbackSteamTests
    {
        [TestCase(TrainState.Idle, false, false)]
        [TestCase(TrainState.Exit, false, true)]
        [TestCase(TrainState.Exit, true, false)]
        [TestCase(TrainState.Tunnel, false, false)]
        [TestCase(TrainState.Emerge, false, true)]
        [TestCase(TrainState.Loop, false, true)]
        [TestCase(TrainState.Depot, false, true)]
        [TestCase(TrainState.Gone, false, false)]
        public void Gdd12_1_OnlyMovingEnginesSteam(TrainState state, bool lifted, bool expected)
        {
            Assert.AreEqual(expected, SteamSchedule.Steams(state, lifted));
        }

        [TestCase(TrainState.Exit, false)]
        [TestCase(TrainState.Emerge, false)]
        [TestCase(TrainState.Loop, false)]
        [TestCase(TrainState.Depot, false)]
        public void Gdd12_1_NoEngineSteamsOnceTheLevelHasEnded(TrainState state, bool lifted)
        {
            Assert.IsTrue(SteamSchedule.Steams(state, lifted, false), "still steams while the level runs");
            Assert.IsFalse(SteamSchedule.Steams(state, lifted, true), "silent after the end");
        }

        [Test]
        public void Gdd12_1_EndedDoesNotMakeAParkedEngineSteam()
        {
            Assert.IsFalse(SteamSchedule.Steams(TrainState.Idle, false, false));
            Assert.IsFalse(SteamSchedule.Steams(TrainState.Idle, false, true));
        }

        [Test]
        public void Gdd12_1_FirstPuffIsDueAtOnce_ThenEveryIntervalPickedFromTheRange()
        {
            var schedule = new SteamSchedule();
            Assert.IsTrue(schedule.Advance(1, 0.016f, 0.26f, 0.34f, 0f), "first call");
            Assert.IsFalse(schedule.Advance(1, 0.25f, 0.26f, 0.34f, 0f), "0.25 s of 0.26 s");
            Assert.IsTrue(schedule.Advance(1, 0.02f, 0.26f, 0.34f, 1f), "0.27 s passed");
            Assert.IsFalse(schedule.Advance(1, 0.33f, 0.26f, 0.34f, 0f), "next interval is 0.34 s");
            Assert.IsTrue(schedule.Advance(1, 0.02f, 0.26f, 0.34f, 0f));
        }

        [Test]
        public void TheIntervalStaysInsideTheConfiguredRange()
        {
            foreach (var random in new[] { 0f, 0.5f, 1f })
            {
                var schedule = new SteamSchedule();
                schedule.Advance(1, 0.016f, 0.26f, 0.34f, random);
                Assert.IsFalse(schedule.Advance(1, 0.259f, 0.26f, 0.34f, 0f), "never shorter than the minimum");
                Assert.IsTrue(schedule.Advance(1, 0.082f, 0.26f, 0.34f, 0f), "never longer than the maximum");
            }
        }

        [Test]
        public void TrainsHaveTheirOwnTimers()
        {
            var schedule = new SteamSchedule();
            Assert.IsTrue(schedule.Advance(1, 0.016f, 0.3f, 0.3f, 0f));
            Assert.IsTrue(schedule.Advance(2, 0.016f, 0.3f, 0.3f, 0f));
            Assert.IsFalse(schedule.Advance(1, 0.1f, 0.3f, 0.3f, 0f));
            Assert.IsFalse(schedule.Advance(2, 0.1f, 0.3f, 0.3f, 0f));
        }

        [Test]
        public void ClearForgetsEveryTimer()
        {
            var schedule = new SteamSchedule();
            schedule.Advance(1, 0.016f, 0.3f, 0.3f, 0f);
            schedule.Clear();
            Assert.IsTrue(schedule.Advance(1, 0.016f, 0.3f, 0.3f, 0f));
        }

        private static List<int> Step(SteamBurstSchedule bursts, float delta, float spacing = 0.06f)
        {
            var due = new List<int>();
            bursts.Advance(delta, spacing, due);
            return due;
        }

        [Test]
        public void Gdd12_1_OneBurstGivesItsPuffsSpacedApart()
        {
            var bursts = new SteamBurstSchedule();
            bursts.Start(4, 3);
            CollectionAssert.AreEqual(new[] { 4 }, Step(bursts, 0f), "first puff at once");
            CollectionAssert.IsEmpty(Step(bursts, 0.05f), "0.05 s of 0.06 s");
            CollectionAssert.AreEqual(new[] { 4 }, Step(bursts, 0.02f), "second puff");
            CollectionAssert.IsEmpty(Step(bursts, 0.05f));
            CollectionAssert.AreEqual(new[] { 4 }, Step(bursts, 0.02f), "third puff");
            Assert.AreEqual(0, bursts.ActiveCount, "finished bursts are dropped");
            CollectionAssert.IsEmpty(Step(bursts, 1f));
        }

        [Test]
        public void Ki10_ConcurrentDeparturesKeepEveryPuffOfBothBursts()
        {
            var bursts = new SteamBurstSchedule();
            var puffs = new Dictionary<int, int> { { 1, 0 }, { 2, 0 } };
            bursts.Start(1, 3);
            foreach (var id in Step(bursts, 0f))
                puffs[id]++;

            bursts.Start(2, 3);
            Assert.AreEqual(2, bursts.ActiveCount);
            for (var frame = 0; frame < 20; frame++)
            {
                foreach (var id in Step(bursts, 0.016f))
                    puffs[id]++;
            }

            Assert.AreEqual(3, puffs[1], "the first train still gets all three puffs");
            Assert.AreEqual(3, puffs[2]);
        }

        [Test]
        public void Ki10_ThreeDeparturesInTheSameFrameAllPuff()
        {
            var bursts = new SteamBurstSchedule();
            bursts.Start(1, 3);
            bursts.Start(2, 3);
            bursts.Start(3, 3);
            var due = Step(bursts, 0f);
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, due);
        }

        [Test]
        public void RestartingATrainsBurstStartsItOver_AndLeavesOtherTrainsAlone()
        {
            var bursts = new SteamBurstSchedule();
            bursts.Start(1, 3);
            bursts.Start(2, 3);
            Step(bursts, 0f);
            Step(bursts, 0.07f);
            bursts.Start(1, 3);
            Assert.AreEqual(2, bursts.ActiveCount, "one burst per train");
            CollectionAssert.AreEqual(new[] { 1 }, Step(bursts, 0f), "train 1 begins again; train 2 is mid-wait");
        }

        [Test]
        public void ClearDropsEveryBurst_AndAnEmptyBurstIsIgnored()
        {
            var bursts = new SteamBurstSchedule();
            bursts.Start(1, 3);
            bursts.Start(2, 0);
            Assert.AreEqual(1, bursts.ActiveCount);
            bursts.Clear();
            Assert.AreEqual(0, bursts.ActiveCount);
            CollectionAssert.IsEmpty(Step(bursts, 1f));
        }
    }
}
