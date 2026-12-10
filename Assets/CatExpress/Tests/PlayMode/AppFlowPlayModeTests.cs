#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CatExpress.Core.Bots;
using CatExpress.Core.Flow;
using CatExpress.Core.Sim;
using CatExpress.Game;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SandDrop;
using SandDrop.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CatExpress.Tests
{
    public sealed class AppFlowPlayModeTests
    {
        private const string SceneFolder = "Assets/CatExpress/Scenes/";
        private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
        internal const float SceneTimeout = 15f;

        [UnityTearDown]
        public IEnumerator TearDown() => CleanUpFlow();

        internal static IEnumerator CleanUpFlow()
        {
            foreach (var screen in Object.FindObjectsOfType<TransitionScreen>())
                Object.Destroy(screen.gameObject);
            ResetFlow();
            yield return null;
        }

        [UnityTest]
        public IEnumerator FreshBootContinuesInGameAndHomeResumesTheSavedLevel()
        {
            var save = new MemorySave();
            save.Save(new SaveData { tutorialLevel1Done = true });
            UseSave(save);
            yield return OpenScene("Boot");
            yield return WaitForScene("Game");
            Assert.That(save.Load().hasLaunched, Is.True);
            Assert.That(Application.targetFrameRate, Is.EqualTo(FrameRateLock.TargetFrameRate));
            Assert.That(Object.FindObjectsOfType<TransitionScreen>(), Has.Length.EqualTo(1));
            AssertCoverClear(FindCover());

            var game = Object.FindObjectOfType<GameController>();
            var hud = Find<GameHud>();
            Assert.That(game.CurrentSimulation.Level.Id, Is.EqualTo("lvl-0017"));
            yield return WinAndShowResult(game);
            Assert.That(save.Load().currentLevelId, Is.EqualTo("lvl-0018"));
            ButtonNamed("Action").onClick.Invoke();
            Assert.That(AppFlow.IsTransitioning, Is.True);
            yield return WaitForCover();
            yield return WaitForScene("Game");
            Assert.That(Object.FindObjectOfType<GameController>(), Is.SameAs(game));
            Assert.That(game.CurrentSimulation.Level.Id, Is.EqualTo("lvl-0018"));

            var attempt = game.CurrentSimulation;
            yield return null;
            HudPausePlayModeTests.OpenSettingsAndPress(hud, "restartButton");
            yield return WaitForScene("Game");
            Assert.That(game.CurrentSimulation, Is.Not.SameAs(attempt));
            Assert.That(save.Load().currentLevelId, Is.EqualTo("lvl-0018"));
            yield return HudPausePlayModeTests.WaitForSettingsToClose(hud);
            yield return null;
            HudPausePlayModeTests.OpenSettingsAndPress(hud, "homeButton");
            yield return WaitForScene("MainMenu");
            Assert.That(Part<TMP_Text>(Find<HomeTabView>(), "levelNumber").text, Is.EqualTo("2"));
            ButtonNamed("PlayButton").onClick.Invoke();
            yield return WaitForCover();
            yield return WaitForScene("Game");
            Assert.That(Object.FindObjectOfType<GameController>().CurrentSimulation.Level.Id, Is.EqualTo("lvl-0018"));
        }

        [UnityTest]
        public IEnumerator ReturningBootShowsHomeAndFinalWinReturnsToCompletedMenu()
        {
            var save = new MemorySave();
            save.Save(new SaveData { hasLaunched = true, currentLevelId = "lvl-0052" });
            UseSave(save);
            yield return OpenScene("Boot");
            yield return WaitForScene("MainMenu");
            AssertCoverClear(FindCover());
            Assert.That(Part<TMP_Text>(Find<HomeTabView>(), "levelNumber").text, Is.EqualTo("35"));
            ButtonNamed("PlayButton").onClick.Invoke();
            yield return WaitForScene("Game");
            var game = Object.FindObjectOfType<GameController>();
            Assert.That(game.CurrentSimulation.Level.Id, Is.EqualTo("lvl-0052"));
            yield return WinAndShowResult(game);
            Assert.That(save.Load().playlistCompleted, Is.True);
            Assert.That(ButtonNamed("Action").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Home"));
            ButtonNamed("Action").onClick.Invoke();
            yield return WaitForScene("MainMenu");
            Assert.That(ButtonNamed("PlayButton").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Replay"));
            Assert.That(Part<TMP_Text>(Find<HomeTabView>(), "levelNumber").text, Is.EqualTo("35"));
        }

        [UnityTest]
        public IEnumerator DirectGameWinsDoNotMakeAnAppSave()
        {
            var save = new MemorySave();
            UseSave(save);
            yield return OpenScene("Game");
            yield return null;
            Assert.That(AppFlow.IsSessionActive, Is.False);
            Assert.That(Object.FindObjectOfType<TransitionScreen>(), Is.Null);
            yield return WinAndShowResult(Object.FindObjectOfType<GameController>());
            Assert.That(save.Load().currentLevelId, Is.Empty);
            Assert.That(save.Load().hasLaunched, Is.False);
        }

        [UnityTest]
        public IEnumerator RetryAfterARealLossRebuildsTheSameSavedLevel()
        {
            var save = new MemorySave();
            yield return EnterLossLevel(save);
            var game = Object.FindObjectOfType<GameController>();
            var sim = PlayLostAttempt(game);

            Assert.That(AppFlow.Economy.Hearts, Is.EqualTo(AppFlow.Economy.MaxHearts));
            AssertMochiPose(Find<MochiOutcomePanel>(), MochiAction.ReviveCoverMouth);
            var giveUp = ButtonNamed("GiveUp");
            giveUp.onClick.Invoke();
            giveUp.onClick.Invoke();
            Assert.That(AppFlow.Economy.Hearts, Is.EqualTo(AppFlow.Economy.MaxHearts - 1));
            AssertMochiPose(Find<MochiOutcomePanel>(), MochiAction.LoseSitAndCry);
            Assert.That(ButtonNamed("Action").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Restart"));
            ButtonNamed("Action").onClick.Invoke();
            yield return WaitForScene("Game");
            Assert.That(game.CurrentSimulation, Is.Not.SameAs(sim));
            Assert.That(game.CurrentSimulation.Level.Id, Is.EqualTo("lvl-0028"));
            Assert.That(save.Load().currentLevelId, Is.EqualTo("lvl-0028"));
            Assert.That(game.CurrentSimulation.FreeCraneAvailable, Is.False);
            Assert.That(game.CurrentSimulation.CraneBoosters, Is.EqualTo(1));
            Assert.That(game.CurrentSimulation.StationBellBoosters, Is.EqualTo(0));
            Assert.That(game.CurrentSimulation.TreatBoosters, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator ReviveKeepsTheBoardAndHeartAndAddsAtLeastThreeSlotsOnce()
        {
            yield return EnterLossLevel(new MemorySave());
            var game = Find<GameController>();
            var sim = PlayLostAttempt(game);
            var capacity = sim.Cap;
            var load = sim.Load;
            var ticks = sim.Ticks;
            var bellBoosters = sim.StationBellBoosters;
            var treatBoosters = sim.TreatBoosters;
            var expectedSlots = sim.RecommendedReviveSlots(3);
            Assert.That(expectedSlots, Is.GreaterThanOrEqualTo(3));
            var panel = Find<MochiOutcomePanel>();
            Assert.That(Part<TMP_Text>(panel, "explanation").text, Does.Contain(expectedSlots.ToString()));
            var peek = Find<OutcomeBoardPeek>();
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
            peek.OnPointerDown(pointer);
            Assert.That(Part<CanvasGroup>(panel, "content").alpha, Is.Zero);
            Assert.That(Part<Image>(panel, "backdrop").raycastTarget, Is.True);
            Assert.That(game.TapScreenPoint(Vector2.zero), Is.EqualTo(TapResult.Ignored));
            peek.OnPointerUp(pointer);
            Assert.That(Part<CanvasGroup>(panel, "content").alpha, Is.EqualTo(1f));

            var revive = ButtonNamed("Revive");
            revive.onClick.Invoke();
            revive.onClick.Invoke();
            Assert.That(game.CurrentSimulation, Is.SameAs(sim));
            Assert.That(sim.Ended, Is.False);
            Assert.That(sim.Cap, Is.EqualTo(capacity + expectedSlots));
            Assert.That(sim.Load, Is.EqualTo(load));
            Assert.That(sim.Ticks, Is.EqualTo(ticks));
            Assert.That(sim.StationBellBoosters, Is.EqualTo(bellBoosters));
            Assert.That(sim.TreatBoosters, Is.EqualTo(treatBoosters));
            Assert.That(AppFlow.Economy.Hearts, Is.EqualTo(AppFlow.Economy.MaxHearts));
            Assert.That(Find<GameHud>().ResultVisible, Is.False);
        }

        private static IEnumerator EnterLossLevel(MemorySave save)
        {
            save.Save(new SaveData { hasLaunched = true, currentLevelId = "lvl-0028" });
            UseSave(save);
            yield return OpenScene("MainMenu");
            yield return null;
            yield return WaitForScene("MainMenu");
            ButtonNamed("PlayButton").onClick.Invoke();
            yield return WaitForScene("Game");
        }

        private static Simulation PlayLostAttempt(GameController game)
        {
            var sim = game.CurrentSimulation;
            Assert.That(sim.Level.Id, Is.EqualTo("lvl-0028"));
            ButtonNamed("Crane").onClick.Invoke();
            foreach (var (tick, id, result) in GreyboxPlayModeTests.LossTaps)
            {
                while (!sim.Ended && sim.Ticks < tick)
                    game.AdvanceFrame(Simulation.Dt);
                Assert.That(sim.Tap(id), Is.EqualTo(result));
            }

            while (!sim.Ended && sim.Ticks < 2000)
                game.AdvanceFrame(3 * Simulation.Dt);
            Assert.That(sim.Ended, Is.True);
            Assert.That(sim.Won, Is.False);
            var hud = Find<GameHud>();
            var remaining = 1d - sim.Tuning.StuckGraceTicks * Simulation.Dt;
            game.AdvanceFrame(remaining - Simulation.Dt);
            Assert.That(hud.ResultVisible, Is.False, "Revive waits until the loop has been stuck for one second.");
            game.AdvanceFrame(2 * Simulation.Dt);
            Assert.That(hud.ResultVisible, Is.True, "Revive opens at the one-second threshold.");
            return sim;
        }

        [UnityTest]
        public IEnumerator ShopConfirmationsAndSettingsPersistAndPurchasedBoostersReachGame()
        {
            var save = new MemorySave();
            save.Save(new SaveData
            {
                hasLaunched = true,
                currentLevelId = "lvl-0027",
                tutorialLevel1Done = true,
                tutorialCraneDone = true
            });
            UseSave(save);
            yield return OpenScene("MainMenu");
            yield return null;
            yield return WaitForScene("MainMenu");
            var initial = AppFlow.Economy;

            var coinsButton = Part<Button>(Find<CoinPill>(), "pillButton");
            coinsButton.onClick.Invoke();
            Assert.That(Find<NavBar>().Current, Is.EqualTo(NavTab.Shop));
            var shop = Find<ShopTabView>();
            var config = Part<ShopConfig>(shop, "config");
            var coinPack = Part<CoinPack>(shop, "coinPacks", 0);
            coinPack.Button.onClick.Invoke();
            Assert.That(AppFlow.Economy.Coins, Is.EqualTo(initial.Coins));
            yield return null;
            AssertModalBlocksHeader(coinsButton);
            Press(Find<ConfirmPurchasePopup>(), "cancelButton");
            yield return CloseAnimations();
            Assert.That(AppFlow.Economy.Coins, Is.EqualTo(initial.Coins));
            coinPack.Button.onClick.Invoke();
            Press(Find<ConfirmPurchasePopup>(), "confirmButton");
            yield return CloseAnimations();
            Assert.That(AppFlow.Economy.Coins, Is.EqualTo(initial.Coins + 500));

            Press(Part<BundleCard>(shop, "bundleCards", 0), "buyButton");
            Press(Find<ConfirmPurchasePopup>(), "confirmButton");
            yield return CloseAnimations();
            var craneIndex = System.Array.FindIndex(config.BoosterPacks, pack => pack.id == BoosterId.SelectAny);
            var bellIndex = System.Array.FindIndex(config.BoosterPacks, pack => pack.id == BoosterId.Swap);
            var treatIndex = System.Array.FindIndex(config.BoosterPacks, pack => pack.id == BoosterId.Flare);
            Assert.That(Part<BoosterPackTile>(shop, "boosterTiles", bellIndex).gameObject.activeSelf, Is.True);
            Assert.That(Part<BoosterPackTile>(shop, "boosterTiles", treatIndex).gameObject.activeSelf, Is.True);
            var cranePack = config.BoosterPacks[craneIndex];
            var bundle = config.Bundles[0];
            Press(Part<BoosterPackTile>(shop, "boosterTiles", craneIndex), "buyButton");
            Assert.That(AppFlow.Economy.Coins, Is.EqualTo(initial.Coins + 500 + bundle.coins - cranePack.coinPrice));
            var expectedCrane = initial.Crane + bundle.selectAny + cranePack.count;
            var expectedBell = initial.StationBell + bundle.swap;
            var expectedTreat = initial.Treat + bundle.flare;
            Assert.That(AppFlow.Economy.Crane, Is.EqualTo(expectedCrane));
            Assert.That(AppFlow.Economy.StationBell, Is.EqualTo(expectedBell));
            Assert.That(AppFlow.Economy.Treat, Is.EqualTo(expectedTreat));

            Press(Find<TopbarView>(), "gearButton");
            var settings = Find<SettingsPopup>();
            Press(Part<ToggleRow>(settings, "soundsRow"), "button");
            Press(Part<ToggleRow>(settings, "musicRow"), "button");
            Press(Part<ToggleRow>(settings, "vibrationRow"), "button");
            Press(Part<ToggleRow>(settings, "motionRow"), "button");
            UseSave(save);
            yield return OpenScene("MainMenu");
            yield return null;
            yield return WaitForScene("MainMenu");
            Assert.That(AppFlow.SoundEnabled, Is.False);
            Assert.That(AppFlow.MusicEnabled, Is.False);
            Assert.That(AppFlow.HapticsEnabled, Is.False);
            Assert.That(AppFlow.ReducedMotion, Is.True);
            var nav = Find<NavBar>();
            nav.Select(NavTab.Gallery);
            Assert.That(nav.Current, Is.EqualTo(NavTab.Gallery));
            nav.Select(NavTab.Home);
            Assert.That(Find<PopupManager>().AnyOpen, Is.False, "Reloaded menu should have no open popup.");
            Press(Find<HomeTabView>(), "playButton");
            Assert.That(AppFlow.IsTransitioning, Is.True, "Play should load Game after re-entering Home.");
            yield return WaitForScene("Game");
            var game = Object.FindObjectOfType<GameController>();
            Assert.That(game.CurrentSimulation.CraneBoosters, Is.EqualTo(expectedCrane));
            Assert.That(game.CurrentSimulation.StationBellBoosters, Is.EqualTo(0));
            Assert.That(game.CurrentSimulation.TreatBoosters, Is.EqualTo(0));
            Assert.That(game.CurrentSimulation.FreeCraneAvailable, Is.True);

            // First booster use in app session consumes the free flag without spending stock.
            ButtonNamed("Crane").onClick.Invoke();
            var sim = game.CurrentSimulation;
            var carriage = sim.Trains[0].Def.Cells[sim.Level.EngineCells];
            var center = sim.Layout.CellCentre(carriage.X, carriage.Y);
            var point = Camera.main.WorldToScreenPoint(Find<BoardView>().YardPoint(center.X, center.Y));
            Assert.That(game.TapScreenPoint(point), Is.EqualTo(TapResult.CraneLifted));
            Assert.That(AppFlow.Economy.FirstCraneFree, Is.False);
            Assert.That(AppFlow.Economy.Crane, Is.EqualTo(expectedCrane));
        }

        [UnityTest]
        public IEnumerator BoostersLockBeforeUnlockLevelsTutorialRunsAtLevel4AndZeroStockBuysWithCoins()
        {
            var save = new MemorySave();
            save.Save(new SaveData { hasLaunched = true, currentLevelId = "lvl-0017", tutorialLevel1Done = true });
            UseSave(save);
            yield return OpenScene("MainMenu");
            yield return null;
            yield return WaitForScene("MainMenu");

            var nav = Find<NavBar>();
            nav.Select(NavTab.Shop);
            var shop = Find<ShopTabView>();
            var config = Part<ShopConfig>(shop, "config");
            var craneIdx = System.Array.FindIndex(config.BoosterPacks, pack => pack.id == BoosterId.SelectAny);
            var craneTile = Part<BoosterPackTile>(shop, "boosterTiles", craneIdx);
            Assert.That(Part<GameObject>(craneTile, "lockOverlay").activeSelf, Is.True);
            var coinsBefore = AppFlow.Economy.Coins;
            Press(craneTile, "buyButton");
            Assert.That(AppFlow.Economy.Coins, Is.EqualTo(coinsBefore), "Locked booster tile must not spend coins.");

            nav.Select(NavTab.Home);
            Press(Find<HomeTabView>(), "playButton");
            yield return WaitForScene("Game");
            var hud = Find<GameHud>();
            Assert.That(Part<GameObject>(hud, "craneLock").activeSelf, Is.True);
            Assert.That(Part<GameObject>(hud, "stationBellLock").activeSelf, Is.True);
            Assert.That(Part<GameObject>(hud, "treatLock").activeSelf, Is.True);
            Assert.That(Part<TMP_Text>(hud, "craneLabel").text, Is.EqualTo("Lv.4"));
            ButtonNamed("Crane").onClick.Invoke();
            Assert.That(Part<TMP_Text>(hud, "feedback").text, Is.EqualTo("Crane unlocks at Level 4!"));

            // Advance to Level 4 (lvl-0027): Crane unlocks, runs hands-on tutorial, then hitting 0 stock allows coin purchase.
            var l4Save = new MemorySave();
            l4Save.Save(new SaveData { hasLaunched = true, currentLevelId = "lvl-0027", tutorialLevel1Done = true });
            UseSave(l4Save);
            yield return OpenScene("MainMenu");
            yield return null;
            yield return WaitForScene("MainMenu");
            Press(Find<HomeTabView>(), "playButton");
            yield return WaitForScene("Game");

            var game = Find<GameController>();
            var tutorial = Find<TutorialDirector>();
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (tutorial.BoosterStep != BoosterTutorialStep.TapBooster && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(tutorial.BoosterStep, Is.EqualTo(BoosterTutorialStep.TapBooster));
            Assert.That(game.CurrentSimulation.FreeCraneAvailable, Is.True);
            Assert.That(game.CurrentSimulation.CraneBoosters, Is.EqualTo(1));

            ButtonNamed("Crane").onClick.Invoke();
            Assert.That(tutorial.BoosterStep, Is.EqualTo(BoosterTutorialStep.TapTarget));

            var targetId = BoosterTutorialTargets.FindCraneTargetTrainId(game.CurrentSimulation);
            var targetTrain = game.CurrentSimulation.Trains.First(t => t.Id == targetId);
            var targetCell = targetTrain.Def.Cells[game.CurrentSimulation.Level.EngineCells];
            var targetCenter = game.CurrentSimulation.Layout.CellCentre(targetCell.X, targetCell.Y);
            var targetPoint = Camera.main.WorldToScreenPoint(Find<BoardView>().YardPoint(targetCenter.X, targetCenter.Y));
            Assert.That(game.TapScreenPoint(targetPoint), Is.EqualTo(TapResult.CraneLifted));
            Assert.That(tutorial.BoosterStep, Is.EqualTo(BoosterTutorialStep.Celebrate));

            var bubble = Part<MochiBubbleView>(tutorial, "bubble");
            bubble.OnPointerClick(new PointerEventData(EventSystem.current));
            deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (tutorial.BoosterStep != BoosterTutorialStep.Done && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(l4Save.Load().tutorialCraneDone, Is.True);
            Assert.That(AppFlow.Economy.FirstCraneFree, Is.False);
            Assert.That(AppFlow.Economy.Crane, Is.EqualTo(1));

            // Use the remaining 1 bonus stock so Crane drops to 0 and shows '+'.
            Train secondTrain = null;
            while (secondTrain == null)
            {
                for (var i = 0; i < game.CurrentSimulation.Trains.Count; i++)
                {
                    var candidate = game.CurrentSimulation.Trains[i];
                    if (candidate.State == TrainState.Idle && game.CurrentSimulation.Load + candidate.LoopCost <= game.CurrentSimulation.Cap)
                    {
                        secondTrain = candidate;
                        break;
                    }
                }
                if (secondTrain == null)
                {
                    game.AdvanceFrame(0.2);
                    yield return null;
                }
            }

            var board = Find<BoardView>();
            deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (board.IsCraneAnimating && Time.realtimeSinceStartup < deadline)
            {
                game.AdvanceFrame(0.2);
                yield return null;
            }
            Assert.That(board.IsCraneAnimating, Is.False);

            ButtonNamed("Crane").onClick.Invoke();
            var secondCell = secondTrain.Def.Cells[game.CurrentSimulation.Level.EngineCells];
            var secondCenter = game.CurrentSimulation.Layout.CellCentre(secondCell.X, secondCell.Y);
            var secondPoint = Camera.main.WorldToScreenPoint(board.YardPoint(secondCenter.X, secondCenter.Y));
            Assert.That(game.TapScreenPoint(secondPoint), Is.EqualTo(TapResult.CraneLifted));
            Assert.That(AppFlow.Economy.Crane, Is.EqualTo(0));
            var hud2 = Find<GameHud>();
            Assert.That(Part<TMP_Text>(hud2, "craneLabel").text, Is.EqualTo("+"));

            deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (board.IsCraneAnimating && Time.realtimeSinceStartup < deadline)
            {
                game.AdvanceFrame(0.2);
                yield return null;
            }
            Assert.That(board.IsCraneAnimating, Is.False);

            // Tapping 0-stock Crane opens BoosterPurchasePopup and buys +1 with coins.
            var coinsBeforeBuy = AppFlow.Economy.Coins;
            ButtonNamed("Crane").onClick.Invoke();
            yield return null;
            var popup = Find<BoosterPurchasePopup>();
            Press(popup, "buyButton");
            yield return null;
            Assert.That(AppFlow.Economy.Coins, Is.EqualTo(coinsBeforeBuy - AppFlow.BoosterSinglePrice(BoosterType.Crane)));
            Assert.That(AppFlow.Economy.Crane, Is.EqualTo(1));
            Assert.That(game.CurrentSimulation.CraneBoosters, Is.EqualTo(1));
            Assert.That(Part<TMP_Text>(hud2, "craneLabel").text, Is.EqualTo("1"));
        }

        [UnityTest]
        public IEnumerator EmptyLivesBlockPlayAndRefillsReturnToTheSavedLevel()
        {
            var save = new MemorySave();
            save.Save(new SaveData { currentLevelId = "lvl-0018", tutorialLevel1Done = true });
            UseSave(save);
            yield return OpenScene("MainMenu");
            yield return null;
            yield return WaitForScene("MainMenu");
            var initial = AppFlow.Economy;
            for (var i = 0; i < initial.Hearts; i++) Assert.That(AppFlow.LoseHeart(), Is.True);
            ButtonNamed("PlayButton").onClick.Invoke();
            Assert.That(AppFlow.IsTransitioning, Is.False);
            var lives = Find<LivesPopup>();
            Assert.That(Part<TMP_Text>(lives, "refillLabel").text, Is.EqualTo("Free Refill"));
            Press(lives, "refillButton");
            yield return WaitForScene("Game");
            Assert.That(AppFlow.Economy.Hearts, Is.EqualTo(initial.MaxHearts));
            Assert.That(AppFlow.Economy.Coins, Is.EqualTo(initial.Coins));
            Assert.That(AppFlow.Economy.FirstRefillFree, Is.False);

            var game = Object.FindObjectOfType<GameController>();
            var sim = game.CurrentSimulation;
            var train = sim.Trains.First(candidate => sim.Probe(candidate, out _));
            var carriage = train.Def.Cells[sim.Level.EngineCells];
            var center = sim.Layout.CellCentre(carriage.X, carriage.Y);
            var point = Camera.main.WorldToScreenPoint(Object.FindObjectOfType<BoardView>().YardPoint(center.X, center.Y));
            Assert.That(game.TapScreenPoint(point), Is.EqualTo(TapResult.Departed));
            var hud = Find<GameHud>();
            yield return null;
            HudPausePlayModeTests.OpenSettingsAndPress(hud, "homeButton");
            yield return CloseAnimations();
            Assert.That(ButtonNamed("ResultHome").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Stay"));
            ButtonNamed("ResultHome").onClick.Invoke();
            Assert.That(AppFlow.Economy.Hearts, Is.EqualTo(initial.MaxHearts));
            yield return null;
            HudPausePlayModeTests.OpenSettingsAndPress(hud, "homeButton");
            yield return CloseAnimations();
            ButtonNamed("Action").onClick.Invoke();
            yield return WaitForScene("MainMenu");
            Assert.That(AppFlow.Economy.Hearts, Is.EqualTo(initial.MaxHearts - 1));
            Press(Find<LivesPill>(), "pillButton");
            lives = Find<LivesPopup>();
            Assert.That(Part<TMP_Text>(lives, "refillLabel").text, Is.EqualTo("300"));
            Press(lives, "refillButton");
            yield return CloseAnimations();
            Assert.That(AppFlow.Economy.Hearts, Is.EqualTo(initial.MaxHearts));
            Assert.That(AppFlow.Economy.Coins, Is.EqualTo(initial.Coins - 300));
            Assert.That(AppFlow.LoseHeart(), Is.True);
            Press(Find<LivesPill>(), "pillButton");
            Press(Find<LivesPopup>(), "demoRefillButton");
            Assert.That(AppFlow.Economy.Hearts, Is.EqualTo(initial.MaxHearts));
            Assert.That(AppFlow.Economy.Coins, Is.EqualTo(initial.Coins - 300));
        }

        [UnityTest]
        public IEnumerator HomeTrainCrossesItsTrackAndParksWithReducedMotion()
        {
            UseSave(new MemorySave());
            yield return OpenScene("MainMenu");
            yield return null;
            yield return WaitForScene("MainMenu");

            var display = Find<HomeTrainPass>();
            var train = Part<Transform>(display, "train");
            var camera = Part<Camera>(display, "menuCamera");
            var cars = train.GetComponentsInChildren<TrainCarView>();
            Assert.That(cars, Has.Length.EqualTo(3));
            Assert.That(cars.Count(car => Part<GameObject>(car, "cab").activeInHierarchy), Is.EqualTo(1));
            Assert.That(cars.Count(car => Part<GameObject>(car, "carriage").activeInHierarchy), Is.EqualTo(2));

            var rail = Part<Transform>(display, "track");
            var sections = rail.Cast<Transform>().Where(child => child.gameObject.activeSelf).ToArray();
            Assert.That(camera.WorldToViewportPoint(sections.First().position).x, Is.LessThanOrEqualTo(0f));
            Assert.That(camera.WorldToViewportPoint(sections.Last().position).x, Is.GreaterThanOrEqualTo(1f));

            var paintRenderer = Part<Renderer>(cars[0], "enginePaint", 0);
            Color ReadPaint()
            {
                return SharedColorMaterials.ReadColor(paintRenderer, 0);
            }

            float ViewportX() => camera.WorldToViewportPoint(train.position).x;
            void AssertTrainIsEntering()
            {
                var heading = Mathf.Sign(train.right.x);
                var entrance = heading > 0f ? 0f : 1f;
                Assert.That((ViewportX() - entrance) * heading, Is.LessThanOrEqualTo(0f));
            }

            AssertTrainIsEntering();
            var firstPaint = ReadPaint();
            var direction = Mathf.Sign(train.right.x);
            var exit = direction > 0f ? 1f : 0f;
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while ((ViewportX() - exit) * direction < 0f && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That((ViewportX() - exit) * direction, Is.GreaterThanOrEqualTo(0f));

            deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (ReadPaint() == firstPaint && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(ReadPaint(), Is.Not.EqualTo(firstPaint));
            AssertTrainIsEntering();

            AppFlow.SetSettings(true, true, true, true);
            yield return null;
            Assert.That(train.localPosition.x, Is.Zero);
            yield return null;
            Assert.That(train.localPosition.x, Is.Zero);

            var nav = Find<NavBar>();
            nav.Select(NavTab.Shop);
            Assert.That(display.gameObject.activeSelf, Is.False);
            nav.Select(NavTab.Home);
            yield return null;
            Assert.That(display.gameObject.activeSelf, Is.True);
            Assert.That(train.localPosition.x, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ADebugJumpPlaysAnyLevelWithoutTouchingProgressOrHearts()
        {
            var save = new MemorySave();
            save.Save(new SaveData { tutorialLevel1Done = true });
            UseSave(save);
            yield return OpenScene("Boot");
            yield return WaitForScene("Game");
            var game = Object.FindObjectOfType<GameController>();
            var before = save.Load();
            var hearts = AppFlow.Economy.Hearts;

            // A fresh save starts on the first level: an ordinary win here would move progress to lvl-0018 and pay coins.
            Assert.That(game.DebugLoad(0), Is.Null);
            Assert.That(game.LevelIndex, Is.EqualTo(0));
            yield return WinAndShowResult(game);
            var after = save.Load();
            Assert.That(after.currentLevelId, Is.EqualTo(before.currentLevelId));
            Assert.That(after.coins, Is.EqualTo(before.coins));
            Assert.That(AppFlow.Economy.Hearts, Is.EqualTo(hearts));

            Assert.That(game.DebugLoadProgress(), Is.Null);
            Assert.That(game.CurrentSimulation.Level.Id, Is.EqualTo("lvl-0017"));
        }

        private static IEnumerator WinAndShowResult(GameController game)
        {
            var sim = game.CurrentSimulation;
            var file = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/CatExpress/Data/Levels/{sim.Level.Id}.json");
            Assert.That(file, Is.Not.Null);
            var taps = JObject.Parse(file.text)["solution"]["taps"].Select(tap => (int)tap).ToArray();
            var replay = new ReplayBot(taps, TapPolicy.Settled);
            while (!sim.Ended && sim.Ticks < SoftLockProbe.MaxTicks)
            {
                for (var i = 0; i < 120 && !sim.Ended; i++)
                {
                    replay.TryTap(sim);
                    Assert.That(replay.Refused, Is.False);
                    game.AdvanceFrame(Simulation.Dt);
                }
                yield return null;
            }
            Assert.That(sim.Won, Is.True, sim.Level.Id);
            game.AdvanceFrame(1);
            Assert.That(Object.FindObjectOfType<GameHud>().ResultVisible, Is.True);
        }

        internal static string ScenePath(string name) => SceneFolder + name + ".unity";

        internal static AsyncOperation OpenScene(string name) => EditorSceneManager.LoadSceneAsyncInPlayMode(
            ScenePath(name), new LoadSceneParameters(LoadSceneMode.Single));

        internal static IEnumerator WaitForScene(string name)
        {
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while ((SceneManager.GetActiveScene().path != ScenePath(name) || AppFlow.IsTransitioning) &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(ScenePath(name)));
            Assert.That(AppFlow.IsTransitioning, Is.False, name + " should be ready for input.");
        }

        internal static CanvasGroup FindCover() => Find<TransitionScreen>().GetComponent<CanvasGroup>();

        internal static void AssertCoverClear(CanvasGroup cover)
        {
            Assert.That(cover.alpha, Is.Zero);
            Assert.That(cover.blocksRaycasts, Is.False);
            Assert.That(cover.interactable, Is.False);
        }

        private static IEnumerator WaitForCover()
        {
            var cover = FindCover();
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (AppFlow.IsTransitioning && cover.alpha == 0f && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(AppFlow.IsTransitioning, Is.True);
            Assert.That(cover.alpha, Is.GreaterThan(0f));
            Assert.That(cover.blocksRaycasts, Is.True);
        }

        private static Button ButtonNamed(string name) =>
            Object.FindObjectsOfType<Button>().Single(button => button.name == name);

        private static T Find<T>() where T : Component
        {
            var component = Object.FindObjectOfType<T>();
            Assert.That(component, Is.Not.Null, typeof(T).Name);
            return component;
        }

        private static void Press(Component owner, string field) => Part<Button>(owner, field).onClick.Invoke();

        private static IEnumerator CloseAnimations()
        {
            var manager = Find<PopupManager>();
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (manager.AnyOpen && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(manager.AnyOpen, Is.False);
        }

        private static void AssertModalBlocksHeader(Button header)
        {
            Canvas.ForceUpdateCanvases();
            var manager = Find<PopupManager>();
            var dim = Part<Image>(manager, "dim");
            var popup = Find<ConfirmPurchasePopup>();
            Assert.That(EventSystem.current.currentInputModule, Is.TypeOf<StandaloneInputModule>());
            var position = RectTransformUtility.WorldToScreenPoint(null, header.transform.position);
            var request = new PointerEventData(EventSystem.current) { position = position };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(request, hits);
            Assert.That(hits, Is.Not.Empty);
            var hit = hits[0].gameObject;
            Assert.That(hit == dim.gameObject || hit.transform.IsChildOf(popup.transform), Is.True);
        }

        private static T Part<T>(Component owner, string field, int index = -1) where T : Object
        {
            var property = new SerializedObject(owner).FindProperty(field);
            var value = (T)(index >= 0 ? property.GetArrayElementAtIndex(index) : property).objectReferenceValue;
            Assert.That(value, Is.Not.Null, owner.name + "." + field);
            return value;
        }

        /// <summary>The player sees the pose's illustration on the owner's Mochi avatar.</summary>
        internal static void AssertMochiPose(Component owner, MochiAction pose)
        {
            var avatar = Part<MochiAvatarView>(owner, "avatar");
            var image = Part<RawImage>(avatar, "image");
            var poses = Part<MochiPoseSet>(avatar, "poseSet");
            Assert.That(image.isActiveAndEnabled, Is.True, $"Mochi is hidden; expected {pose}.");
            Assert.That(image.texture, Is.SameAs(poses.GetTexture(pose)), pose.ToString());
        }

        internal static void UseSave(ISaveService save)
        {
            ResetFlow();
            typeof(AppFlow).GetField("editorSaveOverride", StaticPrivate).SetValue(null, save);
        }

        private static void ResetFlow() => typeof(AppFlow).GetMethod("ResetStatic", StaticPrivate).Invoke(null, null);
    }
}
#endif
