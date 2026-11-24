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
                var expected = (BoardProjection.World(first.X, first.Y) + BoardProjection.World(second.X, second.Y)) * 0.5f;
                var engine = cars.GetChild(0);
                Assert.That(engine.localPosition.x, Is.EqualTo(expected.x).Within(0.01f), $"train {train.Id} engine x");
                Assert.That(engine.localPosition.z, Is.EqualTo(expected.z).Within(0.01f), $"train {train.Id} engine z");

                var along = (BoardProjection.World(first.X, first.Y) - BoardProjection.World(second.X, second.Y)).normalized;
                Assert.That(Vector3.Dot(engine.localRotation * Vector3.forward, along), Is.GreaterThan(0.999f), "the engine points from slot 1 to slot 0");

                Assert.That(engine.Find("Visual/Passenger").gameObject.activeSelf, Is.False, "the engine carries no cat");
                for (var i = 1; i < cars.childCount; i++)
                    Assert.That(cars.GetChild(i).Find("Visual/Passenger").gameObject.activeSelf, Is.True, cars.GetChild(i).name);

                Assert.That(train.HasCat(0) || train.HasCat(1), Is.False);
                Assert.That(board.TryGetEngine(train.Id, out var found) && found == engine, Is.True, "TryGetEngine returns the long engine");
            }
        }
    }
}
#endif
