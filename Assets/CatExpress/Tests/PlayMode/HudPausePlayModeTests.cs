#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using CatExpress.Core.Sim;
using CatExpress.Game;
using NUnit.Framework;
using SandDrop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CatExpress.Tests
{
    public sealed class HudPausePlayModeTests
    {
        private const string ScenePath = "Assets/CatExpress/Scenes/Game.unity";
        private const float CloseTimeout = 5f;

        [UnityTest]
        public IEnumerator GearOpensSettingsAndClosingResumesTheAttempt()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            var controller = Object.FindObjectOfType<GameController>();
            var hud = Object.FindObjectOfType<GameHud>();
            var popup = OpenSettings(hud);
            Assert.That(hud.SettingsOpen, Is.True);
            Assert.That(controller.IsPaused, Is.True);

            Press(popup, "closeButton");
            yield return WaitForSettingsToClose(hud);
            Assert.That(controller.IsPaused, Is.False);
        }

        [UnityTest]
        public IEnumerator PausedAttemptFreezesTimeAndInputUntilResumedAndClearsOnLoad()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            var controller = Object.FindObjectOfType<GameController>();
            controller.LoadLevel(2);
            var sim = controller.CurrentSimulation;
            var train = sim.Trains.First(candidate => sim.Probe(candidate, out _));
            var cell = train.Def.Cells[train.EngineCells];
            var centre = sim.Layout.CellCentre(cell.X, cell.Y);
            var board = Object.FindObjectOfType<BoardView>();
            var screen = Camera.main.WorldToScreenPoint(board.YardPoint(centre.X, centre.Y));
            var treat = Object.FindObjectsOfType<Button>().Single(button => button.gameObject.name == "Treat");
            var stock = sim.TreatBoosters;
            Assert.That(stock, Is.Positive);

            controller.SetPaused(true);
            Assert.That(controller.IsPaused, Is.True);
            controller.AdvanceFrame(1.0);
            Assert.That(sim.Ticks, Is.Zero);
            Assert.That(controller.TapScreenPoint(screen), Is.EqualTo(TapResult.Ignored));
            Assert.That(train.State, Is.EqualTo(TrainState.Idle));
            treat.onClick.Invoke();
            Assert.That(sim.TreatArmed, Is.False);
            Assert.That(sim.TreatBoosters, Is.EqualTo(stock));

            controller.SetPaused(false);
            controller.AdvanceFrame(Simulation.Dt);
            Assert.That(sim.Ticks, Is.EqualTo(1), "Paused time must not accumulate.");
            Assert.That(controller.TapScreenPoint(screen), Is.Not.EqualTo(TapResult.Ignored));
            treat.onClick.Invoke();
            Assert.That(sim.TreatArmed, Is.True);

            controller.SetPaused(true);
            controller.LoadLevel(2);
            Assert.That(controller.IsPaused, Is.False);
            Assert.That(controller.CurrentSimulation, Is.Not.SameAs(sim));
            controller.AdvanceFrame(Simulation.Dt);
            Assert.That(controller.CurrentSimulation.Ticks, Is.EqualTo(1));
        }

        internal static void OpenSettingsAndPress(GameHud hud, string field) => Press(OpenSettings(hud), field);

        internal static IEnumerator WaitForSettingsToClose(GameHud hud)
        {
            var deadline = Time.realtimeSinceStartup + CloseTimeout;
            while (hud.SettingsOpen && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(hud.SettingsOpen, Is.False, "Settings should finish closing.");
        }

        private static SettingsPopup OpenSettings(GameHud hud)
        {
            var gear = hud.GetComponentsInChildren<Button>().Single(button => button.name == "Gear");
            Assert.That(gear.IsInteractable(), Is.True, "The gear should be available.");
            gear.onClick.Invoke();
            var popup = hud.GetComponentInChildren<SettingsPopup>();
            Assert.That(popup, Is.Not.Null);
            return popup;
        }

        private static void Press(SettingsPopup popup, string field)
        {
            var button = (Button)new SerializedObject(popup).FindProperty(field).objectReferenceValue;
            Assert.That(button, Is.Not.Null, field);
            Assert.That(button.isActiveAndEnabled && button.IsInteractable(), Is.True, field);
            button.onClick.Invoke();
        }
    }
}
#endif
