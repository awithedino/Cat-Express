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
    }
}
