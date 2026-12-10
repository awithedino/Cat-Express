#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CatExpress.Core.Flow;
using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;
using CatExpress.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CatExpress.Tests
{
    public sealed class TreatDropPlayModeTests
    {
        private const float Step = 1f / 60f;

        [UnityTearDown]
        public IEnumerator TearDown() => AppFlowPlayModeTests.CleanUpFlow();

        [UnityTest]
        public IEnumerator TreatTutorialDropsTheFishBeforeTheCatsHopAndClearsTheDim()
        {
            var save = TreatSave(reducedMotion: false);
            yield return OpenTreatTutorial(save);
            var game = Object.FindObjectOfType<GameController>();
            var board = Object.FindObjectOfType<BoardView>();
            var tutorial = Object.FindObjectOfType<TutorialDirector>();
            var sim = game.CurrentSimulation;

            Press("treat");
            yield return WaitFor(() => tutorial.BoosterStep == BoosterTutorialStep.TapTarget);
            var station = board.TutorialHighlightStationIndex;
            Assert.That(station, Is.GreaterThanOrEqualTo(0));
            var have = sim.Stations[station].Have;
            // The test drives the frames so each moment of the drop can be inspected.
            TapStation(game, board, station);
            game.enabled = false;
            Assert.That(game.IsTreatDropping, Is.True);
            Assert.That(Object.FindObjectOfType<TreatDropView>(), Is.Not.Null);
            Assert.That(sim.Flyers, Is.Empty, "No cat may hop before the fish lands.");
            Assert.That(sim.FreeTreatAvailable, Is.True, "Nothing is spent before the fish lands.");

            var ticks = sim.Ticks;
            Advance(game, 0.42f);
            Assert.That(sim.Ticks, Is.EqualTo(ticks), "The board holds still while the fish falls.");

            while (game.IsTreatDropping)
                game.AdvanceFrame(Step);
            Assert.That(sim.Flyers, Is.Not.Empty);
            Assert.That(sim.FreeTreatAvailable, Is.False);
            Assert.That(board.TutorialHighlightStationIndex, Is.EqualTo(-1), "The board dim ends with the tap.");
            var waiting = sim.Trains.Where(t => t.WaitingForTreatCats).ToList();
            Assert.That(waiting, Is.Not.Empty);

            Advance(game, 0.3f);
            yield return null;
            Assert.That(Object.FindObjectOfType<TreatDropView>(), Is.Not.Null, "The fish waits for the cats.");
            Assert.That(tutorial.BoosterStep, Is.EqualTo(BoosterTutorialStep.TapTarget), "No praise while the cats fly.");

            Advance(game, 0.12f);
            yield return null;
            yield return null;
            Assert.That(sim.Flyers, Is.Empty);
            Assert.That(tutorial.BoosterStep, Is.EqualTo(BoosterTutorialStep.Celebrate));
            Assert.That(waiting.All(t => t.WaitingForTreatCats), Is.True, "Emptied trains wait for the cats to land.");

            Advance(game, 0.45f);
            yield return null;
            Assert.That(waiting.Any(t => t.WaitingForTreatCats), Is.False);
            Assert.That(sim.Stations[station].Have > have || sim.Stations[station].State != StationState.Open, Is.True);
            Assert.That(Object.FindObjectOfType<TreatDropView>(), Is.Null, "The fish is gone once the cats have landed.");
        }

        [UnityTest]
        public IEnumerator ReducedMotionShowsAStillFishAndRestartMidDropSpendsNothing()
        {
            var save = TreatSave(reducedMotion: true);
            yield return OpenTreatTutorial(save);
            var game = Object.FindObjectOfType<GameController>();
            var board = Object.FindObjectOfType<BoardView>();
            var tutorial = Object.FindObjectOfType<TutorialDirector>();

            Press("treat");
            yield return WaitFor(() => tutorial.BoosterStep == BoosterTutorialStep.TapTarget);
            var station = board.TutorialHighlightStationIndex;
            TapStation(game, board, station);
            game.enabled = false;
            var fish = Object.FindObjectOfType<TreatDropView>();
            var start = fish.transform.position;
            Advance(game, 0.1f);
            Assert.That(fish.transform.position, Is.EqualTo(start), "Reduced Motion must not move the fish.");

            game.Restart();
            yield return null;
            Assert.That(game.IsTreatDropping, Is.False);
            Assert.That(Object.FindObjectOfType<TreatDropView>(), Is.Null);
            Assert.That(game.CurrentSimulation.FreeTreatAvailable, Is.True);
            Assert.That(save.Load().firstTreatFree, Is.True);
            game.enabled = true;
        }

        [UnityTest]
        public IEnumerator OneOpenStationTreatDropsTheFishBeforeServingAndSurvivesAWin()
        {
            var save = TreatSave(reducedMotion: false);
            var data = save.Load();
            data.tutorialTreatDone = true;
            save.Save(data);
            yield return OpenGame(save);
            var game = Object.FindObjectOfType<GameController>();

            var def = new LevelDef { Id = "lvl-9111", W = 5, H = 4, Cap = 4, EngineCells = 2 };
            var train = new TrainDef { Id = 0, Color = 0 };
            for (var x = 0; x < 5; x++)
                train.Cells.Add(new Cell(x, 0));
            def.Trains.Add(train);
            def.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });
            // Swap in a level with a single request, so Treat fires without arming.
            var sim = new Simulation(def, ReferenceLayout.ComputePaired(def), treatBoosters: 1);
            typeof(GameController).GetProperty(nameof(GameController.CurrentSimulation)).SetValue(game, sim);
            Object.FindObjectOfType<BoardView>().Build(sim);
            yield return null;

            Press("treat");
            game.enabled = false;
            Assert.That(sim.TreatArmed, Is.False);
            Assert.That(game.IsTreatDropping, Is.True);
            Assert.That(sim.Flyers, Is.Empty);
            while (game.IsTreatDropping)
                game.AdvanceFrame(Step);
            Assert.That(sim.Flyers, Is.Not.Empty);
            for (var i = 0; i < 600 && (!sim.Ended || Object.FindObjectOfType<TreatDropView>() != null); i++)
            {
                game.AdvanceFrame(Step);
                yield return null;
            }

            Assert.That(sim.Won, Is.True);
            Assert.That(Object.FindObjectOfType<TreatDropView>(), Is.Null);
        }

        private static MemorySave TreatSave(bool reducedMotion)
        {
            var save = new MemorySave();
            save.Save(new SaveData
            {
                // A first launch boots straight into the game.
                hasLaunched = false,
                currentLevelId = "lvl-0034",
                tutorialLevel1Done = true,
                tutorialCraneDone = true,
                tutorialStationBellDone = true,
                tutorialTreatDone = false,
                reducedMotion = reducedMotion
            });
            return save;
        }

        private static IEnumerator OpenGame(MemorySave save)
        {
            AppFlowPlayModeTests.UseSave(save);
            yield return AppFlowPlayModeTests.OpenScene("Boot");
            yield return AppFlowPlayModeTests.WaitForScene("Game");
        }

        private static IEnumerator OpenTreatTutorial(MemorySave save)
        {
            yield return OpenGame(save);
            var tutorial = Object.FindObjectOfType<TutorialDirector>();
            yield return WaitFor(() => tutorial.BoosterStep == BoosterTutorialStep.TapBooster);
        }

        private static void Press(string hudField)
        {
            var hud = Object.FindObjectOfType<GameHud>();
            var button = (Button)typeof(GameHud).GetField(hudField, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hud);
            button.onClick.Invoke();
        }

        private static void TapStation(GameController game, BoardView board, int index)
        {
            Assert.That(board.TryGetStation(index, out var station), Is.True);
            game.TapScreenPoint(Camera.main.WorldToScreenPoint(station.transform.position));
        }

        private static void Advance(GameController game, float seconds)
        {
            for (var t = 0f; t < seconds - 0.0001f; t += Step)
                game.AdvanceFrame(Step);
        }

        private static IEnumerator WaitFor(Func<bool> condition)
        {
            var end = Time.realtimeSinceStartup + AppFlowPlayModeTests.SceneTimeout;
            while (!condition())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(end), "Timed out.");
                yield return null;
            }
        }
    }
}
#endif
