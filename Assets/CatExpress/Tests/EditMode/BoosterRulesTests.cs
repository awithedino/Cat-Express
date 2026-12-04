using System;
using CatExpress.Core.Flow;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;
using CatExpress.Game;
using CatExpress.Levels;
using NUnit.Framework;
using UnityEngine;

namespace CatExpress.Tests
{
    public sealed class BoosterRulesTests
    {
        [Test]
        public void DefaultUnlockLevelsAndSinglePricesMatchConfig()
        {
            var tuning = EconomyTuning.Defaults();

            Assert.That(BoosterRules.UnlockLevel(BoosterType.Crane, tuning), Is.EqualTo(4));
            Assert.That(BoosterRules.UnlockLevel(BoosterType.StationBell, tuning), Is.EqualTo(9));
            Assert.That(BoosterRules.UnlockLevel(BoosterType.Treat, tuning), Is.EqualTo(16));

            Assert.That(BoosterRules.SinglePrice(BoosterType.Crane, tuning), Is.EqualTo(100));
            Assert.That(BoosterRules.SinglePrice(BoosterType.StationBell, tuning), Is.EqualTo(150));
            Assert.That(BoosterRules.SinglePrice(BoosterType.Treat, tuning), Is.EqualTo(200));
        }

        [Test]
        public void EnsureUnlockedForLevelGrantsFreeUseAndStockOncePerTier()
        {
            var tuning = EconomyTuning.Defaults();
            var save = tuning.NewSave();

            Assert.That(BoosterRules.EnsureUnlockedForLevel(save, 3, tuning), Is.False);
            Assert.That((save.craneUnlocked, save.stationBellUnlocked, save.treatUnlocked), Is.EqualTo((false, false, false)));
            Assert.That((save.crane, save.stationBell, save.treat), Is.EqualTo((0, 0, 0)));

            Assert.That(BoosterRules.EnsureUnlockedForLevel(save, 4, tuning), Is.True);
            Assert.That((save.craneUnlocked, save.firstCraneFree, save.crane), Is.EqualTo((true, true, 1)));
            Assert.That((save.stationBellUnlocked, save.treatUnlocked), Is.EqualTo((false, false)));

            // Calling again at level 4 must not double-grant.
            Assert.That(BoosterRules.EnsureUnlockedForLevel(save, 4, tuning), Is.False);
            Assert.That(save.crane, Is.EqualTo(1));

            // Spending both uses leaves 0 stock while remaining unlocked.
            Assert.That(EconomyRules.SpendBooster(save, BoosterType.Crane), Is.True);
            Assert.That(EconomyRules.SpendBooster(save, BoosterType.Crane), Is.True);
            Assert.That((save.firstCraneFree, save.crane), Is.EqualTo((false, 0)));
            Assert.That(BoosterRules.EnsureUnlockedForLevel(save, 9, tuning), Is.True);
            Assert.That((save.crane, save.firstCraneFree), Is.EqualTo((0, false)));
            Assert.That((save.stationBellUnlocked, save.firstStationBellFree, save.stationBell), Is.EqualTo((true, true, 1)));

            Assert.That(BoosterRules.EnsureUnlockedForLevel(save, 16, tuning), Is.True);
            Assert.That((save.treatUnlocked, save.firstTreatFree, save.treat), Is.EqualTo((true, true, 1)));
        }

        [Test]
        public void PendingBoosterTutorialTriggersOnceAtEachUnlockLevel()
        {
            var tuning = EconomyTuning.Defaults();
            var save = tuning.NewSave();

            Assert.That(TutorialRules.TryPendingBooster(true, 1, tuning, save, out _), Is.False);
            Assert.That(TutorialRules.TryPendingBooster(false, 4, tuning, save, out _), Is.False);

            Assert.That(TutorialRules.TryPendingBooster(true, 4, tuning, save, out var b4), Is.True);
            Assert.That(b4, Is.EqualTo(BoosterType.Crane));
            Assert.That(BoosterRules.MarkTutorialDone(save, BoosterType.Crane), Is.True);
            Assert.That(BoosterRules.MarkTutorialDone(save, BoosterType.Crane), Is.False);
            Assert.That(TutorialRules.TryPendingBooster(true, 4, tuning, save, out _), Is.False);

            Assert.That(TutorialRules.TryPendingBooster(true, 9, tuning, save, out var b9), Is.True);
            Assert.That(b9, Is.EqualTo(BoosterType.StationBell));
            Assert.That(BoosterRules.MarkTutorialDone(save, BoosterType.StationBell), Is.True);
            Assert.That(TutorialRules.TryPendingBooster(true, 9, tuning, save, out _), Is.False);

            Assert.That(TutorialRules.TryPendingBooster(true, 16, tuning, save, out var b16), Is.True);
            Assert.That(b16, Is.EqualTo(BoosterType.Treat));
            Assert.That(BoosterRules.MarkTutorialDone(save, BoosterType.Treat), Is.True);
            Assert.That(TutorialRules.TryPendingBooster(true, 16, tuning, save, out _), Is.False);
        }

        [Test]
        public void VersionThreeSaveMigratesToFourPreservingStockAndCoins()
        {
            var key = "cat-express.test." + Guid.NewGuid().ToString("N");
            try
            {
                PlayerPrefs.SetString(key,
                    "{\"version\":3,\"hasLaunched\":true,\"currentLevelId\":\"lvl-0028\",\"playlistCompleted\":false," +
                    "\"tutorialLevel1Done\":true,\"coins\":777,\"hearts\":4,\"nextHeartUtc\":0,\"firstRefillFree\":false," +
                    "\"crane\":2,\"stationBell\":3,\"treat\":1,\"firstCraneFree\":false,\"firstStationBellFree\":true,\"firstTreatFree\":false," +
                    "\"soundEnabled\":true,\"musicEnabled\":true,\"hapticsEnabled\":true,\"reducedMotion\":false}");

                var loaded = new PlayerPrefsSave(key).Load();
                Assert.That(loaded.version, Is.EqualTo(SaveData.CurrentVersion));
                Assert.That((loaded.coins, loaded.crane, loaded.stationBell, loaded.treat), Is.EqualTo((777, 2, 3, 1)));
                Assert.That((loaded.craneUnlocked, loaded.stationBellUnlocked, loaded.treatUnlocked), Is.EqualTo((false, false, false)));
                Assert.That((loaded.tutorialCraneDone, loaded.tutorialStationBellDone, loaded.tutorialTreatDone), Is.EqualTo((false, false, false)));
            }
            finally
            {
                PlayerPrefsSave.Clear(key);
            }
        }
    }
}
