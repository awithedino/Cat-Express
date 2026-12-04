using CatExpress.Core.Flow;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public sealed class TutorialRulesTests
    {
        [TestCase(true, 0, false, true)]
        [TestCase(true, 0, true, false)]
        [TestCase(true, 1, false, false)]
        [TestCase(true, 1, true, false)]
        [TestCase(false, 0, false, false)]
        [TestCase(false, 0, true, false)]
        [TestCase(false, 1, false, false)]
        [TestCase(false, 1, true, false)]
        public void OnlyAnUnfinishedFirstLevelInAnAppSessionRunsTheTutorial(bool appSession, int levelIndex,
            bool done, bool expected)
        {
            Assert.That(TutorialRules.ShouldRun(appSession, levelIndex, done), Is.EqualTo(expected));
        }

        [Test]
        public void NamedAndObstacleTutorialsReplayUntilMarkedDone()
        {
            var save = new SaveData();
            const string obstacleId = "obstacle:blocker";

            Assert.That(TutorialRules.IsTutorialDone(save, obstacleId), Is.False);
            Assert.That(TutorialRules.ShouldRunTutorial(false, save, obstacleId), Is.False);
            Assert.That(TutorialRules.ShouldRunTutorial(true, save, obstacleId), Is.True);

            Assert.That(TutorialRules.MarkTutorialDone(save, obstacleId), Is.True);
            Assert.That(TutorialRules.MarkTutorialDone(save, obstacleId), Is.False);
            Assert.That(TutorialRules.IsTutorialDone(save, obstacleId), Is.True);
            Assert.That(TutorialRules.ShouldRunTutorial(true, save, obstacleId), Is.False);
        }
    }
}
