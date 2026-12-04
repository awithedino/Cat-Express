using System;
using CatExpress.Core.Flow;
using CatExpress.Game;
using NUnit.Framework;
using UnityEngine;

namespace CatExpress.Tests
{
    public sealed class TutorialSaveTests
    {
        private string key;

        [SetUp]
        public void SetUp() => key = "cat-express.test." + Guid.NewGuid().ToString("N");

        [TearDown]
        public void TearDown() => PlayerPrefsSave.Clear(key);

        [Test]
        public void SaveRoundTripKeepsTheCompletedTutorial()
        {
            var store = new PlayerPrefsSave(key);
            store.Save(new SaveData { tutorialLevel1Done = true });

            Assert.That(store.Load().tutorialLevel1Done, Is.True);
        }

        [Test]
        public void OldVersionTwoSaveDefaultsToAnUnfinishedTutorial()
        {
            PlayerPrefs.SetString(key,
                "{\"version\":2,\"hasLaunched\":true,\"currentLevelId\":\"lvl-0017\",\"playlistCompleted\":false," +
                "\"coins\":987,\"hearts\":4,\"nextHeartUtc\":123,\"firstRefillFree\":true,\"crane\":1,\"extraLoop\":1," +
                "\"soundEnabled\":true,\"musicEnabled\":true,\"hapticsEnabled\":true,\"reducedMotion\":false}");

            var loaded = new PlayerPrefsSave(key).Load();

            Assert.That(loaded.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.tutorialLevel1Done, Is.False);
            Assert.That(loaded.hasLaunched, Is.True);
            Assert.That(loaded.currentLevelId, Is.EqualTo("lvl-0017"));
            Assert.That(loaded.coins, Is.EqualTo(987));
            Assert.That(PlayerPrefs.HasKey(key + ".corrupt"), Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CopyPreservesTheTutorialFlag(bool done)
        {
            var original = new SaveData { tutorialLevel1Done = done };

            Assert.That(original.Copy().tutorialLevel1Done, Is.EqualTo(done));
        }

        [Test]
        public void NamedTutorialsRoundTripAndMigrateFromVersionFourWithoutAliasing()
        {
            var store = new PlayerPrefsSave(key);
            var original = new SaveData();
            original.completedTutorials.Add("obstacle:tunnel");
            var copy = original.Copy();
            copy.completedTutorials.Add("obstacle:locked-train");

            Assert.That(original.completedTutorials, Is.EqualTo(new[] { "obstacle:tunnel" }));

            store.Save(copy);
            var roundTripped = store.Load();
            Assert.That(roundTripped.completedTutorials, Is.EqualTo(new[] { "obstacle:tunnel", "obstacle:locked-train" }));

            PlayerPrefs.SetString(key,
                "{\"version\":4,\"hasLaunched\":true,\"currentLevelId\":\"lvl-0027\",\"playlistCompleted\":false," +
                "\"tutorialLevel1Done\":true,\"coins\":1000,\"hearts\":5,\"nextHeartUtc\":0,\"firstRefillFree\":true," +
                "\"crane\":1,\"stationBell\":0,\"treat\":0,\"firstCraneFree\":true,\"firstStationBellFree\":false,\"firstTreatFree\":false," +
                "\"craneUnlocked\":true,\"stationBellUnlocked\":false,\"treatUnlocked\":false," +
                "\"tutorialCraneDone\":false,\"tutorialStationBellDone\":false,\"tutorialTreatDone\":false," +
                "\"soundEnabled\":true,\"musicEnabled\":true,\"hapticsEnabled\":true,\"reducedMotion\":false}");

            var migrated = store.Load();
            Assert.That(migrated.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(migrated.completedTutorials, Is.Not.Null);
            Assert.That(migrated.completedTutorials, Is.Empty);
        }
    }
}
