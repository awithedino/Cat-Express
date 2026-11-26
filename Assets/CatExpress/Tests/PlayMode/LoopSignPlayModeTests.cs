#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using CatExpress.Core.Sim;
using CatExpress.Game;
using CatExpress.Game.Feedback;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CatExpress.Tests
{
    public sealed class LoopSignPlayModeTests
    {
        private const string ScenePath = "Assets/CatExpress/Scenes/Game.unity";

        [UnityTest]
        public IEnumerator LoopSignShowsInitialAndBoostedCapacityAndIsReplacedOnLevelLoad()
        {
            yield return OpenGame();
            yield return null;

            var controller = Object.FindObjectOfType<GameController>();
            var board = Object.FindObjectOfType<BoardView>();
            var simulation = controller.CurrentSimulation;
            var capacity = simulation.Cap;
            var original = board.LoopSign;
            Assert.That(original != null && original.isActiveAndEnabled, Is.True);
            Assert.That(original.Text, Is.EqualTo($"0/{capacity}"));

            Assert.That(simulation.ExtraLoopBoosters, Is.Positive);
            var booster = Object.FindObjectsOfType<Button>().Single(button => button.name == "ExtraLoop");
            Assert.That(booster.IsInteractable(), Is.True);
            booster.onClick.Invoke();
            yield return null;

            Assert.That(simulation.Cap, Is.EqualTo(capacity + 2));
            Assert.That(board.LoopSign, Is.SameAs(original));
            Assert.That(original.Text, Is.EqualTo($"{simulation.Load}/{capacity + 2}"));

            controller.LoadLevel((controller.LevelIndex + 1) % controller.LevelCount);
            yield return null;

            var replacement = board.LoopSign;
            Assert.That(original == null, Is.True, "The old attempt's sign should be destroyed.");
            Assert.That(replacement != null && replacement.isActiveAndEnabled, Is.True);
            Assert.That(replacement.Text, Is.EqualTo($"0/{controller.CurrentSimulation.Cap}"));
            var signs = board.GetComponentsInChildren<Transform>(true).Where(child => child.name == "LoopSign");
            Assert.That(signs, Is.EquivalentTo(new[] { replacement.transform }));
        }

        [UnityTest]
        public IEnumerator LoopSignTracksGreenAmberAndRedAsTrainsDepart()
        {
            yield return OpenGame();
            yield return null;

            var controller = Object.FindObjectOfType<GameController>();
            var board = Object.FindObjectOfType<BoardView>();
            var director = Object.FindObjectOfType<FeedbackDirector>();
            Assert.That(director, Is.Not.Null);
            var config = (FeedbackConfig)new SerializedObject(director).FindProperty("config").objectReferenceValue;
            Assert.That(config, Is.Not.Null);

            controller.LoadLevel(9);
            yield return null;
            var simulation = controller.CurrentSimulation;
            Assert.That(simulation.Level.Id, Is.EqualTo("lvl-0021"));
            var sign = board.LoopSign;
            Assert.That(sign != null && sign.isActiveAndEnabled, Is.True);

            var departures = new[]
            {
                (TrainId: 1, Load: 2, Band: LoopBand.Green, Color: config.GreenColor),
                (TrainId: 0, Load: 3, Band: LoopBand.Amber, Color: config.AmberColor),
                (TrainId: 5, Load: 4, Band: LoopBand.Red, Color: config.RedColor),
            };
            foreach (var departure in departures)
            {
                var train = simulation.Trains.Single(candidate => candidate.Id == departure.TrainId);
                var cell = train.Def.Cells[train.EngineCells];
                var center = simulation.Layout.CellCentre(cell.X, cell.Y);
                var screen = Camera.main.WorldToScreenPoint(board.YardPoint(center.X, center.Y));
                Assert.That(controller.TapScreenPoint(screen), Is.EqualTo(TapResult.Departed), $"Train {train.Id}");
                yield return null;

                Assert.That(simulation.Load, Is.EqualTo(departure.Load));
                Assert.That(LoopGlowMath.Band(simulation.Load, simulation.Cap, config.AmberFill), Is.EqualTo(departure.Band));
                Assert.That(sign.Text, Is.EqualTo($"{simulation.Load}/{simulation.Cap}"));
                Assert.That(sign.TextColor, Is.EqualTo(departure.Color));
            }
        }

        private static AsyncOperation OpenGame() => EditorSceneManager.LoadSceneAsyncInPlayMode(
            ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
    }
}
#endif
