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
        public void PurchasesGrantsAndSpendingRejectInvalidOrInsufficientInputs()
        {
            var save = tuning.NewSave();
            Assert.That(EconomyRules.Buy(save, 200, 2, 1), Is.True);
            Assert.That((save.coins, save.crane, save.extraLoop), Is.EqualTo((800, 3, 2)));
            Assert.That(EconomyRules.Buy(save, -1, 1, 0), Is.False);
            Assert.That(EconomyRules.Buy(save, 801, 1, 0), Is.False);
            Assert.That(EconomyRules.Grant(save, 100, 0, 1), Is.True);
            Assert.That(EconomyRules.SpendBooster(save, true), Is.True);
            Assert.That((save.coins, save.crane, save.extraLoop), Is.EqualTo((900, 2, 3)));
            save.crane = 0;
            Assert.That(EconomyRules.SpendBooster(save, true), Is.False);
            Assert.That(EconomyRules.Grant(save, int.MaxValue, 0, 0), Is.False);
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
    }
}
