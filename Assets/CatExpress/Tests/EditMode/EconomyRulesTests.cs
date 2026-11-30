using CatExpress.Core.Flow;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public sealed class EconomyRulesTests
    {
        private readonly EconomyTuning tuning = EconomyTuning.Defaults();

        [Test]
        public void HeartRefillTracksUtcAndCapsAfterOfflineTime()
        {
            var save = tuning.NewSave();
            Assert.That(EconomyRules.LoseHeart(save, tuning, 10000000), Is.True);
            Assert.That(save.nextHeartUtc, Is.EqualTo(11800000));
            Assert.That(EconomyRules.LoseHeart(save, tuning, 10100000), Is.True);
            var before = new EconomySnapshot(save, tuning, 11799999);
            Assert.That((before.Hearts, before.SecondsToHeart), Is.EqualTo((3, 1)));
            EconomyRules.Refresh(save, tuning, 11800000);
            Assert.That(save.hearts, Is.EqualTo(4));
            EconomyRules.Refresh(save, tuning, 10000000);
            Assert.That(save.hearts, Is.EqualTo(4));
            EconomyRules.Refresh(save, tuning, 100000000);
            Assert.That((save.hearts, save.nextHeartUtc), Is.EqualTo((5, 0L)));
        }

        [Test]
        public void FirstRefillIsFreeThenFullRefillCostsCoins()
        {
            var save = tuning.NewSave();
            Assert.That(EconomyRules.Refill(save, tuning, 100), Is.False);
            EconomyRules.LoseHeart(save, tuning, 100);
            Assert.That(EconomyRules.Refill(save, tuning, 100), Is.True);
            Assert.That((save.hearts, save.coins, save.firstRefillFree), Is.EqualTo((5, 1000, false)));
            EconomyRules.LoseHeart(save, tuning, 100);
            Assert.That(EconomyRules.Refill(save, tuning, 100), Is.True);
            Assert.That(save.coins, Is.EqualTo(700));
            EconomyRules.LoseHeart(save, tuning, 100);
            save.coins = 299;
            Assert.That(EconomyRules.Refill(save, tuning, 100), Is.False);
            Assert.That((save.hearts, save.coins), Is.EqualTo((4, 299)));
        }

        [Test]
        public void PurchasesGrantsAndSpendingUseFreeFirstUseThenStock()
        {
            var save = tuning.NewSave();
            Assert.That((save.crane, save.stationBell, save.treat), Is.EqualTo((0, 0, 0)));
            Assert.That(save.firstCraneFree || save.firstStationBellFree || save.firstTreatFree, Is.False);
            Assert.That(EconomyRules.Buy(save, 200, 2, 1, 3), Is.True);
            Assert.That((save.coins, save.crane, save.stationBell, save.treat), Is.EqualTo((800, 2, 1, 3)));
            Assert.That(EconomyRules.Buy(save, -1, 1, 0, 0), Is.False);
            Assert.That(EconomyRules.Buy(save, 801, 1, 0, 0), Is.False);
            Assert.That(EconomyRules.Grant(save, 100, 0, 1, 2), Is.True);
            Assert.That((save.coins, save.crane, save.stationBell, save.treat), Is.EqualTo((900, 2, 2, 5)));

            save.firstCraneFree = true;
            save.firstStationBellFree = true;
            save.firstTreatFree = true;

            // First spend of each booster consumes the free flag without reducing stock.
            Assert.That(EconomyRules.SpendBooster(save, BoosterType.Crane), Is.True);
            Assert.That((save.firstCraneFree, save.crane), Is.EqualTo((false, 2)));
            Assert.That(EconomyRules.SpendBooster(save, BoosterType.Crane), Is.True);
            Assert.That(save.crane, Is.EqualTo(1));

            Assert.That(EconomyRules.SpendBooster(save, BoosterType.StationBell), Is.True);
            Assert.That((save.firstStationBellFree, save.stationBell), Is.EqualTo((false, 2)));
            Assert.That(EconomyRules.SpendBooster(save, BoosterType.StationBell), Is.True);
            Assert.That(save.stationBell, Is.EqualTo(1));

            Assert.That(EconomyRules.SpendBooster(save, BoosterType.Treat), Is.True);
            Assert.That((save.firstTreatFree, save.treat), Is.EqualTo((false, 5)));
            Assert.That(EconomyRules.SpendBooster(save, BoosterType.Treat), Is.True);
            Assert.That(save.treat, Is.EqualTo(4));

            save.crane = 0;
            Assert.That(EconomyRules.SpendBooster(save, BoosterType.Crane), Is.False);
            Assert.That(EconomyRules.Grant(save, int.MaxValue, 0, 0, 0), Is.False);
        }

        [Test]
        public void GrantHeartAndLossRespectBounds()
        {
            var save = tuning.NewSave();
            Assert.That(EconomyRules.GrantHeart(save, tuning, 100), Is.False);
            for (var i = 0; i < 5; i++) Assert.That(EconomyRules.LoseHeart(save, tuning, 100), Is.True);
            Assert.That(EconomyRules.LoseHeart(save, tuning, 100), Is.False);
            Assert.That(EconomyRules.GrantHeart(save, tuning, 100), Is.True);
            Assert.That(save.hearts, Is.EqualTo(1));
        }

        [Test]
        public void BoosterDescriptionsAreNonEmptyForAllBoosters()
        {
            Assert.That(BoosterRules.Description(BoosterType.Crane), Is.Not.Empty);
            Assert.That(BoosterRules.Description(BoosterType.StationBell), Is.Not.Empty);
            Assert.That(BoosterRules.Description(BoosterType.Treat), Is.Not.Empty);
        }
    }
}
