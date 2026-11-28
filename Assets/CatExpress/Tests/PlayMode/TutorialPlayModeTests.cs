#if UNITY_EDITOR
using System;
using System.Collections;
using CatExpress.Core.Bots;
using CatExpress.Core.Flow;
using CatExpress.Core.Sim;
using CatExpress.Game;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CatExpress.Tests
{
    public sealed class TutorialPlayModeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown() => AppFlowPlayModeTests.CleanUpFlow();

        [UnityTest]
        public IEnumerator FirstLevelTeachesBothTrainsAndSavesAfterTheProudBubble()
        {
            var save = new MemorySave();
            yield return BootGame(save);
            var tutorial = Find<TutorialDirector>();
            var game = Find<GameController>();
            var hud = Find<GameHud>();
            var dim = Part<TutorialDimView>(tutorial, "dim");
            var hand = Part<PointerHandView>(tutorial, "hand");
            var bubble = Part<MochiBubbleView>(tutorial, "bubble");
            var settings = Part<TutorialSettings>(tutorial, "settings");
            var handVisual = Part<RectTransform>(hand, "visual");
            var hint = Part<TMP_Text>(bubble, "hint");
            var sim = game.CurrentSimulation;
            Assert.That(sim.Level.Id, Is.EqualTo("lvl-0017"));
            var firstTrain = sim.Trains[0];
            var lastTrain = sim.Trains[sim.Trains.Count - 1];

            yield return WaitForStep(tutorial, TutorialStep.TapTrain);
            Assert.That(dim.IsShowing, Is.True);
            Assert.That(handVisual.gameObject.activeInHierarchy, Is.True);
            Assert.That(bubble.IsVisible, Is.True);
            AssertBoosters(hud, false);

            var firstPoint = TrainPoint(sim, firstTrain);
            var lastPoint = TrainPoint(sim, lastTrain);
            Assert.That(dim.IsRaycastLocationValid(firstPoint, null), Is.False, "The first train's hole should pass board input.");
            Assert.That(game.TapScreenPoint(lastPoint), Is.EqualTo(TapResult.Ignored));
            Assert.That(lastTrain.State, Is.EqualTo(TrainState.Idle));

            var placement = Part<RectTransform>(bubble, "placement");
            Click(bubble, RectTransformUtility.WorldToScreenPoint(null, placement.TransformPoint(placement.rect.center)));
            Assert.That(bubble.IsVisible, Is.False);
            Assert.That(tutorial.Step, Is.EqualTo(TutorialStep.TapTrain));
            Assert.That(dim.IsShowing, Is.True);
            Assert.That(handVisual.gameObject.activeInHierarchy, Is.True);

            Assert.That(game.TapScreenPoint(firstPoint), Is.EqualTo(TapResult.Departed));
            Assert.That(tutorial.Step, Is.EqualTo(TutorialStep.Ride));
            Assert.That(game.TapScreenPoint(lastPoint), Is.EqualTo(TapResult.Ignored));
            Click(bubble, Screen.safeArea.center);
            Assert.That(tutorial.Step, Is.EqualTo(TutorialStep.Ride));
            Assert.That(handVisual.gameObject.activeInHierarchy, Is.False);
            yield return WaitFor(() => !dim.IsShowing, "The dim should fade away while the first train rides.");

            yield return WaitForStep(tutorial, TutorialStep.LoopLimit);
            Assert.That(game.TutorialHold, Is.True);
            Assert.That(hint.gameObject.activeSelf, Is.False);
            Assert.That(Part<TMP_Text>(bubble, "text").text, Is.EqualTo(string.Format(settings.LoopLimitText, sim.Cap)));
            var frozenTick = sim.Ticks;
            var loopObservedAt = Time.unscaledTime;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(sim.Ticks, Is.EqualTo(frozenTick));
            yield return WaitFor(() => hint.gameObject.activeSelf, "The loop hint should appear after its delay.",
                settings.HintDelaySeconds + AppFlowPlayModeTests.SceneTimeout);
            Assert.That(Time.unscaledTime - loopObservedAt + Time.unscaledDeltaTime,
                Is.GreaterThanOrEqualTo(settings.HintDelaySeconds));
            Assert.That(sim.Ticks, Is.EqualTo(frozenTick));
            AssertBoosters(hud, false);

            Assert.That(TutorialTargets.TryLoopSignRect(Find<BoardView>(), Find<BoardCamera>(), out var loopRect), Is.True);
            Assert.That(dim.IsRaycastLocationValid(loopRect.center, null), Is.True, "The sign's hole should accept continue taps.");
            var expectedCap = sim.Cap + TutorialFlow.SlotsNeeded(sim.Load, sim.Cap, lastTrain.Carriages);
            var craneStock = AppFlow.Economy.Crane;
            var bellStock = AppFlow.Economy.StationBell;
            var treatStock = AppFlow.Economy.Treat;
            var simCrane = sim.CraneBoosters;
            var simBell = sim.StationBellBoosters;
            var simTreat = sim.TreatBoosters;
            Click(dim, loopRect.center);
            Assert.That(tutorial.Step, Is.EqualTo(TutorialStep.TapLastTrain));
            Assert.That(game.TutorialHold, Is.False);
            Assert.That(sim.Cap, Is.EqualTo(expectedCap));
            Assert.That(sim.Cap - sim.Load, Is.GreaterThanOrEqualTo(lastTrain.Carriages));
            Assert.That(game.TapScreenPoint(TrainPoint(sim, lastTrain)), Is.EqualTo(TapResult.Departed));
            Assert.That(handVisual.gameObject.activeInHierarchy, Is.False);
            Assert.That(AppFlow.Economy.Crane, Is.EqualTo(craneStock));
            Assert.That(AppFlow.Economy.StationBell, Is.EqualTo(bellStock));
            Assert.That(AppFlow.Economy.Treat, Is.EqualTo(treatStock));
            Assert.That(sim.CraneBoosters, Is.EqualTo(simCrane));
            Assert.That(sim.StationBellBoosters, Is.EqualTo(simBell));
            Assert.That(sim.TreatBoosters, Is.EqualTo(simTreat));

            yield return WaitForStep(tutorial, TutorialStep.GoodJob);
            Assert.That(Find<MochiStage>().Current, Is.EqualTo(MochiAction.ToastProudHands));
            Assert.That(bubble.IsVisible, Is.True);
            AssertBoosters(hud, false);
            Assert.That(game.HoldResult, Is.True);
            Assert.That(save.Load().tutorialLevel1Done, Is.False);

            var goodJobObservedAt = Time.unscaledTime;
            for (var tick = 0; tick < SoftLockProbe.MaxTicks && !sim.Ended; tick++)
                game.AdvanceFrame(Simulation.Dt);
            Assert.That(sim.Won, Is.True);
            game.AdvanceFrame(1);
            Assert.That(hud.ResultVisible, Is.False, "The result should wait for the proud bubble.");

            yield return WaitFor(() => tutorial.Step == TutorialStep.Done, "The tutorial should finish and save.",
                settings.GoodJobSeconds + AppFlowPlayModeTests.SceneTimeout);
            Assert.That(Time.unscaledTime - goodJobObservedAt + Time.unscaledDeltaTime,
                Is.GreaterThanOrEqualTo(settings.GoodJobSeconds));
            Assert.That(save.Load().tutorialLevel1Done, Is.True);
            Assert.That(bubble.IsVisible, Is.False);
            Assert.That(game.HoldResult, Is.False);
            AssertBoosters(hud, true);
            yield return WaitFor(() => hud.ResultVisible, "The win panel should appear after the tutorial.");
        }

        [UnityTest]
        public IEnumerator CompletedTutorialDoesNotShowOnLevelOne()
        {
            var save = new MemorySave();
            save.Save(new SaveData { tutorialLevel1Done = true });
            yield return BootGame(save);
            yield return null;

            Assert.That(Find<GameController>().CurrentSimulation.Level.Id, Is.EqualTo("lvl-0017"));
            AssertTutorialInactive();
        }

        [UnityTest]
        public IEnumerator DirectGamePlayDoesNotStartTheTutorial()
        {
            AppFlowPlayModeTests.UseSave(new MemorySave());
            yield return AppFlowPlayModeTests.OpenScene("Game");
            yield return AppFlowPlayModeTests.WaitForScene("Game");
            yield return null;

            Assert.That(AppFlow.IsSessionActive, Is.False);
            AssertTutorialInactive();
        }

        [UnityTest]
        public IEnumerator RestartFromSettingsStartsTheUnfinishedTutorialAgain()
        {
            var save = new MemorySave();
            yield return BootGame(save);
            var game = Find<GameController>();
            var tutorial = Find<TutorialDirector>();
            var hud = Find<GameHud>();
            var original = game.CurrentSimulation;
            yield return WaitForStep(tutorial, TutorialStep.TapTrain);

            Assert.That(game.TapScreenPoint(TrainPoint(original, original.Trains[0])), Is.EqualTo(TapResult.Departed));
            Assert.That(tutorial.Step, Is.EqualTo(TutorialStep.Ride));
            HudPausePlayModeTests.OpenSettingsAndPress(hud, "restartButton");
            Assert.That(hud.ResultVisible, Is.True, "Restarting an interacted attempt should ask for confirmation.");
            Part<Button>(hud, "resultAction").onClick.Invoke();

            yield return AppFlowPlayModeTests.WaitForScene("Game");
            yield return WaitForStep(tutorial, TutorialStep.TapTrain);
            Assert.That(game.CurrentSimulation, Is.Not.SameAs(original));
            Assert.That(game.CurrentSimulation.Trains[0].State, Is.EqualTo(TrainState.Idle));
            Assert.That(save.Load().tutorialLevel1Done, Is.False);
            AssertBoosters(hud, false);
        }

        [UnityTest]
        public IEnumerator ReducedMotionShowsTheDimAndBubbleImmediately()
        {
            var save = new MemorySave();
            save.Save(new SaveData { reducedMotion = true });
            yield return BootGame(save);
            var tutorial = Find<TutorialDirector>();
            yield return WaitForStep(tutorial, TutorialStep.TapTrain);

            Assert.That(AppFlow.ReducedMotion, Is.True);
            var dim = Part<TutorialDimView>(tutorial, "dim");
            var bubble = Part<MochiBubbleView>(tutorial, "bubble");
            var settings = Part<TutorialSettings>(tutorial, "settings");
            Assert.That(Part<Image>(dim, "backdrop").color.a, Is.EqualTo(settings.DimColor.a));
            Assert.That(Part<CanvasGroup>(bubble, "group").alpha, Is.EqualTo(1f));
            Assert.That(bubble.IsVisible && dim.IsShowing, Is.True);
        }

        private static IEnumerator BootGame(MemorySave save)
        {
            AppFlowPlayModeTests.UseSave(save);
            yield return AppFlowPlayModeTests.OpenScene("Boot");
            yield return AppFlowPlayModeTests.WaitForScene("Game");
        }

        private static void AssertTutorialInactive()
        {
            var tutorial = Find<TutorialDirector>();
            var game = Find<GameController>();
            Assert.That(tutorial.Step, Is.EqualTo(TutorialStep.Inactive));
            Assert.That(game.TutorialHold, Is.False);
            Assert.That(game.HoldResult, Is.False);
            Assert.That(Part<TutorialDimView>(tutorial, "dim").IsShowing, Is.False);
            Assert.That(Part<MochiBubbleView>(tutorial, "bubble").IsVisible, Is.False);
            AssertBoosters(Find<GameHud>(), true);
        }

        private static void AssertBoosters(GameHud hud, bool visible)
        {
            Assert.That(Part<Button>(hud, "crane").gameObject.activeSelf, Is.EqualTo(visible));
            Assert.That(Part<Button>(hud, "stationBell").gameObject.activeSelf, Is.EqualTo(visible));
            Assert.That(Part<Button>(hud, "treat").gameObject.activeSelf, Is.EqualTo(visible));
        }

        private static Vector2 TrainPoint(Simulation sim, Train train)
        {
            var board = Find<BoardView>();
            var camera = Find<BoardCamera>();
            var cell = train.Def.Cells[train.EngineCells];
            var center = sim.Layout.CellCentre(cell.X, cell.Y);
            var point = camera.WorldToScreen(board.YardPoint(center.X, center.Y));
            Assert.That(TutorialTargets.TryTrainRect(board, camera, sim, train.Id, out var rect), Is.True);
            Assert.That(rect.Contains(point), Is.True, $"The spotlight should include train {train.Id}'s yard cell.");
            return point;
        }

        private static void Click(Component view, Vector2 position)
        {
            Assert.That(EventSystem.current, Is.Not.Null);
            var pointer = new PointerEventData(EventSystem.current) { position = position, button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(view.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        private static IEnumerator WaitForStep(TutorialDirector tutorial, TutorialStep step) =>
            WaitFor(() => tutorial.Step == step, $"Expected tutorial step {step}.");

        private static IEnumerator WaitFor(Func<bool> condition, string message, float timeout = AppFlowPlayModeTests.SceneTimeout)
        {
            var deadline = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(condition(), Is.True, message);
        }

        private static T Find<T>() where T : Component
        {
            var value = Object.FindObjectOfType<T>();
            Assert.That(value, Is.Not.Null, typeof(T).Name);
            return value;
        }

        private static T Part<T>(Component owner, string field) where T : Object
        {
            var property = new SerializedObject(owner).FindProperty(field);
            Assert.That(property, Is.Not.Null, field);
            var value = (T)property.objectReferenceValue;
            Assert.That(value, Is.Not.Null, field);
            return value;
        }
    }
}
#endif
