#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatExpress.Core.Sim;
using CatExpress.Game;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CatExpress.Tests
{
    public sealed class GreyboxPlayModeTests
    {
        private const string ScenePath = "Assets/CatExpress/Scenes/Game.unity";
        private const int MaxTicks = 60 * 240;

        private readonly List<(int Tick, string Stream, string Value)> trace =
            new List<(int Tick, string Stream, string Value)>();

        [UnityTest]
        public IEnumerator M3_PlaylistWinsAndAutoplayMatchesGoldenStreams()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var controller = Object.FindObjectOfType<GameController>();
            var hud = Object.FindObjectOfType<GameHud>();
            Assert.That(controller.LevelCount, Is.EqualTo(8));

            for (var level = 0; level < controller.LevelCount; level++)
            {
                Assert.That(controller.LevelIndex, Is.EqualTo(level));
                controller.StartAutoplay();
                var sim = controller.CurrentSimulation;
                trace.Clear();
                var trains = sim.Trains.Select(train => train.State).ToArray();
                var stations = sim.Stations.Select(StationText).ToArray();
                var need = sim.Stations.Sum(station => station.Need);

                void CaptureTap(int tick, int id) => trace.Add((tick, "tap", id.ToString()));
                void CaptureTick(Simulation state)
                {
                    for (var i = 0; i < trains.Length; i++)
                    {
                        var now = state.Trains[i].State;
                        if (trains[i] == now)
                            continue;

                        trace.Add((state.Ticks, $"train{i}", now.ToString().ToLowerInvariant()));
                        trains[i] = now;
                    }

                    for (var i = 0; i < stations.Length; i++)
                    {
                        var now = StationText(state.Stations[i]);
                        if (stations[i] == now)
                            continue;

                        trace.Add((state.Ticks, $"st{i}", now));
                        stations[i] = now;
                    }

                    var currentNeed = state.Stations.Sum(station => station.Need);
                    if (currentNeed < need)
                        trace.Add((state.Ticks, "hop", (need - currentNeed).ToString()));
                    need = currentNeed;
                }

                controller.AutoplayTapped += CaptureTap;
                controller.TickCompleted += CaptureTick;
                try
                {
                    while (!sim.Ended && sim.Ticks < MaxTicks)
                    {
                        for (var frame = 0; frame < 60 && !sim.Ended; frame++)
                            controller.AdvanceFrame(3 * Simulation.Dt);

                        yield return null;
                    }

                    Assert.That(sim.Won, Is.True, $"Level {level + 1}");
                    CheckGolden(level + 1);
                    controller.AdvanceFrame(1);
                    Assert.That(hud.ResultVisible, Is.True);
                    var winTicks = sim.Ticks;
                    controller.AdvanceFrame(1);
                    Assert.That(sim.Ticks, Is.EqualTo(winTicks), "Result panel must leave the simulation paused.");
                }
                finally
                {
                    controller.AutoplayTapped -= CaptureTap;
                    controller.TickCompleted -= CaptureTick;
                }

                FindButton("Action").onClick.Invoke();
            }

            Assert.That(controller.LevelIndex, Is.Zero, "Final Play again returns to the first level.");
            Assert.That(hud.ResultVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator M3_NoRoomAndOutOfMovesReachTheFailPanelAndCanRetry()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var controller = Object.FindObjectOfType<GameController>();
            var hud = Object.FindObjectOfType<GameHud>();
            controller.LoadLevel(7);
            var sim = controller.CurrentSimulation;
            FindButton("ExtraLoop").onClick.Invoke();
            FindButton("Crane").onClick.Invoke();
            var cues = new List<SimEventKind>();
            controller.EventDispatched += cue => cues.Add(cue.Kind);
            var taps = new[]
            {
                (0, 0, TapResult.CraneLifted), (45, 1, TapResult.Departed),
                (90, 3, TapResult.Departed), (135, 2, TapResult.Departed),
                (180, 4, TapResult.NoRoom), (270, 7, TapResult.Blocked),
                (360, 5, TapResult.Departed), (675, 9, TapResult.Departed),
                (945, 6, TapResult.Departed)
            };

            foreach (var (tick, id, result) in taps)
            {
                while (sim.Ticks < tick && !sim.Ended)
                    controller.AdvanceFrame(Simulation.Dt);

                Assert.That(TapCarriage(controller, sim.Trains.Single(train => train.Id == id)),
                    Is.EqualTo(result), $"Tick {tick}, train {id}");
            }

            while (!sim.Ended && sim.Ticks < 2000)
                controller.AdvanceFrame(3 * Simulation.Dt);

            Assert.That(sim.Ended && !sim.Won, Is.True);
            CollectionAssert.Contains(cues, SimEventKind.NoRoom);
            CollectionAssert.Contains(cues, SimEventKind.OutOfMoves);
            controller.AdvanceFrame(1);
            Assert.That(hud.ResultVisible, Is.True);
            FindButton("Action").onClick.Invoke();
            Assert.That(controller.LevelIndex, Is.EqualTo(7));
            Assert.That(controller.CurrentSimulation.Load, Is.Zero);
            Assert.That(controller.CurrentSimulation.CraneBoosters, Is.EqualTo(1));
            Assert.That(controller.CurrentSimulation.ExtraLoopBoosters, Is.EqualTo(1));
            Assert.That(hud.ResultVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator M3_CarriageTapBoostersRestartAndSceneReloadUseFreshState()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var controller = Object.FindObjectOfType<GameController>();
            var sim = controller.CurrentSimulation;
            var train = sim.Trains.First(t => !sim.Probe(t, out _));

            Canvas.ForceUpdateCanvases();
            foreach (var name in new[] { "Crane", "ExtraLoop", "Hint" })
            {
                var label = FindButton(name).GetComponentInChildren<TMP_Text>();
                Assert.That(label.fontSize, Is.GreaterThan(0), $"{name} needs a visible label.");
            }

            Assert.That(TapCarriage(controller, train), Is.EqualTo(TapResult.Blocked));
            FindButton("Hint").onClick.Invoke();
            Assert.That(sim.HintTrainId, Is.GreaterThanOrEqualTo(0));
            FindButton("ExtraLoop").onClick.Invoke();
            Assert.That(sim.Cap, Is.EqualTo(sim.Level.Cap + 2));
            FindButton("Crane").onClick.Invoke();
            Assert.That(TapCarriage(controller, train), Is.EqualTo(TapResult.CraneLifted));
            Assert.That(sim.CraneBoosters, Is.Zero);
            var before = sim.Ticks;
            controller.AdvanceFrame(1);
            Assert.That(sim.Ticks - before, Is.EqualTo(3));

            FindButton("Restart").onClick.Invoke();
            Assert.That(controller.CurrentSimulation, Is.Not.SameAs(sim));
            AssertFresh(controller);

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            AssertFresh(Object.FindObjectOfType<GameController>());
        }

        private static void AssertFresh(GameController controller)
        {
            var sim = controller.CurrentSimulation;
            Assert.That(controller.LevelIndex, Is.Zero);
            Assert.That(sim.Load, Is.Zero);
            Assert.That(sim.Toots, Is.Zero);
            Assert.That(sim.Cap, Is.EqualTo(sim.Level.Cap));
            Assert.That(sim.Trains.All(train => train.State == TrainState.Idle), Is.True);
            Assert.That(sim.CraneBoosters, Is.EqualTo(1));
            Assert.That(sim.ExtraLoopBoosters, Is.EqualTo(1));
        }

        private static TapResult TapCarriage(GameController controller, Train train)
        {
            var cell = train.Def.Cells[1];
            var centre = controller.CurrentSimulation.Layout.CellCentre(cell.X, cell.Y);
            var screen = Camera.main.WorldToScreenPoint(BoardProjection.World(centre.X, centre.Y));
            return controller.TapScreenPoint(screen);
        }

        private static Button FindButton(string name) =>
            Object.FindObjectsOfType<Button>().Single(button => button.gameObject.name == name);

        private static string StationText(Station station) =>
            $"{station.State.ToString().ToLowerInvariant()}:{(station.Color < 0 ? "null" : station.Color.ToString())}:{station.Have}";

        private void CheckGolden(int level)
        {
            var path = Path.Combine(Application.dataPath, "CatExpress", "Data", "Levels", "Golden", $"trace-{level:0000}-settled.json");
            var expected = JObject.Parse(File.ReadAllText(path))["events"]
                .Select(entry => (Tick: (int)entry[0], Stream: (string)entry[1], Value: (string)entry[2]))
                .GroupBy(entry => entry.Stream).ToDictionary(group => group.Key, group => group.ToArray());
            var actual = trace.GroupBy(entry => entry.Stream).ToDictionary(group => group.Key, group => group.ToArray());
            CollectionAssert.AreEquivalent(expected.Keys, actual.Keys);
            foreach (var stream in expected.Keys)
            {
                var want = expected[stream];
                var got = actual[stream];
                Assert.That(got.Select(entry => entry.Value), Is.EqualTo(want.Select(entry => entry.Value)), $"L{level} {stream}");
                for (var i = 0; i < want.Length; i++)
                    Assert.That(got[i].Tick, Is.EqualTo(want[i].Tick).Within(2), $"L{level} {stream}[{i}]");
            }
        }
    }
}
#endif
