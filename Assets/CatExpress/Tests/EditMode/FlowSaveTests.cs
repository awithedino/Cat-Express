using System;
using CatExpress.Core.Flow;
using CatExpress.Game;
using NUnit.Framework;
using UnityEngine;

namespace CatExpress.Tests
{
    public sealed class FlowSaveTests
    {
        private string key;

        [SetUp]
        public void SetUp() => key = "cat-express.test." + Guid.NewGuid().ToString("N");

        [TearDown]
        public void TearDown() => PlayerPrefsSave.Clear(key);

        [Test]
        public void SecondSaveReplacesTheFirst()
        {
            var store = new PlayerPrefsSave(key);
            store.Save(new SaveData { hasLaunched = true, currentLevelId = "one" });
            store.Save(new SaveData { hasLaunched = true, currentLevelId = "two", playlistCompleted = true });
            var loaded = store.Load();
            Assert.That(loaded.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.hasLaunched, Is.True);
            Assert.That(loaded.currentLevelId, Is.EqualTo("two"));
            Assert.That(loaded.playlistCompleted, Is.True);
        }

        [Test]
        public void VersionZeroMigratesWithoutDiscardingProgress()
        {
            PlayerPrefs.SetString(key, "{\"version\":0,\"hasLaunched\":true,\"currentLevelId\":\"one\"}");
            var loaded = new PlayerPrefsSave(key).Load();
            Assert.That(loaded.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.hasLaunched, Is.True);
            Assert.That(loaded.currentLevelId, Is.EqualTo("one"));
            Assert.That(loaded.playlistCompleted, Is.False);
        }

        [Test]
        public void VersionOnePreservesProgressAndAddsEconomyDefaults()
        {
            PlayerPrefs.SetString(key, "{\"version\":1,\"hasLaunched\":true,\"currentLevelId\":\"lvl-0026\",\"playlistCompleted\":true}");
            var store = new PlayerPrefsSave(key);
            var loaded = store.Load();
            Assert.That(loaded.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.currentLevelId, Is.EqualTo("lvl-0026"));
            Assert.That(loaded.playlistCompleted && loaded.hasLaunched, Is.True);
            Assert.That((loaded.coins, loaded.hearts, loaded.crane, loaded.stationBell, loaded.treat), Is.EqualTo((1000, 5, 0, 0, 0)));
            Assert.That(loaded.firstRefillFree && loaded.firstCraneFree && loaded.firstStationBellFree && loaded.firstTreatFree, Is.True);
            Assert.That(loaded.craneUnlocked || loaded.stationBellUnlocked || loaded.treatUnlocked, Is.False);
            Assert.That(loaded.tutorialCraneDone || loaded.tutorialStationBellDone || loaded.tutorialTreatDone, Is.False);
            Assert.That(loaded.soundEnabled && loaded.musicEnabled && loaded.hapticsEnabled, Is.True);
            Assert.That(loaded.reducedMotion, Is.False);
            store.Save(loaded);
            Assert.That(store.Load().currentLevelId, Is.EqualTo("lvl-0026"));
        }

        [Test]
        public void VersionTwoMigratesExtraLoopToStationBellAndAddsTreat()
        {
            PlayerPrefs.SetString(key,
                "{\"version\":2,\"hasLaunched\":true,\"currentLevelId\":\"lvl-0020\",\"playlistCompleted\":false," +
                "\"coins\":550,\"hearts\":4,\"nextHeartUtc\":0,\"firstRefillFree\":false,\"crane\":3,\"extraLoop\":7," +
                "\"soundEnabled\":true,\"musicEnabled\":false,\"hapticsEnabled\":true,\"reducedMotion\":true}");
            var loaded = new PlayerPrefsSave(key).Load();
            Assert.That(loaded.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That((loaded.coins, loaded.hearts, loaded.crane, loaded.stationBell, loaded.treat), Is.EqualTo((550, 4, 3, 7, 0)));
            Assert.That(loaded.firstCraneFree && loaded.firstStationBellFree && loaded.firstTreatFree, Is.True);
            Assert.That(loaded.craneUnlocked || loaded.stationBellUnlocked || loaded.treatUnlocked, Is.False);
            Assert.That((loaded.musicEnabled, loaded.reducedMotion), Is.EqualTo((false, true)));
        }
    }
}
