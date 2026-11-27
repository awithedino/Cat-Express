using System;
using System.IO;
using CatExpress.Core.Flow;
using CatExpress.Game;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public sealed class TutorialSaveTests
    {
        private string directory;
        private string path;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "CatExpressTutorialTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, "save.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }

        [Test]
        public void SaveRoundTripKeepsTheCompletedTutorial()
        {
            var store = new JsonFileSave(path);
            store.Save(new SaveData { tutorialLevel1Done = true });

            Assert.That(store.Load().tutorialLevel1Done, Is.True);
        }

        [Test]
        public void OldVersionTwoSaveDefaultsToAnUnfinishedTutorial()
        {
            File.WriteAllText(path,
                "{\"version\":2,\"hasLaunched\":true,\"currentLevelId\":\"lvl-0017\",\"playlistCompleted\":false," +
                "\"coins\":987,\"hearts\":4,\"nextHeartUtc\":123,\"firstRefillFree\":true,\"crane\":1,\"extraLoop\":1," +
                "\"soundEnabled\":true,\"musicEnabled\":true,\"hapticsEnabled\":true,\"reducedMotion\":false}");

            var loaded = new JsonFileSave(path).Load();

            Assert.That(loaded.version, Is.EqualTo(2));
            Assert.That(loaded.tutorialLevel1Done, Is.False);
            Assert.That(loaded.hasLaunched, Is.True);
            Assert.That(loaded.currentLevelId, Is.EqualTo("lvl-0017"));
            Assert.That(loaded.coins, Is.EqualTo(987));
            Assert.That(File.Exists(path + ".corrupt"), Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CopyPreservesTheTutorialFlag(bool done)
        {
            var original = new SaveData { tutorialLevel1Done = done };

            Assert.That(original.Copy().tutorialLevel1Done, Is.EqualTo(done));
        }
    }
}
