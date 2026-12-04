using System.Collections.Generic;
using System.IO;
using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;
using CatExpress.Game;
using CatExpress.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatExpress.Tests
{
    public class TrainVisualTests
    {
        private const string TrainCarPrefabPath = "Assets/CatExpress/Prefabs/Game/TrainCar.prefab";
        private const string TrainEngineLongPrefabPath = "Assets/CatExpress/Prefabs/Game/TrainEngineLong.prefab";
        private const string EngineModelPath = "Assets/CatExpress/Prefabs/Game/Models/EngineVariant1.prefab";
        private const string CarriageModelPath = "Assets/CatExpress/Prefabs/Game/Models/CarriageVariant0.prefab";
        private const string KeyLightPath = "Assets/CatExpress/Prefabs/Game/KeyLight.prefab";
        private const string UrpAssetPath = "Assets/CatExpress/Settings/CatExpress_URP.asset";
        private const string RendererAssetPath = "Assets/CatExpress/Settings/CatExpress_URP_Renderer.asset";
        private const string OutlineMaterialPath = "Assets/CatExpress/Art/Materials/Toon/Tunnel Hull Pilot.mat";
        private const string BoardCameraPrefabPath = "Assets/CatExpress/Prefabs/Game/BoardCamera.prefab";
        private const string BoardPrefabPath = "Assets/CatExpress/Prefabs/Game/Board.prefab";
        private const string StationPrefabPath = "Assets/CatExpress/Prefabs/Game/Station.prefab";

        [TestCase(TrainCarPrefabPath)]
        [TestCase(TrainEngineLongPrefabPath)]
        public void TrainPrefabs_HaveShadowsDisabledOnAllRenderers(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.That(prefab, Is.Not.Null, prefabPath);

            var renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
            Assert.Greater(renderers.Length, 0);

            foreach (var r in renderers)
            {
                Assert.AreEqual(ShadowCastingMode.Off, r.shadowCastingMode,
                    $"{prefabPath} renderer {r.name} should not cast shadows");
                Assert.IsFalse(r.receiveShadows,
                    $"{prefabPath} renderer {r.name} should not receive shadows");
            }
        }

        [Test]
        public void TrainSilhouettes_UseSmoothedNormalOutlineMeshesWithoutSplitCornerTears()
        {
            CheckSilhouetteGroup(EngineModelPath, 1);
            CheckSilhouetteGroup(CarriageModelPath, 2);
        }

        [Test]
        public void WorldShadowSettings_MatchRefinedRangeAndStrength()
        {
            var keyLight = AssetDatabase.LoadAssetAtPath<GameObject>(KeyLightPath);
            Assert.That(keyLight, Is.Not.Null, KeyLightPath);
            var light = keyLight.GetComponentInChildren<Light>(true);
            Assert.That(light, Is.Not.Null);
            Assert.AreEqual(0.55f, light.shadowStrength, 0.01f);

            var urp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(UrpAssetPath);
            Assert.That(urp, Is.Not.Null, UrpAssetPath);
            var urpSo = new SerializedObject(urp);
            Assert.AreEqual(22f, urpSo.FindProperty("m_ShadowDistance").floatValue, 0.5f);
        }

        private static void CheckSilhouetteGroup(string modelPrefabPath, int expectedCount)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPrefabPath);
            Assert.That(prefab, Is.Not.Null, modelPrefabPath);

            var checkedCount = 0;
            foreach (var mr in prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr.name != "Silhouette")
                    continue;

                checkedCount++;
                var mf = mr.GetComponent<MeshFilter>();
                Assert.That(mf, Is.Not.Null);
                var mesh = mf.sharedMesh;
                Assert.That(mesh, Is.Not.Null);
                StringAssert.EndsWith("_Outline", mesh.name, $"{modelPrefabPath} Silhouette should use baked outline mesh");
                Assert.AreEqual(1, mesh.subMeshCount, $"{mesh.name} should have a single submesh");
                Assert.AreEqual(1, mr.sharedMaterials.Length, $"{mr.gameObject.name} should have 1 material slot");

                var verts = mesh.vertices;
                var norms = mesh.normals;
                var firstByKey = new Dictionary<string, Vector3>();
                var posId = new int[verts.Length];
                var idByKey = new Dictionary<string, int>();
                for (var i = 0; i < verts.Length; i++)
                {
                    var v = verts[i];
                    var key = $"{Mathf.RoundToInt(v.x * 1000000f)}_{Mathf.RoundToInt(v.y * 1000000f)}_{Mathf.RoundToInt(v.z * 1000000f)}";
                    if (!idByKey.TryGetValue(key, out var id))
                    {
                        id = idByKey.Count;
                        idByKey[key] = id;
                    }

                    posId[i] = id;
                    if (!firstByKey.TryGetValue(key, out var expected))
                        firstByKey[key] = norms[i];
                    else
                        Assert.Greater(Vector3.Dot(expected.normalized, norms[i].normalized), 0.9999f,
                            $"{mesh.name} has split corner normals at {v}");
                }

                // A watertight hull has every edge shared by exactly two triangles; an open edge always cracks when extruded.
                var tris = mesh.GetTriangles(0);
                var edgeCount = new Dictionary<long, int>();
                for (var t = 0; t < tris.Length; t += 3)
                {
                    for (var k = 0; k < 3; k++)
                    {
                        var a = posId[tris[t + k]];
                        var b = posId[tris[t + (k + 1) % 3]];
                        if (a == b)
                            continue;

                        var lo = Mathf.Min(a, b);
                        var hi = Mathf.Max(a, b);
                        var edge = ((long)lo << 32) | (uint)hi;
                        edgeCount.TryGetValue(edge, out var count);
                        edgeCount[edge] = count + 1;
                    }
                }

                var openEdges = 0;
                foreach (var pair in edgeCount)
                {
                    if (pair.Value == 1)
                        openEdges++;
                }

                Assert.AreEqual(0, openEdges, $"{mesh.name} must be watertight (no open boundary edges)");
            }

            Assert.AreEqual(expectedCount, checkedCount, modelPrefabPath);
        }

        [Test]
        public void WorldAndOutlineSettings_EnableSmaaAndWatertightWidth()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableObject>(RendererAssetPath);
            Assert.That(renderer, Is.Not.Null, RendererAssetPath);
            var rendererSo = new SerializedObject(renderer);
            Assert.That(rendererSo.FindProperty("postProcessData").objectReferenceValue, Is.Not.Null,
                "the renderer needs PostProcessData for SMAA");

            var outlineMaterial = AssetDatabase.LoadAssetAtPath<Material>(OutlineMaterialPath);
            Assert.That(outlineMaterial, Is.Not.Null, OutlineMaterialPath);
            Assert.AreEqual(0.0145f, outlineMaterial.GetFloat("_Width"), 0.001f);

            var cameraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoardCameraPrefabPath);
            Assert.That(cameraPrefab, Is.Not.Null, BoardCameraPrefabPath);
            var foundCameraData = false;
            foreach (var component in cameraPrefab.GetComponentsInChildren<Component>(true))
            {
                if (component == null)
                    continue;

                var so = new SerializedObject(component);
                var pp = so.FindProperty("m_RenderPostProcessing");
                var aa = so.FindProperty("m_Antialiasing");
                if (pp == null || aa == null)
                    continue;

                foundCameraData = true;
                Assert.IsTrue(pp.boolValue, "BoardCamera renders post processing");
                Assert.AreEqual(2, aa.intValue, "BoardCamera uses SMAA (SubpixelMorphologicalAntiAliasing)");
            }

            Assert.IsTrue(foundCameraData, "BoardCamera.prefab has UniversalAdditionalCameraData");
        }

        [Test]
        public void BoardPrefab_UsesDefaultParkedTrainSouthOffset()
        {
            var boardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoardPrefabPath);
            Assert.That(boardPrefab, Is.Not.Null, BoardPrefabPath);

            var boardView = boardPrefab.GetComponent<BoardView>();
            Assert.That(boardView, Is.Not.Null);

            var so = new SerializedObject(boardView);
            var offsetProp = so.FindProperty("parkedTrainSouthOffset");
            Assert.That(offsetProp, Is.Not.Null);
            Assert.AreEqual(0.2f, offsetProp.floatValue, 1e-4f);
        }

        [Test]
        public void StationView_TintsSeatedCatsWithStationCoatColor()
        {
            var stationPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StationPrefabPath);
            Assert.That(stationPrefab, Is.Not.Null, StationPrefabPath);

            var instance = Object.Instantiate(stationPrefab);
            try
            {
                var station = instance.GetComponent<StationView>();
                Assert.That(station, Is.Not.Null);

                var orange = new Color(1.32f, 0.65f, 0.29f, 1f);
                station.Draw(orange, required: 3, have: 1);

                var passenger = instance.GetComponentInChildren<PassengerView>(false);
                Assert.That(passenger, Is.Not.Null);

                var pvSo = new SerializedObject(passenger);
                var curled = pvSo.FindProperty("curled");
                var body = curled.FindPropertyRelative("body").objectReferenceValue as Renderer;
                var bodySlot = curled.FindPropertyRelative("bodySlot").intValue;
                Assert.That(body, Is.Not.Null);

                var block = new MaterialPropertyBlock();
                body.GetPropertyBlock(block, bodySlot);
                var actual = block.GetColor("_BaseColor");
                Assert.AreEqual(orange.r, actual.r, 1e-3f);
                Assert.AreEqual(orange.g, actual.g, 1e-3f);
                Assert.AreEqual(orange.b, actual.b, 1e-3f);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [TestCase("Assets/CatExpress/Prefabs/Game/YardRailCorner.prefab")]
        [TestCase("Assets/CatExpress/Prefabs/Game/JunctionLeft.prefab")]
        [TestCase("Assets/CatExpress/Prefabs/Game/JunctionRight.prefab")]
        public void SmoothRailPrefabs_HaveHighResCurvesAndSleepersBelowRails(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.That(prefab, Is.Not.Null, prefabPath);

            var filter = prefab.GetComponentInChildren<MeshFilter>(true);
            Assert.That(filter, Is.Not.Null, prefabPath);
            var mesh = filter.sharedMesh;
            Assert.That(mesh, Is.Not.Null, prefabPath);
            Assert.GreaterOrEqual(mesh.subMeshCount, 2, prefabPath);

            var railTris = mesh.GetTriangles(0);
            var sleeperTris = mesh.GetTriangles(1);
            Assert.GreaterOrEqual(railTris.Length / 3, 200, prefabPath);

            var verts = mesh.vertices;
            var railMinY = float.MaxValue;
            foreach (var idx in railTris)
                if (verts[idx].y < railMinY) railMinY = verts[idx].y;

            var sleeperMaxY = float.MinValue;
            foreach (var idx in sleeperTris)
                if (verts[idx].y > sleeperMaxY) sleeperMaxY = verts[idx].y;

            Assert.Less(sleeperMaxY, railMinY, prefabPath);
        }

        [Test]
        public void BoardView_SubTickInterpolation_MovesTrainSmoothlyWithoutMutatingSimulation()
        {
            var boardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoardPrefabPath);
            Assert.That(boardPrefab, Is.Not.Null, BoardPrefabPath);

            var issues = new List<ValidationIssue>();
            var doc = LevelReader.Read(File.ReadAllText("Assets/CatExpress/Data/Levels/lvl-0017.json"), issues);
            var sim = new Simulation(doc.Def, ReferenceLayout.ComputePaired(doc.Def));
            var instance = Object.Instantiate(boardPrefab);
            try
            {
                var board = instance.GetComponent<BoardView>();
                board.Build(sim);

                var train = sim.Trains[0];
                Assert.That(sim.Tap(train.Id), Is.EqualTo(TapResult.Departed));

                for (var t = 0; t < 5; t++)
                {
                    board.CaptureTick(sim);
                    sim.Tick();
                }

                var routeDistBefore = train.RouteDistance;
                Assert.That(train.State, Is.EqualTo(TrainState.Exit));
                Assert.Greater(routeDistBefore, 0d);

                board.Draw(sim, 0f);
                Assert.That(board.TryGetEngine(train.Id, out var engine), Is.True);
                var p0 = engine.position;

                board.Draw(sim, 0.5f);
                var pMid = engine.position;

                board.Draw(sim, 1f);
                var p1 = engine.position;

                Assert.AreEqual(routeDistBefore, train.RouteDistance, 1e-9);
                Assert.Greater(Vector3.Distance(p0, p1), 0.001f);
                var expectedMid = (p0 + p1) * 0.5f;
                Assert.Less(Vector3.Distance(pMid, expectedMid), 0.01f);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void YardSouthWeight_StaysFullInsideYardAndFadesToZeroOnPerimeterRail()
        {
            var issues = new List<ValidationIssue>();
            var doc = LevelReader.Read(File.ReadAllText("Assets/CatExpress/Data/Levels/lvl-0017.json"), issues);
            var def = doc.Def;
            var layout = ReferenceLayout.ComputePaired(def);

            for (var y = 0; y < def.H; y++)
            {
                for (var x = 0; x < def.W; x++)
                {
                    var (cx, cy) = layout.CellCentre(x, y);
                    Assert.AreEqual(1f, BoardView.ComputeYardSouthWeight(new Point2(cx, cy), layout, def), 1e-5f,
                        $"Cell ({x},{y}) should keep full south offset");
                }
            }

            var midOutside = (layout.OriginY + layout.LaneTop) * 0.5;
            Assert.AreEqual(0.5f, BoardView.ComputeYardSouthWeight(new Point2(layout.OriginX + layout.Cs * 0.5, midOutside), layout, def), 1e-4f);

            var midX = layout.OriginX + def.W * layout.Cs * 0.5;
            var midY = layout.OriginY + def.H * layout.Cs * 0.5;
            Assert.AreEqual(0f, BoardView.ComputeYardSouthWeight(new Point2(layout.LaneLeft, midY), layout, def), 1e-5f);
            Assert.AreEqual(0f, BoardView.ComputeYardSouthWeight(new Point2(layout.LaneRight, midY), layout, def), 1e-5f);
            Assert.AreEqual(0f, BoardView.ComputeYardSouthWeight(new Point2(midX, layout.LaneTop), layout, def), 1e-5f);
            Assert.AreEqual(0f, BoardView.ComputeYardSouthWeight(new Point2(midX, layout.LaneBottom), layout, def), 1e-5f);
        }

        [Test]
        public void BoardView_TutorialHighlight_SetsTargetAndClearsOnBuildOrClear()
        {
            var boardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoardPrefabPath);
            Assert.That(boardPrefab, Is.Not.Null, BoardPrefabPath);

            var issues = new List<ValidationIssue>();
            var doc = LevelReader.Read(File.ReadAllText("Assets/CatExpress/Data/Levels/lvl-0017.json"), issues);
            var sim = new Simulation(doc.Def, ReferenceLayout.ComputePaired(doc.Def));
            var instance = Object.Instantiate(boardPrefab);
            try
            {
                var board = instance.GetComponent<BoardView>();
                board.Build(sim);
                Assert.AreEqual(-1, board.TutorialHighlightTrainId);

                var targetId = sim.Trains[0].Id;
                board.SetTutorialHighlight(targetId, dimBackground: true);
                Assert.AreEqual(targetId, board.TutorialHighlightTrainId);

                board.ClearTutorialHighlight();
                Assert.AreEqual(-1, board.TutorialHighlightTrainId);

                board.SetTutorialHighlight(targetId, dimBackground: true);
                board.Build(sim);
                Assert.AreEqual(-1, board.TutorialHighlightTrainId);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void StationView_SwapColorOnOpenStation_TriggersSwapAnimation()
        {
            var stationPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StationPrefabPath);
            Assert.That(stationPrefab, Is.Not.Null, StationPrefabPath);

            var instance = Object.Instantiate(stationPrefab);
            try
            {
                var station = instance.GetComponent<StationView>();
                Assert.That(station, Is.Not.Null);

                station.Draw(Color.red, required: 3, have: 0);
                Assert.IsFalse(station.IsSwapAnimating, "Initial station draw should settle immediately.");

                station.Draw(Color.blue, required: 3, have: 0);
                Assert.IsTrue(station.IsSwapAnimating, "Swapping an open station's color must start the swap animation.");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void BoardView_EscapingTrain_PacksCarriagesCloserAndHidesCouplers()
        {
            var boardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoardPrefabPath);
            Assert.That(boardPrefab, Is.Not.Null, BoardPrefabPath);

            var issues = new List<ValidationIssue>();
            var doc = LevelReader.Read(File.ReadAllText("Assets/CatExpress/Data/Levels/lvl-0017.json"), issues);
            var sim = new Simulation(doc.Def, ReferenceLayout.ComputePaired(doc.Def));
            var instance = Object.Instantiate(boardPrefab);
            try
            {
                var board = instance.GetComponent<BoardView>();
                board.Build(sim);

                var train = sim.Trains[0];
                var attempt = instance.transform.Find("Attempt");
                var trainRoot = attempt.Find($"Trains/Train{train.Id}");
                var cars = trainRoot.Find("Cars");
                var engineView = cars.GetChild(0).GetComponent<TrainCarView>();
                var firstCar = cars.GetChild(1).GetComponent<TrainCarView>();
                var coupler0 = trainRoot.Find("Couplers/Coupler0");

                Assert.IsTrue(coupler0.gameObject.activeSelf, "Parked train shows its curved coupler.");
                var parkedHitchGap = Vector3.Distance(engineView.RearHitch, firstCar.FrontHitch);
                Assert.Greater(parkedHitchGap, 0.01f);

                Assert.That(sim.Tap(train.Id), Is.EqualTo(TapResult.Departed));
                var threshold = sim.Layout.Cs * 1.3;
                for (var t = 0; t < 200 && train.RouteDistance < threshold; t++)
                    sim.Tick();

                Assert.GreaterOrEqual(train.RouteDistance, threshold);
                board.Draw(sim);

                Assert.IsFalse(coupler0.gameObject.activeSelf, "Escaped train hides its couplers once packed.");
                Assert.IsTrue(engineView.gameObject.activeSelf && firstCar.gameObject.activeSelf);
                var escapedHitchGap = Vector3.Distance(engineView.RearHitch, firstCar.FrontHitch);
                Assert.Less(escapedHitchGap, parkedHitchGap * 0.5f, "Carriages pack tight behind the escaping engine.");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
