using System.Collections.Generic;
using CatExpress.Core.Bots;
using CatExpress.Core.Layout;
using CatExpress.Core.Sim;
using CatExpress.Levels;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public class PlaylistReplayTests
    {
        private static IEnumerable<TestCaseData> ProductionSolutions()
        {
            foreach (var document in TestLevels.ProductionLevels())
                yield return new TestCaseData(document).SetName("Gdd_19_5_StoredSolutionWins_" + document.Id);
        }

        [TestCaseSource(nameof(ProductionSolutions))]
        public void Gdd_19_5_StoredSolutionWinsOnThePairedLayout(LevelDocument document)
        {
            var sim = new Simulation(document.Def, ReferenceLayout.ComputePaired(document.Def));
            var bot = new ReplayBot(document.SolutionTaps, TapPolicy.Settled);

            while (!sim.Ended && sim.Ticks < SoftLockProbe.MaxTicks)
            {
                bot.TryTap(sim);
                Assert.IsFalse(bot.Refused, "Stored tap refused at tick " + sim.Ticks);
                sim.Tick();
            }

            Assert.IsTrue(bot.Finished);
            Assert.IsTrue(sim.Won, "Replay stopped at tick " + sim.Ticks);
        }
    }
}
