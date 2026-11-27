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
    }
}
