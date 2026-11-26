#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using CatExpress.Core.Layout;
using CatExpress.Core.Sim;
using CatExpress.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CatExpress.Tests
{
    /// <summary>Shared lookups for the runtime tree under Board/Attempt. Names are literal on purpose.</summary>
    internal static class BoardTreeChecks
    {
        public static readonly string[] Sides = { "Top", "Right", "Bottom", "Left" };

        /// <summary>Whether a renderer carries a colour tint. Sprite renderers always hold an internal block for their texture, so only a base colour counts.</summary>
        public static bool IsTinted(Renderer renderer)
        {
            if (!renderer.HasPropertyBlock())
                return false;

            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            return block.HasColor("_BaseColor") || block.HasColor("_Color");
        }

        /// <summary>The live Attempt: a replaced one is inactive until Unity destroys it at the end of the frame.</summary>
        public static Transform Attempt()
        {
            var board = Object.FindObjectOfType<BoardView>().transform;
            var live = board.Cast<Transform>().Where(child => child.name == "Attempt" && child.gameObject.activeSelf).ToArray();
            Assert.That(live, Has.Length.EqualTo(1), "Exactly one live Attempt");
            return live[0];
        }

        public static string[] Names(Transform parent) => parent.Cast<Transform>().Select(child => child.name).ToArray();

        public static Transform At(Transform root, string path)
        {
            var found = root.Find(path);
            Assert.That(found, Is.Not.Null, path);
            return found;
        }

        public static void AssertChildren(Transform parent, params string[] names) =>
            Assert.That(Names(parent), Is.EqualTo(names), parent.name);

        public static void AssertNeutral(Transform group)
        {
            Assert.That(group.localPosition, Is.EqualTo(Vector3.zero), group.name);
            Assert.That(group.localRotation, Is.EqualTo(Quaternion.identity), group.name);
            Assert.That(group.localScale, Is.EqualTo(Vector3.one), group.name);
        }

        public static string[] Numbered(string prefix, int from, int count) =>
            Enumerable.Range(from, count).Select(i => prefix + i).ToArray();

        /// <summary>Station ring groups and their tile counts (GDD loop of columns x rows tiles).</summary>
        public static void AssertStationRing(Transform ring)
        {
            var columns = ReferenceLayout.StationGridColumns;
            var rows = ReferenceLayout.StationGridRows;
            AssertChildren(ring, "Corners", "Top", "Right", "Bottom", "Left");
            AssertChildren(At(ring, "Corners"), "TopLeft", "TopRight", "BottomRight", "BottomLeft");
            Assert.That(At(ring, "Top").childCount, Is.EqualTo(columns));
            Assert.That(At(ring, "Bottom").childCount, Is.EqualTo(columns));
            Assert.That(At(ring, "Left").childCount, Is.EqualTo(rows));
            Assert.That(At(ring, "Right").childCount, Is.EqualTo(rows + 1), "Right side holds the depot junction too");
            Assert.That(ring.Cast<Transform>().Sum(group => group.childCount), Is.EqualTo(5 + 2 * (columns + rows)));
            Assert.That(At(ring, "Top/JunctionLeft"), Is.Not.Null);
            Assert.That(At(ring, "Top/JunctionRight"), Is.Not.Null);
            var right = Numbered("Tile", 0, rows).ToList();
            right.Insert(rows / 2, "DepotJunction");
            AssertChildren(At(ring, "Right"), right.ToArray());
        }
    }

    /// <summary>The regrouped Board/Attempt hierarchy: shape, neutral groups, counts and the view accessors.</summary>
    public sealed class BoardTreePlayModeTests
    {
        private const string ScenePath = "Assets/CatExpress/Scenes/Game.unity";
        private const int MaxTicks = 60 * 240;

        private static IEnumerator LoadGame()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PairedTunnels_EveryLevelBuildsTheGroupedTree()
        {
            yield return LoadGame();
            var controller = Object.FindObjectOfType<GameController>();
            var board = Object.FindObjectOfType<BoardView>();
            Assert.That(controller.CurrentSimulation.Layout.PairedTunnels, Is.True);
            for (var level = 0; level < controller.LevelCount; level++)
            {
                controller.LoadLevel(level);
                yield return null;
                var sim = controller.CurrentSimulation;
                var attempt = BoardTreeChecks.Attempt();
                Assert.That(attempt.parent, Is.SameAs(board.transform), $"L{level + 1}");
                Assert.That(board.transform.Cast<Transform>().Count(child => child.name == "Attempt"), Is.EqualTo(1),
                    "The replaced Attempt is gone");
                CheckPaired(board, attempt, sim, level + 1);
            }
        }

        private static void CheckPaired(BoardView board, Transform attempt, Simulation sim, int level)
        {
            var columns = ReferenceLayout.StationGridColumns;
            var rows = ReferenceLayout.StationGridRows;
            var width = sim.Level.W;
            var height = sim.Level.H;
            BoardTreeChecks.AssertChildren(attempt, "Terrain", "Yard", "Stations", "Depot", "Portals", "Trains", "Passengers", "LoopSign");
            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Terrain"), "Field",
                board.UsesMountain ? "Mountain" : "Plateau", "Ballast", "Dressing");
            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Terrain/Ballast"),
                "LoopFringe", "Loop", "YardFringe", "Yard", "DepotFringe", "Depot");
            Assert.That(board.Plateau, Is.Not.Null, $"L{level} plateau");
            Assert.That(board.Plateau.IsValid, Is.True, $"L{level} ramp fits behind the yard arches");
            var raised = (float)board.Plateau.Height;
            Assert.That(BoardTreeChecks.At(attempt, "Stations/Platforms/Station0").localPosition.y,
                Is.EqualTo(raised).Within(1e-4f), $"L{level} stations stand on the plateau");
            if (board.UsesMountain)
            {
                // The code puts the loop 0.07 above the terrace it stands on; the mesh must agree on every level.
                var station = BoardTreeChecks.At(attempt, "Stations/Platforms/Station0").localPosition;
                var terrace = board.MountainHeightAt(station.x, station.z);
                Assert.That(terrace, Is.Not.Null, $"L{level} the first station stands on the mountain");
                Assert.That(station.y - terrace.Value, Is.EqualTo(0.07f).Within(0.01f), $"L{level} the loop stands on the terrace");
                var yardCorner = BoardTreeChecks.At(attempt, "Yard/Ring/Corners/Corner0").localPosition;
                Assert.That(board.MountainHeightAt(yardCorner.x, yardCorner.z), Is.Null, $"L{level} the yard is on open ground");
            }

            Assert.That(BoardTreeChecks.At(attempt, "Yard/Ring/Corners/Corner0").localPosition.y,
                Is.EqualTo(0f).Within(1e-4f), $"L{level} the yard stays at ground level");
            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Yard"), "Backdrop", "Ring");
            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Stations"), "Backdrop", "Glow", "Ring", "Platforms");
            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Depot"), "Home", "Branch");
            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Portals"),
                "YardTunnel0", "LoopTunnel0", "YardTunnel1", "LoopTunnel1");

            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Yard/Backdrop"), "Mat", "Grid");
            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Yard/Backdrop/Grid"), "Columns", "Rows");
            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Yard/Backdrop/Grid/Columns"),
                BoardTreeChecks.Numbered("Column", 0, width + 1));
            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Yard/Backdrop/Grid/Rows"),
                BoardTreeChecks.Numbered("Row", 0, height + 1));

            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Stations/Backdrop"), "Mat", "Grid");
            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Stations/Backdrop/Grid"), "Columns", "Rows");
            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Stations/Backdrop/Grid/Columns"),
                BoardTreeChecks.Numbered("Column", 1, columns - 1));
            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Stations/Backdrop/Grid/Rows"),
                BoardTreeChecks.Numbered("Row", 1, rows - 1));
            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(attempt, "Stations/Platforms"),
                BoardTreeChecks.Numbered("Station", 0, sim.Stations.Count));

            var yardRing = BoardTreeChecks.At(attempt, "Yard/Ring");
            BoardTreeChecks.AssertChildren(yardRing, "Corners", "Top", "Right", "Bottom", "Left");
            BoardTreeChecks.AssertChildren(BoardTreeChecks.At(yardRing, "Corners"), "Corner0", "Corner1", "Corner2", "Corner3");
            var sideTiles = new[] { width, height, width, height };
            for (var side = 0; side < 4; side++)
                Assert.That(BoardTreeChecks.At(yardRing, BoardTreeChecks.Sides[side]).childCount, Is.EqualTo(sideTiles[side]),
                    BoardTreeChecks.Sides[side]);
            Assert.That(BoardTreeChecks.At(yardRing, "Top/Junction0"), Is.Not.Null);
            Assert.That(BoardTreeChecks.At(yardRing, $"Top/Junction{width - 1}"), Is.Not.Null);
            BoardTreeChecks.AssertStationRing(BoardTreeChecks.At(attempt, "Stations/Ring"));

            var trains = BoardTreeChecks.At(attempt, "Trains");
            Assert.That(trains.childCount, Is.EqualTo(sim.Trains.Count));
            foreach (var train in sim.Trains)
            {
                var root = BoardTreeChecks.At(trains, $"Train{train.Id}");
                BoardTreeChecks.AssertChildren(root, "Cars", "Couplers");
                var cars = BoardTreeChecks.At(root, "Cars");
                var carriageCount = train.Length - train.EngineCells;
                Assert.That(BoardTreeChecks.Names(cars), Is.EqualTo(
                    new[] { "Engine" }.Concat(BoardTreeChecks.Numbered("Carriage", train.EngineCells, carriageCount))), root.name);
                Assert.That(cars.Cast<Transform>().All(car => car.GetComponent<TrainCarView>() != null), Is.True, root.name);
                BoardTreeChecks.AssertChildren(BoardTreeChecks.At(root, "Couplers"),
                    BoardTreeChecks.Numbered("Coupler", 0, carriageCount));
                Assert.That(board.TryGetTrainRoot(train.Id, out var found), Is.True);
                Assert.That(found, Is.SameAs(root), "TryGetTrainRoot is Trains/Train{id}");
                Assert.That(board.TryGetEngine(train.Id, out var engine) ? engine.parent : cars, Is.SameAs(cars));
            }

            for (var i = 0; i < sim.Stations.Count; i++)
            {
                Assert.That(board.TryGetStation(i, out var station), Is.True);
                Assert.That(station.transform, Is.SameAs(BoardTreeChecks.At(attempt, $"Stations/Platforms/Station{i}")));
            }

            AssertGlowStrip(board, BoardTreeChecks.At(attempt, "Stations/Glow"), $"L{level}");
            foreach (var rail in BoardTreeChecks.At(attempt, "Stations/Ring").GetComponentsInChildren<Renderer>())
                Assert.That(BoardTreeChecks.IsTinted(rail), Is.False, $"{rail.name}: the rails keep their baked look");

            AssertGroupsNeutralAndBackdropsPlain(attempt, sim);
        }

        private static void AssertGlowStrip(BoardView board, Transform glow, string label)
        {
            BoardTreeChecks.AssertNeutral(glow);
            Assert.That(board.GlowRenderer, Is.Not.Null, label);
            Assert.That(board.GlowRenderer.transform, Is.SameAs(glow), label);
            Assert.That(glow.GetComponent<RibbonView>(), Is.Not.Null, label);
            var mesh = glow.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh, Is.Not.Null, label);
            Assert.That(mesh.vertexCount, Is.GreaterThan(0).And.EqualTo(2 * 192), label);
            Assert.That(board.GlowRenderer.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off), label);
        }

        private static void AssertGroupsNeutralAndBackdropsPlain(Transform attempt, Simulation sim)
        {
            var groups = new[]
            {
                "Yard", "Yard/Backdrop", "Yard/Backdrop/Grid", "Yard/Backdrop/Grid/Columns", "Yard/Backdrop/Grid/Rows",
                "Yard/Ring", "Yard/Ring/Corners", "Yard/Ring/Top", "Yard/Ring/Right", "Yard/Ring/Bottom", "Yard/Ring/Left",
                "Stations", "Stations/Backdrop", "Stations/Backdrop/Grid", "Stations/Backdrop/Grid/Columns",
                "Stations/Backdrop/Grid/Rows", "Stations/Ring", "Stations/Ring/Corners", "Stations/Ring/Top",
                "Stations/Ring/Right", "Stations/Ring/Bottom", "Stations/Ring/Left", "Stations/Platforms",
                "Depot", "Portals", "Trains", "Passengers"
            };
            BoardTreeChecks.AssertNeutral(attempt);
            foreach (var path in groups)
                BoardTreeChecks.AssertNeutral(BoardTreeChecks.At(attempt, path));
            foreach (var train in sim.Trains)
            {
                var root = BoardTreeChecks.At(attempt, $"Trains/Train{train.Id}");
                BoardTreeChecks.AssertNeutral(root);
                BoardTreeChecks.AssertNeutral(BoardTreeChecks.At(root, "Cars"));
                BoardTreeChecks.AssertNeutral(BoardTreeChecks.At(root, "Couplers"));
            }

            foreach (var path in new[] { "Yard/Backdrop", "Stations/Backdrop" })
            {
                foreach (var part in BoardTreeChecks.At(attempt, path).GetComponentsInChildren<Component>(true))
                    Assert.That(part is Transform || part is MeshFilter || part is MeshRenderer, Is.True,
                        $"{path}: backdrop parts are plain meshes, found {part.GetType().Name} on {part.name}");
            }
        }

        [UnityTest]
        public IEnumerator HoppingPassengersLiveUnderPassengersAndRestartBuildsAFreshTree()
        {
            yield return LoadGame();
            var controller = Object.FindObjectOfType<GameController>();
            controller.StartAutoplay();
            var sim = controller.CurrentSimulation;
            var seen = false;
            while (!sim.Ended && sim.Ticks < MaxTicks && !seen)
            {
                controller.AdvanceFrame(3 * Simulation.Dt);
                var passengers = BoardTreeChecks.At(BoardTreeChecks.Attempt(), "Passengers");
                seen = passengers.childCount > 0;
                if (seen)
                {
                    Assert.That(passengers.Cast<Transform>().All(marker => marker.GetComponent<PassengerView>() != null), Is.True);
                    Assert.That(BoardTreeChecks.Attempt().GetComponentsInChildren<TrainCarView>().Any(car => car.ShowsEmpty), Is.True,
                        "the carriage a cat left turns grey");
                }

                yield return null;
            }

            Assert.That(seen, Is.True, "A cat should hop during autoplay");
            BoardTreeChecks.AssertChildren(BoardTreeChecks.Attempt(), "Terrain", "Yard", "Stations", "Depot", "Portals", "Trains", "Passengers", "LoopSign");

            controller.Restart();
            yield return null;
            var fresh = BoardTreeChecks.Attempt();
            Assert.That(BoardTreeChecks.At(fresh, "Passengers").childCount, Is.Zero, "Markers are rebuilt on demand");
            BoardTreeChecks.AssertChildren(fresh, "Terrain", "Yard", "Stations", "Depot", "Portals", "Trains", "Passengers", "LoopSign");
        }
    }
}
#endif
