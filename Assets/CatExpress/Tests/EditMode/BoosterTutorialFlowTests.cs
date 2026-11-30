using System.Collections.Generic;
using System.IO;
using CatExpress.Core.Flow;
using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;
using CatExpress.Levels;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public sealed class BoosterTutorialFlowTests
    {
        private const double HintDelay = 2.0;
        private const double CelebrateDuration = 1.5;

        [Test]
        public void CraneTutorialFlowsThroughIntroBoosterTargetAndCelebrateAndSupportsDisarm()
        {
            var flow = new BoosterTutorialFlow(BoosterType.Crane, targetTrainId: 1, targetStationIndex: -1, HintDelay, CelebrateDuration);
            Assert.That(flow.Step, Is.EqualTo(BoosterTutorialStep.Inactive));

            flow.Begin();
            Assert.That(flow.Step, Is.EqualTo(BoosterTutorialStep.Intro));
            Assert.That(flow.GameFrozen, Is.True);
            Assert.That(flow.SpotlightBooster, Is.True);
            Assert.That(flow.Taps, Is.EqualTo(TutorialTaps.None));

            flow.Tick(HintDelay);
            Assert.That(flow.HintVisible, Is.True);

            flow.Tap();
            Assert.That(flow.Step, Is.EqualTo(BoosterTutorialStep.TapBooster));
            Assert.That(flow.GameFrozen, Is.False);
            Assert.That(flow.HandVisible, Is.True);
            Assert.That(flow.AllowedBooster, Is.EqualTo(BoosterType.Crane));

            // Disarming or wrong booster arming does not break the state machine.
            flow.BoosterArmedChanged(BoosterType.Treat, true);
            Assert.That(flow.Step, Is.EqualTo(BoosterTutorialStep.TapBooster));

            flow.BoosterArmedChanged(BoosterType.Crane, true);
            Assert.That(flow.Step, Is.EqualTo(BoosterTutorialStep.TapTarget));
            Assert.That(flow.SpotlightTrain, Is.True);
            Assert.That(flow.Taps, Is.EqualTo(TutorialTaps.OnlyTrain));
            Assert.That(flow.AllowedTrainId, Is.EqualTo(1));

            // Cancelling Crane returns to TapBooster.
            flow.BoosterArmedChanged(BoosterType.Crane, false);
            Assert.That(flow.Step, Is.EqualTo(BoosterTutorialStep.TapBooster));

            flow.BoosterArmedChanged(BoosterType.Crane, true);
            flow.BoosterUsed(BoosterType.Crane);
            Assert.That(flow.Step, Is.EqualTo(BoosterTutorialStep.Celebrate));
            Assert.That(flow.ProudPose, Is.True);

            flow.Tick(CelebrateDuration);
            Assert.That(flow.Step, Is.EqualTo(BoosterTutorialStep.Done));
            Assert.That(flow.Finished, Is.True);
        }

        [Test]
        public void StationBellTutorialCompletesDirectlyFromTapBooster()
        {
            var flow = new BoosterTutorialFlow(BoosterType.StationBell, -1, -1, HintDelay, CelebrateDuration);
            flow.Begin();
            flow.Tap();
            Assert.That(flow.Step, Is.EqualTo(BoosterTutorialStep.TapBooster));
            Assert.That(flow.AllowedBooster, Is.EqualTo(BoosterType.StationBell));

            flow.BoosterUsed(BoosterType.StationBell);
            Assert.That(flow.Step, Is.EqualTo(BoosterTutorialStep.Celebrate));

            flow.Tap();
            Assert.That(flow.Finished, Is.True);
        }

        [Test]
        public void TreatTutorialTargetsStationAndAlsoHandlesAutoFire()
        {
            var flow = new BoosterTutorialFlow(BoosterType.Treat, -1, targetStationIndex: 2, HintDelay, CelebrateDuration);
            flow.Begin();
            flow.Tap();
            flow.BoosterArmedChanged(BoosterType.Treat, true);
            Assert.That(flow.Step, Is.EqualTo(BoosterTutorialStep.TapTarget));
            Assert.That(flow.SpotlightStation, Is.True);
            Assert.That(flow.Taps, Is.EqualTo(TutorialTaps.OnlyStation));
            Assert.That(flow.AllowedStationIndex, Is.EqualTo(2));

            flow.BoosterUsed(BoosterType.Treat);
            Assert.That(flow.Step, Is.EqualTo(BoosterTutorialStep.Celebrate));

            // Single-open-station auto-fire transitions directly from TapBooster -> Celebrate.
            var autoFlow = new BoosterTutorialFlow(BoosterType.Treat, -1, 0, HintDelay, CelebrateDuration);
            autoFlow.Begin();
            autoFlow.Tap();
            autoFlow.BoosterUsed(BoosterType.Treat);
            Assert.That(autoFlow.Step, Is.EqualTo(BoosterTutorialStep.Celebrate));
        }

        [Test]
        public void UnlockLevelsFourNineAndSixteenHaveValidBoosterTargets()
        {
            var issues = new List<ValidationIssue>();
            var l4 = LevelReader.Read(File.ReadAllText("Assets/CatExpress/Data/Levels/lvl-0027.json"), issues).Def;
            var sim4 = new Simulation(l4, ReferenceLayout.ComputePaired(l4), craneBoosters: 1, freeCrane: true);
            var targetTrain = BoosterTutorialTargets.FindCraneTargetTrainId(sim4);
            Assert.That(targetTrain, Is.GreaterThanOrEqualTo(0), "Level 4 (lvl-0027) must have a valid Crane target.");

            var l9 = LevelReader.Read(File.ReadAllText("Assets/CatExpress/Data/Levels/lvl-0032.json"), issues).Def;
            var sim9 = new Simulation(l9, ReferenceLayout.ComputePaired(l9), stationBellBoosters: 1, freeStationBell: true);
            Assert.That(BoosterTutorialTargets.CanRunStationBell(sim9), Is.True, "Level 9 (lvl-0032) must allow Station Bell at start.");

            var l16 = LevelReader.Read(File.ReadAllText("Assets/CatExpress/Data/Levels/lvl-0034.json"), issues).Def;
            var sim16 = new Simulation(l16, ReferenceLayout.ComputePaired(l16), treatBoosters: 1, freeTreat: true);
            var targetStation = BoosterTutorialTargets.FindTreatTargetStationIndex(sim16);
            Assert.That(targetStation, Is.GreaterThanOrEqualTo(0), "Level 16 (lvl-0034) must have a valid Treat target.");
        }
    }
}
