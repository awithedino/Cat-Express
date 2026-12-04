using System;
using CatExpress.Core.Flow;
using CatExpress.Game;
using NUnit.Framework;
using UnityEngine;

namespace CatExpress.Tests
{
    public sealed class PlayerPrefsSaveTests
    {
        private static readonly EconomyTuning Tuning = new EconomyTuning(
            maxHearts: 7, refillSeconds: 1800, refillPrice: 300, startingCoins: 250,
            startingCrane: 2, startingStationBell: 3, startingTreat: 4, winCoins: 20, perfectCoins: 10);

        private string key;
        private string CorruptKey => key + ".corrupt";

        [SetUp]
        public void SetUp() => key = "cat-express.test." + Guid.NewGuid().ToString("N");

        [TearDown]
        public void TearDown() => PlayerPrefsSave.Clear(key);

        [Test]
        public void MissingKeyReturnsFreshProgressWithConfiguredDefaults()
        {
            var loaded = new PlayerPrefsSave(key, Tuning).Load();

            Assert.That(loaded.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.hasLaunched, Is.False);
            Assert.That(loaded.currentLevelId, Is.Empty);
            Assert.That(loaded.tutorialLevel1Done, Is.False);
            AssertEconomyDefaults(loaded);
            Assert.That(PlayerPrefs.HasKey(key), Is.False);
        }

        [Test]
        public void SaveRoundTripsEveryFieldThroughOneStringKey()
        {
            var expected = new SaveData
            {
                hasLaunched = true,
                currentLevelId = "lvl-0026",
                playlistCompleted = true,
                tutorialLevel1Done = true,
                coins = 456,
                hearts = 3,
                nextHeartUtc = 1_795_000_000_000L,
                firstRefillFree = false,
                crane = 4,
                stationBell = 5,
                treat = 6,
                firstCraneFree = false,
                firstStationBellFree = false,
                firstTreatFree = true,
                soundEnabled = false,
                musicEnabled = false,
                hapticsEnabled = false,
                reducedMotion = true
            };
            new PlayerPrefsSave(key).Save(expected);

            var loaded = new PlayerPrefsSave(key).Load();

            Assert.That(PlayerPrefs.GetString(key), Is.Not.Empty);
            Assert.That(PlayerPrefs.HasKey(CorruptKey), Is.False);
            Assert.That(loaded.version, Is.EqualTo(expected.version));
            Assert.That(loaded.hasLaunched, Is.EqualTo(expected.hasLaunched));
            Assert.That(loaded.currentLevelId, Is.EqualTo(expected.currentLevelId));
            Assert.That(loaded.playlistCompleted, Is.EqualTo(expected.playlistCompleted));
            Assert.That(loaded.tutorialLevel1Done, Is.EqualTo(expected.tutorialLevel1Done));
            Assert.That(loaded.coins, Is.EqualTo(expected.coins));
            Assert.That(loaded.hearts, Is.EqualTo(expected.hearts));
            Assert.That(loaded.nextHeartUtc, Is.EqualTo(expected.nextHeartUtc));
            Assert.That(loaded.firstRefillFree, Is.EqualTo(expected.firstRefillFree));
            Assert.That(loaded.crane, Is.EqualTo(expected.crane));
            Assert.That(loaded.stationBell, Is.EqualTo(expected.stationBell));
            Assert.That(loaded.treat, Is.EqualTo(expected.treat));
            Assert.That(loaded.firstCraneFree, Is.EqualTo(expected.firstCraneFree));
            Assert.That(loaded.firstStationBellFree, Is.EqualTo(expected.firstStationBellFree));
            Assert.That(loaded.firstTreatFree, Is.EqualTo(expected.firstTreatFree));
            Assert.That(loaded.soundEnabled, Is.EqualTo(expected.soundEnabled));
            Assert.That(loaded.musicEnabled, Is.EqualTo(expected.musicEnabled));
            Assert.That(loaded.hapticsEnabled, Is.EqualTo(expected.hapticsEnabled));
            Assert.That(loaded.reducedMotion, Is.EqualTo(expected.reducedMotion));
        }

        [Test]
        public void VersionOneAddsEconomyDefaultsAndPreservesProgress()
        {
            PlayerPrefs.SetString(key, "{\"version\":1,\"hasLaunched\":true,\"currentLevelId\":\"lvl-0026\",\"playlistCompleted\":true}");

            var loaded = new PlayerPrefsSave(key, Tuning).Load();

            Assert.That(loaded.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.currentLevelId, Is.EqualTo("lvl-0026"));
            Assert.That(loaded.hasLaunched, Is.True);
            Assert.That(loaded.playlistCompleted, Is.True);
            Assert.That(loaded.tutorialLevel1Done, Is.False);
            AssertEconomyDefaults(loaded);
        }

        [TestCase("not json")]
        [TestCase("{\"version\":4,\"coins\":\"invalid\"}")]
        public void CorruptValueIsPreservedAndFreshProgressIsReturned(string raw)
        {
            PlayerPrefs.SetString(key, raw);

            var loaded = new PlayerPrefsSave(key, Tuning).Load();

            Assert.That(loaded.hasLaunched, Is.False);
            Assert.That(loaded.currentLevelId, Is.Empty);
            AssertEconomyDefaults(loaded);
            Assert.That(PlayerPrefs.GetString(CorruptKey), Is.EqualTo(raw));
            Assert.That(PlayerPrefs.GetString(key), Is.EqualTo(raw));
        }

        [Test]
        public void NewerVersionIsRejectedWithoutBeingTreatedAsCorrupt()
        {
            var newer = $"{{\"version\":{SaveData.CurrentVersion + 1}}}";
            PlayerPrefs.SetString(key, newer);

            Assert.Throws<NotSupportedException>(() => new PlayerPrefsSave(key).Load());

            Assert.That(PlayerPrefs.GetString(key), Is.EqualTo(newer));
            Assert.That(PlayerPrefs.HasKey(CorruptKey), Is.False);
        }

        [Test]
        public void ClearRemovesProgressAndTheCorruptBackup()
        {
            new PlayerPrefsSave(key).Save(new SaveData { hasLaunched = true });
            PlayerPrefs.SetString(CorruptKey, "old corrupt save");

            PlayerPrefsSave.Clear(key);

            Assert.That(PlayerPrefs.HasKey(key), Is.False);
            Assert.That(PlayerPrefs.HasKey(CorruptKey), Is.False);
        }

        [Test]
        public void SavingAfterACorruptLoadReplacesProgressAndPreservesTheBackup()
        {
            const string raw = "not json";
            PlayerPrefs.SetString(key, raw);
            var store = new PlayerPrefsSave(key);
            Assert.That(store.Load().hasLaunched, Is.False);

            store.Save(new SaveData { hasLaunched = true, currentLevelId = "lvl-0018" });

            var loaded = store.Load();
            Assert.That(loaded.hasLaunched, Is.True);
            Assert.That(loaded.currentLevelId, Is.EqualTo("lvl-0018"));
            Assert.That(PlayerPrefs.GetString(CorruptKey), Is.EqualTo(raw));
        }

        private static void AssertEconomyDefaults(SaveData loaded)
        {
            Assert.That(loaded.coins, Is.EqualTo(Tuning.StartingCoins));
            Assert.That(loaded.hearts, Is.EqualTo(Tuning.MaxHearts));
            Assert.That(loaded.nextHeartUtc, Is.Zero);
            Assert.That(loaded.firstRefillFree, Is.True);
            Assert.That(loaded.crane, Is.EqualTo(Tuning.StartingCrane));
            Assert.That(loaded.stationBell, Is.EqualTo(Tuning.StartingStationBell));
            Assert.That(loaded.treat, Is.EqualTo(Tuning.StartingTreat));
            Assert.That(loaded.firstCraneFree, Is.True);
            Assert.That(loaded.firstStationBellFree, Is.True);
            Assert.That(loaded.firstTreatFree, Is.True);
            Assert.That(loaded.soundEnabled, Is.True);
            Assert.That(loaded.musicEnabled, Is.True);
            Assert.That(loaded.hapticsEnabled, Is.True);
            Assert.That(loaded.reducedMotion, Is.False);
        }
    }
}
