#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;
using CatExpress.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CatExpress.Tests
{
    /// <summary>A two-cell engine is drawn as one rigid model across its first two slots (GDD 5.5, plan M4.1 step 2).</summary>
    public sealed class LongEnginePlayModeTests
    {
        private const string ScenePath = "Assets/CatExpress/Scenes/Game.unity";

        [UnityTest]
        public IEnumerator Gdd_5_6_TunnelRailAndShadowStayInPlaceAndTwoCellEngineFadesAtBothMouths()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var controller = Object.FindObjectOfType<GameController>();
            var board = Object.FindObjectOfType<BoardView>();
            var attempt = BoardTreeChecks.Attempt();
            foreach (var name in new[] { "YardTunnel0", "YardTunnel1", "LoopTunnel0", "LoopTunnel1" })
            {
                var portal = BoardTreeChecks.At(attempt, "Portals/" + name);
                var layout = controller.CurrentSimulation.Layout;
                var yard = name.StartsWith("Yard");
                var baseWidth = yard ? layout.InWidth : layout.Car * 1.65;
                var scale = (float)baseWidth * BoardProjection.WorldUnitsPerPixel;
                var zoneScale = yard ? 1f : board.LoopScale;
                Assert.That(portal.localScale.x, yard ? Is.GreaterThan(scale) : Is.LessThan(scale * zoneScale));
                Assert.That(portal.localScale.y, Is.GreaterThan(scale * zoneScale));
                var rail = BoardTreeChecks.At(portal, "Interior Rail");
                Assert.That(rail.localPosition.z, Is.LessThan(0f));
                Assert.That(rail.localScale.z, Is.LessThan(0.5f), "the rail stays inside the stone shell");
                var shadow = BoardTreeChecks.At(portal, "Interior Shadow").GetComponent<Renderer>();
                Assert.That(shadow.sharedMaterial.shader.name, Is.EqualTo("CatExpress/Tunnel Interior"));
            }

            controller.StartAutoplay();
            var sim = controller.CurrentSimulation;
            var train = sim.Trains[0];
            var block = new MaterialPropertyBlock();
            var fadeAtEntry = false;
            var fadeAtExit = false;
            var opaqueOnLoop = false;
            for (var tick = 0; tick < 1200 && !opaqueOnLoop; tick++)
            {
                controller.AdvanceFrame(Simulation.Dt);
                if (!board.TryGetEngine(train.Id, out var engine))
                    continue;

                var renderers = engine.GetComponentsInChildren<MeshRenderer>();
                bool IsFading(MeshRenderer renderer)
                {
                    renderer.GetPropertyBlock(block, 0);
                    var alpha = block.GetColor("_BaseColor").a;
                    return renderer.sharedMaterial.renderQueue >= 3000 && alpha > 0f && alpha < 1f;
                }

                var fading = renderers.Any(IsFading);
                fadeAtEntry |= train.State == TrainState.Exit && fading;
                fadeAtExit |= train.State == TrainState.Emerge && fading;
                opaqueOnLoop = train.State == TrainState.Loop && !fading;
            }

            Assert.That(fadeAtEntry, Is.True, "engine fades behind the yard portal");
            Assert.That(fadeAtExit, Is.True, "engine fades in from the loop portal");
            Assert.That(opaqueOnLoop, Is.True, "regular paint is restored after the tunnel");
        }

        private static LevelDef TwoCellLevel()
        {
            var level = new LevelDef { Id = "lvl-9999", W = 4, H = 3, Cap = 3, EngineCells = 2 };
            level.Trains.Add(new TrainDef { Id = 0, Color = 0, Cells = { new Cell(3, 0), new Cell(2, 0), new Cell(1, 0), new Cell(0, 0) } });
            level.Trains.Add(new TrainDef { Id = 1, Color = 1, Cells = { new Cell(3, 2), new Cell(2, 2), new Cell(1, 2) } });
            level.Timetable.Add(new TimetableEntry { Color = 0, Count = 1 });
            level.Timetable.Add(new TimetableEntry { Color = 1, Count = 1 });
            return level;
        }

        [UnityTest]
        public IEnumerator Gdd_5_5_TwoCellEngineIsOneRigidViewAtTheMidpointOfItsSlots()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var board = Object.FindObjectOfType<BoardView>();
            Object.FindObjectOfType<GameController>().enabled = false;
            var level = TwoCellLevel();
            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level));
            board.Build(sim);
            yield return null;

            var attempt = BoardTreeChecks.Attempt();
            foreach (var train in sim.Trains)
            {
                var root = BoardTreeChecks.At(attempt, $"Trains/Train{train.Id}");
                var cars = BoardTreeChecks.At(root, "Cars");
                BoardTreeChecks.AssertChildren(cars,
                    new[] { "Engine" }.Concat(Enumerable.Range(2, train.Length - 2).Select(slot => "Carriage" + slot)).ToArray());
                Assert.That(BoardTreeChecks.At(root, "Couplers").childCount, Is.EqualTo(train.Length - 2), "one coupler between each pair of views");

                var cells = train.Def.Cells;
                var first = sim.Layout.CellCentre(cells[0].X, cells[0].Y);
                var second = sim.Layout.CellCentre(cells[1].X, cells[1].Y);
                var expected = (board.YardPoint(first.X, first.Y) + board.YardPoint(second.X, second.Y)) * 0.5f;
                var engine = cars.GetChild(0);
                Assert.That(engine.position.x, Is.EqualTo(expected.x).Within(0.01f), $"train {train.Id} engine x");
                Assert.That(engine.position.z, Is.EqualTo(expected.z - board.ParkedTrainSouthOffset).Within(0.01f), $"train {train.Id} engine z");

                var along = (board.YardPoint(first.X, first.Y) - board.YardPoint(second.X, second.Y)).normalized;
                Assert.That(Vector3.Dot(engine.localRotation * Vector3.forward, along), Is.GreaterThan(0.999f), "the engine points from slot 1 to slot 0");

                Assert.That(engine.GetComponent<TrainCarView>().ShowsEmpty, Is.False, "the engine never turns grey");
                for (var i = 1; i < cars.childCount; i++)
                    Assert.That(cars.GetChild(i).GetComponent<TrainCarView>().ShowsEmpty, Is.False, cars.GetChild(i).name + " still holds its cat");

                Assert.That(train.HasCat(0) || train.HasCat(1), Is.False);
                Assert.That(board.TryGetEngine(train.Id, out var found) && found == engine, Is.True, "TryGetEngine returns the long engine");
            }
        }
    }
}
#endif
