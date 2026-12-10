#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CatExpress.Core.Layout;
using CatExpress.Core.Sim;
using CatExpress.Game;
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
        internal const int LossLevelIndex = 4;
        internal static readonly (int Tick, int Id, TapResult Result)[] LossTaps =
        {
            (10, 0, TapResult.CraneLifted),
            (20, 4, TapResult.Departed),
            (30, 5, TapResult.Departed),
            (40, 3, TapResult.NoRoom)
        };

        [UnityTest]
        public IEnumerator PairedTunnels_AllStoredSolutionsWinAndBothPortalsDeliverMatchingCats()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var controller = Object.FindObjectOfType<GameController>();
            Assert.That(controller.LevelCount, Is.EqualTo(35));
            var hud = Object.FindObjectOfType<GameHud>();
            var usedPortals = new HashSet<int>();
            for (var level = 0; level < controller.LevelCount; level++)
            {
                Assert.That(controller.LevelIndex, Is.EqualTo(level));
                controller.StartAutoplay();
                var sim = controller.CurrentSimulation;
                Assert.That(sim.Level.EngineCells, Is.EqualTo(2), $"Level {level + 1}");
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
                BoardTreeChecks.AssertStationRing(BoardTreeChecks.At(BoardTreeChecks.Attempt(), "Stations/Ring"));
                var depotTurn = layout.LoopPointAt(layout.Sw);
                Assert.That(depotTurn.X, Is.EqualTo(layout.X1 + layout.R).Within(0.0001));
                Assert.That(depotTurn.Y, Is.EqualTo(layout.Yc).Within(0.0001));
                var beforeDepot = layout.LoopPointAt(layout.Sw - layout.StationTileSize);
                Assert.That(beforeDepot.X, Is.EqualTo(depotTurn.X).Within(0.0001), "The depot is on a straight side.");
                var stationRing = BoardTreeChecks.At(BoardTreeChecks.Attempt(), "Stations/Ring");
                Assert.That(stationRing.Find("Top/JunctionLeft"), Is.Not.Null);
                Assert.That(stationRing.Find("Top/JunctionRight"), Is.Not.Null);
                Assert.That(stationRing.Find("Right/DepotJunction"), Is.Not.Null);
                foreach (var station in Object.FindObjectsOfType<StationView>())
                    Assert.That(station.transform.localScale.x, Is.EqualTo(2 * layout.StationTileSize * BoardProjection.WorldUnitsPerPixel * Object.FindObjectOfType<BoardView>().LoopScale).Within(0.0001));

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
                controller.AdvanceFrame(1);
                Assert.That(hud.ResultVisible, Is.True);
                var winTicks = sim.Ticks;
                controller.AdvanceFrame(1);
                Assert.That(sim.Ticks, Is.EqualTo(winTicks), "The result panel pauses the simulation.");
                FindButton("Action").onClick.Invoke();
            }

            CollectionAssert.AreEquivalent(new[] { 0, 1 }, usedPortals);
            Assert.That(controller.LevelIndex, Is.Zero, "Final Play again returns to the first level.");
            Assert.That(hud.ResultVisible, Is.False);
        }

        private static void CheckYardRing(Simulation simulation)
        {
            Assert.That(GameObject.Find("YardRails"), Is.Null, "The playable grid must be bare.");
            var ring = BoardTreeChecks.At(BoardTreeChecks.Attempt(), "Yard/Ring");
            var board = Object.FindObjectOfType<BoardView>();
            var layout = simulation.Layout;
            var width = simulation.Level.W;
            var height = simulation.Level.H;
            BoardTreeChecks.AssertChildren(ring, "Corners", "Top", "Right", "Bottom", "Left");
            Assert.That(BoardTreeChecks.At(ring, "Corners").childCount, Is.EqualTo(4));
            var sideTiles = new[] { width, height, width, height };
            for (var side = 0; side < sideTiles.Length; side++)
                Assert.That(BoardTreeChecks.At(ring, BoardTreeChecks.Sides[side]).childCount, Is.EqualTo(sideTiles[side]),
                    BoardTreeChecks.Sides[side]);
            Assert.That(ring.Cast<Transform>().Sum(group => group.childCount), Is.EqualTo(4 + 2 * (width + height)));

            var corners = new[]
            {
                board.YardPoint(layout.LaneLeft, layout.LaneTop),
                board.YardPoint(layout.LaneRight, layout.LaneTop),
                board.YardPoint(layout.LaneRight, layout.LaneBottom),
                board.YardPoint(layout.LaneLeft, layout.LaneBottom)
            };
            for (var side = 0; side < corners.Length; side++)
            {
                var corner = BoardTreeChecks.At(ring, $"Corners/Corner{side}");
                var nextCorner = BoardTreeChecks.At(ring, $"Corners/Corner{(side + 1) % corners.Length}");
                Assert.That((corner.position - corners[side]).sqrMagnitude, Is.LessThan(0.000001f));
                var cursor = corner.TransformPoint(Vector3.right * 0.5f);
                var tileCount = side % 2 == 0 ? width : height;
                for (var i = 0; i < tileCount; i++)
                {
                    var opening = layout.PairedTunnels && side == 0 && (i == 0 || i == tileCount - 1);
                    var tile = BoardTreeChecks.At(ring, $"{BoardTreeChecks.Sides[side]}/{(opening ? "Junction" : "Tile")}{i}");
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
            controller.LoadLevel(LossLevelIndex);
            var sim = controller.CurrentSimulation;
            Assert.That(sim.Level.Id, Is.EqualTo("lvl-0028"));
            FindButton("Crane").onClick.Invoke();
            var cues = new List<SimEventKind>();
            controller.EventDispatched += cue => cues.Add(cue.Kind);
            foreach (var (tick, id, result) in LossTaps)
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
            FindButton("GiveUp").onClick.Invoke();
            Assert.That(FindButton("Action").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Restart"));
            FindButton("Action").onClick.Invoke();
            Assert.That(controller.LevelIndex, Is.EqualTo(LossLevelIndex));
            Assert.That(controller.CurrentSimulation.Load, Is.Zero);
            Assert.That(controller.CurrentSimulation.CraneBoosters, Is.EqualTo(1));
            Assert.That(controller.CurrentSimulation.StationBellBoosters, Is.EqualTo(1));
            Assert.That(controller.CurrentSimulation.TreatBoosters, Is.EqualTo(1));
            Assert.That(hud.ResultVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator M3_CarriageTapBoostersRestartAndSceneReloadUseFreshState()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var controller = Object.FindObjectOfType<GameController>();
            controller.LoadLevel(2);
            var sim = controller.CurrentSimulation;
            var train = sim.Trains.First(t => !sim.Probe(t, out _));

            Canvas.ForceUpdateCanvases();
            foreach (var name in new[] { "Crane", "StationBell", "Treat" })
            {
                var label = FindButton(name).GetComponentInChildren<TMP_Text>();
                Assert.That(label.fontSize, Is.GreaterThan(0), $"{name} needs a visible label.");
            }

            Assert.That(TapCarriage(controller, train), Is.EqualTo(TapResult.Blocked));
            var bellTrain = sim.Trains.First(t => sim.Probe(t, out _) && sim.Stations.All(s => s.Color != t.Color));
            Assert.That(TapCarriage(controller, bellTrain), Is.EqualTo(TapResult.Departed));
            FindButton("StationBell").onClick.Invoke();
            Assert.That(sim.StationBellBoosters, Is.Zero);
            Assert.That(sim.Stations.Any(s => s.Color == bellTrain.Color), Is.True);

            FindButton("Treat").onClick.Invoke();
            Assert.That(sim.TreatArmed, Is.True);
            var treatStationIndex = sim.Stations.First(s => s.State == StationState.Open && s.Color != train.Color).Index;
            Assert.That(Object.FindObjectOfType<BoardView>().TryGetStation(treatStationIndex, out var treatStation), Is.True);
            var stationPos = Camera.main.WorldToScreenPoint(treatStation.transform.position);
            controller.TapScreenPoint(stationPos);
            // The fish drops first; the Treat is applied when it lands.
            Assert.That(sim.TreatBoosters, Is.EqualTo(1));
            for (var i = 0; i < 30 && controller.IsTreatDropping; i++)
                controller.AdvanceFrame(0.1);
            Assert.That(sim.TreatArmed, Is.False);
            Assert.That(sim.TreatBoosters, Is.Zero);

            FindButton("Crane").onClick.Invoke();
            Assert.That(TapCarriage(controller, train), Is.EqualTo(TapResult.CraneLifted));
            Assert.That(sim.CraneBoosters, Is.Zero);
            var board = Object.FindObjectOfType<BoardView>();
            for (var i = 0; i < 30 && board.IsCraneAnimating; i++)
                controller.AdvanceFrame(0.25);
            Assert.That(board.IsCraneAnimating, Is.False, "Crane carry animation should finish.");
            var before = sim.Ticks;
            controller.AdvanceFrame(1);
            Assert.That(sim.Ticks - before, Is.EqualTo(3));

            var hud = Object.FindObjectOfType<GameHud>();
            HudPausePlayModeTests.OpenSettingsAndPress(hud, "restartButton");
            yield return HudPausePlayModeTests.WaitForSettingsToClose(hud);
            Assert.That(controller.CurrentSimulation, Is.Not.SameAs(sim));
            AssertFresh(controller, expectedLevel: 2);

            // Passive idle nudge triggers HintTrainId without a Hint button.
            controller.AdvanceFrame(10.5);
            Assert.That(controller.CurrentSimulation.HintTrainId, Is.GreaterThanOrEqualTo(0));

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            AssertFresh(Object.FindObjectOfType<GameController>());
        }

        private static void AssertFresh(GameController controller, int expectedLevel = 0)
        {
            var sim = controller.CurrentSimulation;
            Assert.That(controller.LevelIndex, Is.EqualTo(expectedLevel));
            Assert.That(sim.Load, Is.Zero);
            Assert.That(sim.Toots, Is.Zero);
            Assert.That(sim.Cap, Is.EqualTo(sim.Level.Cap));
            Assert.That(sim.Trains.All(train => train.State == TrainState.Idle), Is.True);
            Assert.That(sim.CraneBoosters, Is.EqualTo(1));
            Assert.That(sim.StationBellBoosters, Is.EqualTo(1));
            Assert.That(sim.TreatBoosters, Is.EqualTo(1));
        }

        private static TapResult TapCarriage(GameController controller, Train train)
        {
            var cell = train.Def.Cells[train.EngineCells];
            var centre = controller.CurrentSimulation.Layout.CellCentre(cell.X, cell.Y);
            var screen = Camera.main.WorldToScreenPoint(Object.FindObjectOfType<BoardView>().YardPoint(centre.X, centre.Y));
            return controller.TapScreenPoint(screen);
        }

        private static Button FindButton(string name) =>
            Object.FindObjectsOfType<Button>().Single(button => button.gameObject.name == name);

    }
}
#endif
