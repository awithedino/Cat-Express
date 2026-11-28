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

            simulation.GrantSlots(3);
            yield return null;

            Assert.That(simulation.Cap, Is.EqualTo(capacity + 3));
            Assert.That(board.LoopSign, Is.SameAs(original));
            Assert.That(original.Text, Is.EqualTo($"{simulation.Load}/{capacity + 3}"));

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

        [UnityTest]
        public IEnumerator NoRoomTapShakesTrainAndEmphasizesLoopSignWithoutToastOrBubble()
        {
            yield return OpenGame();
            yield return null;

            var controller = Object.FindObjectOfType<GameController>();
            var board = Object.FindObjectOfType<BoardView>();
            var hud = Object.FindObjectOfType<GameHud>();
            var bubbles = Object.FindObjectOfType<TrainBubbles>();
            var director = Object.FindObjectOfType<FeedbackDirector>();
            var config = (FeedbackConfig)new SerializedObject(director).FindProperty("config").objectReferenceValue;
            var feedbackLabel = (TMPro.TMP_Text)typeof(GameHud)
                .GetField("feedback", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(hud);

            controller.LoadLevel(9);
            yield return null;
            var simulation = controller.CurrentSimulation;
            foreach (var trainId in new[] { 1, 0, 5 })
            {
                var train = simulation.Trains.Single(candidate => candidate.Id == trainId);
                var cell = train.Def.Cells[train.EngineCells];
                var center = simulation.Layout.CellCentre(cell.X, cell.Y);
                var screen = Camera.main.WorldToScreenPoint(board.YardPoint(center.X, center.Y));
                Assert.That(controller.TapScreenPoint(screen), Is.EqualTo(TapResult.Departed));
            }

            Assert.That(simulation.Load, Is.EqualTo(simulation.Cap));
            var refused = simulation.Trains.First(candidate => candidate.State == TrainState.Idle);
            var refusedCell = refused.Def.Cells[refused.EngineCells];
            var refusedCenter = simulation.Layout.CellCentre(refusedCell.X, refusedCell.Y);
            var refusedScreen = Camera.main.WorldToScreenPoint(board.YardPoint(refusedCenter.X, refusedCenter.Y));
            Assert.That(controller.TapScreenPoint(refusedScreen), Is.EqualTo(TapResult.NoRoom));

            Assert.That(bubbles.GetComponentsInChildren<TrainBubbleView>(), Is.Empty, "No room should not show a train bubble.");
            Assert.That(feedbackLabel.gameObject.activeSelf, Is.False, "No room should not show a HUD toast.");
            Assert.That(board.LoopSign.IsEmphasizing, Is.True, "No room should emphasize the loop count sign.");

            yield return null;
            Assert.That(board.LoopSign.TextColor.r, Is.EqualTo(config.RedColor.r).Within(0.05f));
            Assert.That(board.LoopSign.TextColor.g, Is.EqualTo(config.RedColor.g).Within(0.05f));
            Assert.That(board.LoopSign.TextColor.b, Is.EqualTo(config.RedColor.b).Within(0.05f));

            controller.Restart();
            yield return null;
            Assert.That(board.LoopSign.IsEmphasizing, Is.False);
        }

        private static AsyncOperation OpenGame() => EditorSceneManager.LoadSceneAsyncInPlayMode(
            ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
    }
}
#endif
