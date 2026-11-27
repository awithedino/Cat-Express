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
            Assert.That(loaded.version, Is.EqualTo(2));
            Assert.That(loaded.currentLevelId, Is.EqualTo("lvl-0026"));
            Assert.That(loaded.playlistCompleted && loaded.hasLaunched, Is.True);
            Assert.That((loaded.coins, loaded.hearts, loaded.crane, loaded.extraLoop), Is.EqualTo((1000, 5, 1, 1)));
            Assert.That(loaded.firstRefillFree && loaded.soundEnabled && loaded.musicEnabled && loaded.hapticsEnabled, Is.True);
            Assert.That(loaded.reducedMotion, Is.False);
            store.Save(loaded);
            Assert.That(store.Load().currentLevelId, Is.EqualTo("lvl-0026"));
        }
    }
}
