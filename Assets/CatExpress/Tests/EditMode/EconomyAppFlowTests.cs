using System;
using System.Reflection;
using CatExpress.Core.Flow;
using CatExpress.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CatExpress.Tests
{
    public sealed class EconomyAppFlowTests
    {
        private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
        private LevelDatabase database;
        private TextAsset first;
        private TextAsset second;

        [SetUp]
        public void SetUp()
        {
            ResetFlow();
            first = new TextAsset("{}"); first.name = "first";
            second = new TextAsset("{}"); second.name = "second";
            database = ScriptableObject.CreateInstance<LevelDatabase>();
            typeof(LevelDatabase).GetField("levels", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(database, new[] { first, second });
        }

        [TearDown]
        public void TearDown()
        {
            ResetFlow();
            Object.DestroyImmediate(database);
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }

        [Test]
        public void WinPaysOnceTogetherWithProgressAndSettingsPersist()
        {
            var store = new MemorySave();
            Install(store);
            AppFlow.RecordWin(database, 0, 0);
            Assert.That(store.Load().currentLevelId, Is.EqualTo("second"));
            Assert.That(AppFlow.Economy.Coins, Is.EqualTo(1030));
            AppFlow.RecordWin(database, 0, 0);
            Assert.That(AppFlow.Economy.Coins, Is.EqualTo(1030));
            AppFlow.RecordWin(database, 1, 1);
            Assert.That(AppFlow.Economy.Coins, Is.EqualTo(1050));
            AppFlow.RecordWin(database, 1, 0);
            Assert.That(AppFlow.Economy.Coins, Is.EqualTo(1050));
            AppFlow.SetSettings(false, false, true, true);
            var saved = store.Load();
            Assert.That((saved.soundEnabled, saved.musicEnabled, saved.hapticsEnabled, saved.reducedMotion),
                Is.EqualTo((false, false, true, true)));
        }

        [Test]
        public void FailedSaveDoesNotPublishPurchaseOrWin()
        {
            Install(new FailingSave());
            LogAssert.Expect(LogType.Error, "Could not save progress: simulated failure");
            Assert.That(AppFlow.TryBuyBoosters(100, 1, 0, 0), Is.False);
            Assert.That((AppFlow.Economy.Coins, AppFlow.Economy.Crane), Is.EqualTo((1000, 1)));
            LogAssert.Expect(LogType.Error, "Could not save progress: simulated failure");
            AppFlow.RecordWin(database, 0);
            Assert.That(AppFlow.StartingLevelIndex(database), Is.Zero);
            Assert.That(AppFlow.Economy.Coins, Is.EqualTo(1000));
        }

        private static void Install(ISaveService store)
        {
            typeof(AppFlow).GetField("saves", StaticPrivate).SetValue(null, store);
            typeof(AppFlow).GetField("progress", StaticPrivate).SetValue(null, store.Load());
            typeof(AppFlow).GetField("<IsSessionActive>k__BackingField", StaticPrivate).SetValue(null, true);
        }

        private static void ResetFlow() => typeof(AppFlow).GetMethod("ResetStatic", StaticPrivate).Invoke(null, null);

        private sealed class FailingSave : ISaveService
        {
            public SaveData Load() => new SaveData();
            public void Save(SaveData data) => throw new InvalidOperationException("simulated failure");
        }
    }
}
