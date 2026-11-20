#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatExpress.Core.Layout;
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
            UsePrototypeTunnels(controller);
            Assert.That(controller.LevelCount, Is.EqualTo(8));

            for (var level = 0; level < controller.LevelCount; level++)
            {
                Assert.That(controller.LevelIndex, Is.EqualTo(level));
                CheckTrackMeshes();
                CheckYardRing(controller.CurrentSimulation);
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
        public IEnumerator PairedTunnels_AllStoredSolutionsWinAndBothPortalsDeliverMatchingCats()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var controller = Object.FindObjectOfType<GameController>();
            var usedPortals = new HashSet<int>();
            for (var level = 0; level < controller.LevelCount; level++)
            {
                controller.LoadLevel(level);
                controller.StartAutoplay();
                var sim = controller.CurrentSimulation;
                var layout = sim.Layout;
                Assert.That(layout.PairedTunnels, Is.True);
                Assert.That(layout.YardPortalX(0), Is.LessThan(layout.YardPortalX(1)));
                Assert.That(layout.LoopJoin(0), Is.LessThan(layout.LoopJoin(1)));
                for (var station = 1; station < sim.Stations.Count; station++)
                    Assert.That(layout.StationX[station] - layout.StationX[station - 1],
                        Is.EqualTo(2 * layout.StationTileSize).Within(0.0001));
                foreach (var train in sim.Trains)
                {
                    var route = layout.ExitRoute(train.Def);
                    var portal = layout.PortalFor(train.Def);
                    Assert.That(route.Points.Last().X, Is.EqualTo(layout.YardPortalX(portal)).Within(0.0001));
                }
                CheckYardRing(sim);
                var stationRing = GameObject.Find("StationRing").transform;
                Assert.That(stationRing.GetComponentsInChildren<Transform>()
                    .Count(part => part.parent == stationRing),
                    Is.EqualTo(5 + 2 * (ReferenceLayout.StationGridColumns + ReferenceLayout.StationGridRows)));
                var depotTurn = layout.LoopPointAt(layout.Sw);
                Assert.That(depotTurn.X, Is.EqualTo(layout.X1 + layout.R).Within(0.0001));
                Assert.That(depotTurn.Y, Is.EqualTo(layout.Yc).Within(0.0001));
                var beforeDepot = layout.LoopPointAt(layout.Sw - layout.StationTileSize);
                Assert.That(beforeDepot.X, Is.EqualTo(depotTurn.X).Within(0.0001), "The depot is on a straight side.");
                Assert.That(GameObject.Find("StationJunctionLeft"), Is.Not.Null);
                Assert.That(GameObject.Find("StationJunctionRight"), Is.Not.Null);
                Assert.That(GameObject.Find("DepotJunction"), Is.Not.Null);
                foreach (var station in Object.FindObjectsOfType<StationView>())
                    Assert.That(station.transform.localScale.x, Is.EqualTo(2 * layout.StationTileSize * BoardProjection.WorldUnitsPerPixel).Within(0.0001));

                void CheckDelivery(SimEvent cue)
                {
                    if (cue.Kind == SimEventKind.TrainEmerged)
                    {
                        var train = sim.Trains.Single(t => t.Id == cue.Subject);
                        usedPortals.Add(train.Portal);
                        Assert.That(train.Route.Points[0].X, Is.EqualTo(layout.LoopPortalX(train.Portal)).Within(0.0001));
                    }
                    if (cue.Kind == SimEventKind.CatHopped)
                        Assert.That(sim.Stations[cue.Other].Color, Is.EqualTo(sim.Trains.Single(t => t.Id == cue.Subject).Color));
                }

                controller.EventDispatched += CheckDelivery;
                try
                {
                    while (!sim.Ended && sim.Ticks < MaxTicks)
                    {
                        for (var frame = 0; frame < 60 && !sim.Ended; frame++)
                            controller.AdvanceFrame(3 * Simulation.Dt);
                        yield return null;
                    }
                    Assert.That(sim.Won, Is.True, $"Level {level + 1}");
                }
                finally
                {
                    controller.EventDispatched -= CheckDelivery;
                }
            }

            CollectionAssert.AreEquivalent(new[] { 0, 1 }, usedPortals);
        }

        private static void UsePrototypeTunnels(GameController controller)
        {
            var data = new UnityEditor.SerializedObject(controller);
            data.FindProperty("pairedTunnels").boolValue = false;
            data.ApplyModifiedPropertiesWithoutUndo();
            controller.Restart();
        }

        private static void CheckTrackMeshes()
        {
            var tracks = Object.FindObjectsOfType<TrackView>();
            Assert.That(tracks.Select(track => track.name), Is.EquivalentTo(new[]
            {
                "Loop", "TunnelApproach", "LoopApproach", "HomeBranch"
            }));
            foreach (var track in tracks)
            {
                var parts = track.GetComponentsInChildren<MeshFilter>();
                Assert.That(parts, Has.Length.EqualTo(2), track.name);
                foreach (var part in parts)
                {
                    Assert.That(part.sharedMesh.vertexCount, Is.GreaterThan(0), part.name);
                    Assert.That(part.sharedMesh.bounds.size.sqrMagnitude, Is.GreaterThan(0f), part.name);
                }
            }
        }

        private static void CheckYardRing(Simulation simulation)
        {
            Assert.That(GameObject.Find("YardRails"), Is.Null, "The playable grid must be bare.");
            var ring = GameObject.Find("YardRing").transform;
            var layout = simulation.Layout;
            var width = simulation.Level.W;
            var height = simulation.Level.H;
            Assert.That(ring.childCount, Is.EqualTo(4 + 2 * (width + height)));

            var corners = new[]
            {
                BoardProjection.World(layout.LaneLeft, layout.LaneTop),
                BoardProjection.World(layout.LaneRight, layout.LaneTop),
                BoardProjection.World(layout.LaneRight, layout.LaneBottom),
                BoardProjection.World(layout.LaneLeft, layout.LaneBottom)
            };
            for (var side = 0; side < corners.Length; side++)
            {
                var corner = ring.Find($"Corner{side + 1}");
                var nextCorner = ring.Find($"Corner{(side + 1) % corners.Length + 1}");
                Assert.That((corner.localPosition - corners[side]).sqrMagnitude, Is.LessThan(0.000001f));
                var cursor = corner.TransformPoint(Vector3.right * 0.5f);
                var tileCount = side % 2 == 0 ? width : height;
                for (var i = 0; i < tileCount; i++)
                {
                    var opening = layout.PairedTunnels && side == 0 && (i == 0 || i == tileCount - 1);
                    var tile = ring.Find(opening ? $"YardJunction{i + 1}" : $"Side{side + 1}Tile{i + 1}");
                    var forward = opening ? Vector3.left : Vector3.forward;
                    var start = tile.TransformPoint(forward * -0.5f);
                    Assert.That((start - cursor).sqrMagnitude, Is.LessThan(0.000001f), tile.name);
                    cursor = tile.TransformPoint(forward * 0.5f);
                }

                var incoming = nextCorner.TransformPoint(Vector3.back * 0.5f);
                Assert.That((incoming - cursor).sqrMagnitude, Is.LessThan(0.000001f), nextCorner.name);
            }
        }

        [UnityTest]
        public IEnumerator M3_NoRoomAndOutOfMovesReachTheFailPanelAndCanRetry()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var controller = Object.FindObjectOfType<GameController>();
            var hud = Object.FindObjectOfType<GameHud>();
            UsePrototypeTunnels(controller);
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
