using CatExpress.Core.Flow;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public sealed class FlowRulesTests
    {
        private static readonly string[] Ids = { "first", "second", "third" };

        [Test]
        public void FirstLaunchRoutesToGameAndLaterLaunchToMenu()
        {
            var save = new SaveData();
            Assert.That(FlowRules.StartsAtGame(save), Is.True);
            save.hasLaunched = true;
            Assert.That(FlowRules.StartsAtGame(save), Is.False);
        }

        [Test]
        public void ProgressUsesStableIdsAndDoesNotRegressOrSkip()
        {
            var save = new SaveData();
            FlowRules.RecordWin(save, Ids, 1);
            Assert.That(save.currentLevelId, Is.Empty);
            FlowRules.RecordWin(save, Ids, 0);
            Assert.That(save.currentLevelId, Is.EqualTo("second"));
            Assert.That(FlowRules.StartingLevelIndex(save, new[] { "third", "first", "second" }), Is.EqualTo(2));
            FlowRules.RecordWin(save, Ids, 0);
            Assert.That(save.currentLevelId, Is.EqualTo("second"));
            FlowRules.RecordWin(save, Ids, 1);
            FlowRules.RecordWin(save, Ids, 2);
            Assert.That(save.playlistCompleted, Is.True);
            Assert.That(save.currentLevelId, Is.EqualTo("third"));
            FlowRules.RecordWin(save, Ids, 0);
            Assert.That(save.currentLevelId, Is.EqualTo("third"));
        }

        [Test]
        public void RemovedSavedIdFallsBackAndCanAdvanceAfterAWin()
        {
            var save = new SaveData { currentLevelId = "removed" };
            Assert.That(FlowRules.StartingLevelIndex(save, Ids), Is.Zero);
            Assert.That(save.currentLevelId, Is.EqualTo("removed"));
            FlowRules.RecordWin(save, Ids, 0);
            Assert.That(save.currentLevelId, Is.EqualTo("second"));
        }

        [Test]
        public void ExtendingACompletedPlaylistResumesAtTheNextLevel()
        {
            var save = new SaveData { currentLevelId = "second", playlistCompleted = true };
            Assert.That(FlowRules.IsPlaylistComplete(save, Ids), Is.False);
            Assert.That(FlowRules.StartingLevelIndex(save, Ids), Is.EqualTo(2));
            FlowRules.RecordWin(save, Ids, 2);
            Assert.That(FlowRules.IsPlaylistComplete(save, Ids), Is.True);
            Assert.That(save.currentLevelId, Is.EqualTo("third"));
        }

        [Test]
        public void MemorySaveCopiesBothWays()
        {
            var store = new MemorySave();
            var save = new SaveData { currentLevelId = "first" };
            store.Save(save);
            save.currentLevelId = "changed";
            var loaded = store.Load();
            Assert.That(loaded.currentLevelId, Is.EqualTo("first"));
            loaded.currentLevelId = "changed";
            Assert.That(store.Load().currentLevelId, Is.EqualTo("first"));
        }

        [TestCase(0, false)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        public void ExitButtonsOnlyAppearFromLevelTwoOnwards(int levelIndex, bool expected)
        {
            Assert.That(FlowRules.AllowsExitButtons(levelIndex), Is.EqualTo(expected));
        }
    }
}
