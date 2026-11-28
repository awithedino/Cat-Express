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

            Assert.That(loaded.version, Is.EqualTo(3));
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
    }
}
