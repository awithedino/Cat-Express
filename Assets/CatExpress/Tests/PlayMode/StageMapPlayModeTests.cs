#if UNITY_EDITOR
using System.Collections;
using CatExpress.Core.LevelData;
using CatExpress.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CatExpress.Tests
{
    /// <summary>The loop keeps one place and size and the yard bottom one line on every level; taps still find their cell.</summary>
    public sealed class StageMapPlayModeTests
    {
        private const string ScenePath = "Assets/CatExpress/Scenes/Game.unity";
        private const float Tolerance = 0.002f;

        [UnityTest]
        public IEnumerator EveryLevelKeepsTheLoopAndTheYardBottomInPlaceAndTapsFindTheirCells()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var controller = Object.FindObjectOfType<GameController>();
            var board = Object.FindObjectOfType<BoardView>();
            var first = Vector3.zero;
            var firstLast = Vector3.zero;
            var firstBottom = Vector3.zero;
            for (var index = 0; index < controller.LevelCount; index++)
            {
                controller.LoadLevel(index);
                yield return null;
                var layout = controller.CurrentSimulation.Layout;
                Assert.That(board.TryGetStation(0, out var station), Is.True);
                Assert.That(board.TryGetStation(board.StationCount - 1, out var last), Is.True);
                var bottom = board.YardPoint(layout.InX, layout.LaneBottom);
                if (index == 0)
                {
                    first = station.transform.position;
                    firstLast = last.transform.position;
                    firstBottom = bottom;
                }

                var id = layout.LevelId;
                var mat = BoardTreeChecks.At(BoardTreeChecks.Attempt(), "Stations/Backdrop/Mat").position;
                var middle = (station.transform.position + last.transform.position) * 0.5f;
                Assert.That(Mathf.Abs(mat.x - middle.x), Is.LessThan(Tolerance), id + " station mat x");
                Assert.That(Mathf.Abs(mat.z - middle.z), Is.LessThan(Tolerance), id + " station mat z");
                Assert.That(Vector3.Distance(station.transform.position, first), Is.LessThan(Tolerance), id + " first station");
                Assert.That(Vector3.Distance(last.transform.position, firstLast), Is.LessThan(Tolerance), id + " last station");
                Assert.That(Vector3.Distance(bottom, firstBottom), Is.LessThan(Tolerance), id + " yard bottom");

                var level = controller.CurrentSimulation.Level;
                for (var y = 0; y < level.H; y++)
                {
                    for (var x = 0; x < level.W; x++)
                    {
                        var centre = layout.CellCentre(x, y);
                        Assert.That(board.TryCell(board.YardPoint(centre.X, centre.Y), out var cell), Is.True, id);
                        Assert.That(cell, Is.EqualTo(new Cell(x, y)), id);
                    }
                }
            }
        }
    }
}
#endif
