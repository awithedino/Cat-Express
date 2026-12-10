using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;
using CatExpress.Game;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public sealed class TreatDropTests
    {
        private static TreatDropTimeline Timeline(bool reducedMotion) =>
            new TreatDropTimeline(0.35f, 0.15f, 0.25f, 0.15f, reducedMotion);

        [Test]
        public void FishReleasesTheTreatOnceAfterFallAndBounce()
        {
            var timeline = Timeline(false);
            Assert.That(timeline.Height, Is.EqualTo(1f));
            Assert.That(timeline.Advance(0.35f, false), Is.False);
            Assert.That(timeline.Height, Is.Zero);
            Assert.That(timeline.Released, Is.False);
            Assert.That(timeline.Advance(0.14f, false), Is.False);
            Assert.That(timeline.Advance(0.02f, false), Is.True);
            Assert.That(timeline.Advance(1f, false), Is.False, "Release is reported only once.");
            Assert.That(timeline.Released, Is.True);
        }

        [Test]
        public void FishStaysUntilTheCatsLandThenFadesOut()
        {
            var timeline = Timeline(false);
            timeline.Advance(1f, false);
            timeline.Advance(5f, false);
            Assert.That(timeline.Alpha, Is.EqualTo(1f));
            Assert.That(timeline.Done, Is.False);

            timeline.Advance(0.075f, true);
            Assert.That(timeline.Alpha, Is.EqualTo(0.5f).Within(0.001f));
            timeline.Advance(0.08f, true);
            Assert.That(timeline.Alpha, Is.Zero);
            Assert.That(timeline.Done, Is.True);
        }

        [Test]
        public void ReducedMotionShowsAStillFishForAShorterTime()
        {
            var timeline = Timeline(true);
            Assert.That(timeline.Height, Is.Zero);
            Assert.That(timeline.Alpha, Is.EqualTo(1f));
            Assert.That(timeline.Advance(0.2f, false), Is.False);
            Assert.That(timeline.Bounce, Is.Zero);
            Assert.That(timeline.Advance(0.06f, false), Is.True);
        }

        private static LevelDef Level(params int[] stationColours)
        {
            var level = new LevelDef { Id = "lvl-9110", W = 5, H = 4, Cap = 4, EngineCells = 2 };
            level.Trains.Add(TestLevels.Train(0, 0, 0, 0, 1, 0, 2, 0));
            level.Trains.Add(TestLevels.Train(1, 1, 0, 1, 1, 1, 2, 1));
            foreach (var colour in stationColours)
                level.Timetable.Add(new TimetableEntry { Color = colour, Count = 3 });
            return level;
        }

        [Test]
        public void AutoTreatNamesTheOnlyOpenStationAndArmTreatServesIt()
        {
            var level = Level(0);
            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level), treatBoosters: 1);

            var station = sim.AutoTreatStationIndex();
            Assert.That(station, Is.GreaterThanOrEqualTo(0));
            Assert.That(sim.TreatBoosters, Is.EqualTo(1), "Asking must not spend or serve anything.");
            Assert.That(sim.ArmTreat(), Is.True);
            Assert.That(sim.TreatBoosters, Is.Zero);
            Assert.That(sim.Stations[station].Need, Is.LessThan(sim.Stations[station].Required));
        }

        [Test]
        public void AutoTreatIsNoneWhenTreatWouldArmInstead()
        {
            var level = Level(0, 1);
            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level), treatBoosters: 1);

            Assert.That(sim.AutoTreatStationIndex(), Is.EqualTo(-1));
            Assert.That(sim.ArmTreat(), Is.True);
            Assert.That(sim.TreatArmed, Is.True);
        }
    }
}
