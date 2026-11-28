using CatExpress.Core.Sim;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public sealed class SimulationGrantSlotsTests
    {
        [Test]
        public void GrantSlotsRaisesCapacityAndReportsItWithoutSpendingABooster()
        {
            var level = TestLevels.SampleLevel();
            var sim = new Simulation(level, stationBellBoosters: 2, treatBoosters: 3);
            var originalCap = sim.Cap;
            var layout = sim.Layout;

            sim.GrantSlots(3);

            Assert.That(sim.Cap, Is.EqualTo(originalCap + 3));
            Assert.That(sim.StationBellBoosters, Is.EqualTo(2));
            Assert.That(sim.TreatBoosters, Is.EqualTo(3));
            Assert.That(level.Cap, Is.EqualTo(originalCap));
            Assert.That(sim.Layout, Is.SameAs(layout));
            Assert.That(sim.PendingEvents, Is.EqualTo(1));
            Assert.That(sim.TryDequeueEvent(out var extended), Is.True);
            Assert.That(extended.Kind, Is.EqualTo(SimEventKind.LoopExtended));
            Assert.That(extended.Value, Is.EqualTo(sim.Cap));
            Assert.That(sim.PendingEvents, Is.Zero);
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void GrantSlotsIgnoresNonpositiveAmounts(int cars)
        {
            var level = TestLevels.SampleLevel();
            var sim = new Simulation(level, stationBellBoosters: 2, treatBoosters: 3);

            sim.GrantSlots(cars);

            Assert.That(sim.Cap, Is.EqualTo(level.Cap));
            Assert.That(sim.StationBellBoosters, Is.EqualTo(2));
            Assert.That(sim.TreatBoosters, Is.EqualTo(3));
            Assert.That(sim.PendingEvents, Is.Zero);
        }
    }
}
