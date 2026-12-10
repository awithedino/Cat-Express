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
        public void WorldAndOutlineSettings_MobileUrpAndWatertightWidth()
        {
            var urp = AssetDatabase.LoadAssetAtPath<ScriptableObject>(UrpAssetPath);
            Assert.That(urp, Is.Not.Null, UrpAssetPath);
            var urpSo = new SerializedObject(urp);
            Assert.IsFalse(urpSo.FindProperty("m_SupportsHDR").boolValue, "URP disables HDR on mobile");
            Assert.AreEqual(2, urpSo.FindProperty("m_MSAA").intValue, "URP uses 2x MSAA on mobile");
            Assert.AreEqual(1024, urpSo.FindProperty("m_MainLightShadowmapResolution").intValue, "URP uses 1024px shadow map");
            Assert.IsFalse(urpSo.FindProperty("m_SoftShadowsSupported").boolValue, "URP disables soft shadows on mobile");

            var outlineMaterial = AssetDatabase.LoadAssetAtPath<Material>(OutlineMaterialPath);
            Assert.That(outlineMaterial, Is.Not.Null, OutlineMaterialPath);
            Assert.AreEqual(0.010f, outlineMaterial.GetFloat("_Width"), 0.001f);

            var cameraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoardCameraPrefabPath);
            Assert.That(cameraPrefab, Is.Not.Null, BoardCameraPrefabPath);
            var camera = cameraPrefab.GetComponent<Camera>();
            Assert.That(camera, Is.Not.Null, "BoardCamera.prefab has Camera");
            Assert.IsFalse(camera.allowHDR, "BoardCamera disables HDR");
            Assert.IsTrue(camera.allowMSAA, "BoardCamera keeps MSAA enabled");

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
                Assert.IsFalse(pp.boolValue, "BoardCamera disables unused post processing");
                Assert.AreEqual(0, aa.intValue, "BoardCamera disables SMAA in favor of 2x MSAA");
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

                var actual = CatExpress.Game.SharedColorMaterials.ReadColor(body, bodySlot);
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
        public void StationView_SetDepth_KeepsSignScaleUniform()
        {
            var stationPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StationPrefabPath);
            Assert.That(stationPrefab, Is.Not.Null, StationPrefabPath);

            var instance = Object.Instantiate(stationPrefab);
            try
            {
                var station = instance.GetComponent<StationView>();
                Assert.That(station, Is.Not.Null);
                var sign = (GameObject)new SerializedObject(station).FindProperty("sign").objectReferenceValue;
                Assert.That(sign, Is.Not.Null, "Station.sign");

                station.SetDepth(2f);
                var lossy = sign.transform.lossyScale;
                Assert.AreEqual(lossy.x, lossy.y, 1e-3f, "Sign lossyScale X and Y should stay equal after SetDepth.");
                Assert.AreEqual(lossy.y, lossy.z, 1e-3f, "Sign lossyScale Y and Z should stay equal after SetDepth.");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void BoardView_MountainBackDressing_PopulatesBehindUpperTunnelsDeterministically()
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
                var firstPositions = CollectBackDressingPositions(instance.transform.Find("Attempt/Terrain/Dressing"));
                Assert.GreaterOrEqual(firstPositions.Count, 5, "Expected multiple dressing pieces behind the upper tunnels.");

                board.Build(sim);
                var secondPositions = CollectBackDressingPositions(instance.transform.Find("Attempt/Terrain/Dressing"));
                Assert.AreEqual(firstPositions.Count, secondPositions.Count);
                for (var i = 0; i < firstPositions.Count; i++)
                    Assert.LessOrEqual(Vector3.Distance(firstPositions[i], secondPositions[i]), 1e-4f, $"Dressing item {i} moved across rebuild.");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static List<Vector3> CollectBackDressingPositions(Transform dressing)
        {
            Assert.That(dressing, Is.Not.Null, "Attempt/Terrain/Dressing");
            var list = new List<Vector3>();
            for (var i = 0; i < dressing.childCount; i++)
            {
                var pos = dressing.GetChild(i).position;
                if (pos.z > 3.9f)
                    list.Add(pos);
            }
            return list;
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
                Assert.Greater(escapedHitchGap, 0.01f, "Escaped engine keeps a visible breathing gap before the first carriage.");
                if (cars.childCount >= 3)
                {
                    var secondCar = cars.GetChild(2).GetComponent<TrainCarView>();
                    var escapedCarGap = Vector3.Distance(firstCar.RearHitch, secondCar.FrontHitch);
                    Assert.Less(escapedCarGap, escapedHitchGap, "Carriage-to-carriage packs tighter than engine-to-first-carriage.");
                }
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [TestCase(TrainCarPrefabPath)]
        [TestCase(TrainEngineLongPrefabPath)]
        public void Gdd3_3_EngineRunningGearAndGlassKeepOneToneOnEveryCoat(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.That(prefab, Is.Not.Null, prefabPath);
            var board = AssetDatabase.LoadAssetAtPath<GameObject>(BoardPrefabPath).GetComponent<BoardView>();
            var palette = new SerializedObject(board).FindProperty("palette");

            var instance = Object.Instantiate(prefab);
            try
            {
                var car = instance.GetComponent<TrainCarView>();
                var so = new SerializedObject(car);
                var metal = Renderers(so, "engineMetalParts");
                var glass = Renderers(so, "engineGlassParts");
                var bold = Renderers(so, "engineBoldPaint");
                CollectionAssert.AreEquivalent(new[] { "Chassis", "Wheels", "Chimney" }, metal.ConvertAll(r => r.name), prefabPath);
                CollectionAssert.AreEquivalent(new[] { "Windshield" }, glass.ConvertAll(r => r.name), prefabPath);
                CollectionAssert.AreEquivalent(new[] { "Roof", "NoseCap" }, bold.ConvertAll(r => r.name), prefabPath);

                var metalColor = so.FindProperty("engineMetalColor").colorValue;
                var glassColor = so.FindProperty("engineGlassColor").colorValue;
                for (var coat = 0; coat < palette.arraySize; coat++)
                {
                    var color = palette.GetArrayElementAtIndex(coat).colorValue;
                    car.SetCoat(coat, color);
                    foreach (var part in metal)
                        AssertTint(metalColor, part, $"coat {coat} {part.name}");
                    foreach (var part in glass)
                        AssertTint(glassColor, part, $"coat {coat} {part.name}");
                    foreach (var part in bold)
                        AssertTint(TrainCarView.BoldTone(color), part, $"coat {coat} {part.name}");
                }
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void BoardView_EmptyCarriageStaysOpaqueAndTunnelsStillFade()
        {
            var boardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoardPrefabPath);
            Assert.That(boardPrefab, Is.Not.Null, BoardPrefabPath);

            var issues = new List<ValidationIssue>();
            var doc = LevelReader.Read(File.ReadAllText("Assets/CatExpress/Data/Levels/lvl-0017.json"), issues);
            var sim = new Simulation(doc.Def, ReferenceLayout.ComputePaired(doc.Def), treatBoosters: 1);
            var instance = Object.Instantiate(boardPrefab);
            try
            {
                var board = instance.GetComponent<BoardView>();
                board.Build(sim);

                var treated = false;
                for (var i = 0; i < sim.Stations.Count && !treated; i++)
                    treated = sim.UseTreat(i);
                Assert.IsTrue(treated, "Treat pulls cats into an open station.");

                board.Draw(sim);
                var empties = 0;
                foreach (var car in instance.GetComponentsInChildren<TrainCarView>(false))
                {
                    if (!car.ShowsEmpty)
                        continue;

                    empties++;
                    Assert.IsFalse(IsFaded(car), $"{car.name}: an empty carriage on open track is opaque");
                }
                Assert.Greater(empties, 0);

                var faded = false;
                for (var t = 0; t < 900 && !faded; t++)
                {
                    foreach (var train in sim.Trains)
                    {
                        if (train.State == TrainState.Idle)
                            sim.Tap(train.Id);
                    }
                    board.CaptureTick(sim);
                    sim.Tick();
                    board.Draw(sim);
                    foreach (var car in instance.GetComponentsInChildren<TrainCarView>(false))
                        faded |= IsFaded(car);
                }
                Assert.IsTrue(faded, "A car in a tunnel mouth or the cat house still fades.");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void Gdd8_CarriageLidFollowsTheHopTickAndStandsOpenWhenAlreadyEmpty()
        {
            var boardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoardPrefabPath);
            var issues = new List<ValidationIssue>();
            var doc = LevelReader.Read(File.ReadAllText("Assets/CatExpress/Data/Levels/lvl-0017.json"), issues);
            var sim = new Simulation(doc.Def, ReferenceLayout.ComputePaired(doc.Def), treatBoosters: 1);
            var instance = Object.Instantiate(boardPrefab);
            GameObject late = null;
            try
            {
                var board = instance.GetComponent<BoardView>();
                var popCount = 0;
                board.LidPopped += (_, __) => popCount++;
                board.Build(sim);

                var treated = false;
                for (var i = 0; i < sim.Stations.Count && !treated; i++)
                    treated = sim.UseTreat(i);
                Assert.IsTrue(treated, "Treat pulls cats into an open station.");

                board.Draw(sim);
                var emptied = ActiveCarriages(instance, empty: true);
                Assert.Greater(emptied.Count, 0);
                foreach (var car in emptied)
                {
                    Assert.Less(car.LidOpen, 0.01f, $"{car.name}: the cap starts seated on the hop tick");
                    Assert.IsTrue(car.LidVisible, $"{car.name}: cap stays visible on the hop tick");
                }
                foreach (var car in ActiveCarriages(instance, empty: false))
                {
                    Assert.AreEqual(0f, car.LidOpen, $"{car.name}: a cat keeps the cap seated");
                    Assert.IsTrue(car.LidVisible, $"{car.name}: a cat keeps the cap visible");
                }

                for (var t = 0; t < 8; t++)
                {
                    board.CaptureTick(sim);
                    sim.Tick();
                }
                board.Draw(sim);
                Assert.AreEqual(emptied.Count, popCount, "LidPopped fires once per newly emptied carriage.");
                foreach (var car in ActiveCarriages(instance, empty: true))
                {
                    Assert.That(car.LidOpen, Is.GreaterThan(0f).And.LessThan(1f), $"{car.name}: half way through pop");
                    Assert.IsTrue(car.LidVisible, $"{car.name}: cap stays visible while popping");
                }

                for (var t = 0; t < 22; t++)
                {
                    board.CaptureTick(sim);
                    sim.Tick();
                }
                board.Draw(sim);
                Assert.AreEqual(emptied.Count, popCount, "LidPopped does not refire once finished.");
                foreach (var car in ActiveCarriages(instance, empty: true))
                {
                    Assert.AreEqual(1f, car.LidOpen, $"{car.name}: pop finishes");
                    Assert.IsFalse(car.LidVisible, $"{car.name}: cap disappears after popping");
                }

                // A view built after the hops have landed has no record of them.
                late = Object.Instantiate(boardPrefab);
                var lateBoard = late.GetComponent<BoardView>();
                var latePopCount = 0;
                lateBoard.LidPopped += (_, __) => latePopCount++;
                lateBoard.Build(sim);
                var alreadyEmpty = ActiveCarriages(late, empty: true);
                Assert.Greater(alreadyEmpty.Count, 0);
                Assert.AreEqual(0, latePopCount, "Already-empty carriages do not fire LidPopped at load.");
                foreach (var car in alreadyEmpty)
                {
                    Assert.AreEqual(1f, car.LidOpen, $"{car.name}: empty at load is finished");
                    Assert.IsFalse(car.LidVisible, $"{car.name}: empty at load hides the cap");
                }
            }
            finally
            {
                Object.DestroyImmediate(instance);
                if (late != null)
                    Object.DestroyImmediate(late);
            }
        }

        private static List<TrainCarView> ActiveCarriages(GameObject board, bool empty)
        {
            var list = new List<TrainCarView>();
            foreach (var car in board.GetComponentsInChildren<TrainCarView>(false))
            {
                if (car.name.StartsWith("Carriage") && car.ShowsEmpty == empty)
                    list.Add(car);
            }
            return list;
        }

        [Test]
        public void Gdd19_CouplerNormalsPointOutOfTheHoseWithoutARecalculation()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CatExpress/Prefabs/Game/TrainCoupler.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var coupler = instance.GetComponent<TrainCouplerView>();
                coupler.UpdateCurve(new Vector3(0f, 0.3f, 0f), Vector3.forward, new Vector3(0.2f, 0.3f, 0.5f),
                    Vector3.back, 0.05f, 0.04f);
                var mesh = instance.GetComponentInChildren<MeshFilter>().sharedMesh;
                var vertices = mesh.vertices;
                var normals = mesh.normals;
                var radial = new SerializedObject(coupler).FindProperty("radialSegments").intValue;
                var rings = (vertices.Length - 2) / radial;
                for (var ring = 0; ring < rings; ring++)
                {
                    var centre = Vector3.zero;
                    for (var j = 0; j < radial; j++)
                        centre += vertices[ring * radial + j] / radial;
                    for (var j = 0; j < radial; j++)
                    {
                        var index = ring * radial + j;
                        Assert.AreEqual(1f, normals[index].magnitude, 0.001f, $"normal {index}");
                        Assert.Greater(Vector3.Dot(normals[index], (vertices[index] - centre).normalized), 0.5f,
                            $"normal {index} points out");
                    }
                }
                var first = vertices.Length - 2;
                Assert.Less(Vector3.Dot(normals[first], vertices[radial * (rings - 1)] - vertices[0]), 0f, "start cap");
                Assert.Greater(Vector3.Dot(normals[first + 1], vertices[radial * (rings - 1)] - vertices[0]), 0f, "end cap");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void Gdd19_FadingCarsShareOneCloneForEachSourceMaterial()
        {
            var source = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            var first = GameObject.CreatePrimitive(PrimitiveType.Cube).GetComponent<MeshRenderer>();
            var second = GameObject.CreatePrimitive(PrimitiveType.Cube).GetComponent<MeshRenderer>();
            var opacity = new RollingStockOpacity();
            try
            {
                first.sharedMaterial = source;
                second.sharedMaterial = source;
                opacity.Set(first, 0.5f);
                opacity.Set(second, 0.25f);
                var clone = first.sharedMaterial;
                Assert.AreNotSame(source, clone);
                Assert.AreSame(clone, second.sharedMaterial);

                opacity.Set(first, 1f);
                Assert.AreSame(source, first.sharedMaterial);
                Assert.AreSame(clone, second.sharedMaterial, "the other car is still fading");

                opacity.Dispose();
                Assert.AreSame(source, second.sharedMaterial);
                Assert.IsTrue(clone == null, "the shared clone is destroyed");
            }
            finally
            {
                opacity.Dispose();
                Object.DestroyImmediate(first.gameObject);
                Object.DestroyImmediate(second.gameObject);
                Object.DestroyImmediate(source);
            }
        }

        [Test]
        public void BoardView_CraneLiftedTrain_StaysVisibleAndCarriesToUpperLoop()
        {
            var boardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoardPrefabPath);
            Assert.That(boardPrefab, Is.Not.Null, BoardPrefabPath);

            var issues = new List<ValidationIssue>();
            var doc = LevelReader.Read(File.ReadAllText("Assets/CatExpress/Data/Levels/lvl-0017.json"), issues);
            var sim = new Simulation(doc.Def, ReferenceLayout.ComputePaired(doc.Def), craneBoosters: 1);
            var instance = Object.Instantiate(boardPrefab);
            try
            {
                var board = instance.GetComponent<BoardView>();
                board.Build(sim);

                var train = sim.Trains[0];
                var attempt = instance.transform.Find("Attempt");
                var cars = attempt.Find($"Trains/Train{train.Id}/Cars");
                var engineView = cars.GetChild(0).GetComponent<TrainCarView>();
                var startPos = engineView.transform.position;
                var startY = startPos.y;

                Assert.That(sim.ArmCrane(), Is.True);
                Assert.That(sim.Tap(train.Id), Is.EqualTo(TapResult.CraneLifted));
                Assert.That(train.State, Is.EqualTo(TrainState.Loop));

                board.StartCraneCarry(train.Id, sim);
                Assert.IsTrue(board.IsCraneAnimating, "Crane carry animation starts active.");

                var lastCarryPos = Vector3.zero;
                var sawCarry = false;
                for (var step = 0; step < 80 && board.IsCraneAnimating; step++)
                {
                    board.TickCraneCarry(0.05, sim);
                    board.Draw(sim);
                    for (var c = 0; c < cars.childCount; c++)
                        Assert.IsTrue(cars.GetChild(c).gameObject.activeSelf, $"Car {c} vanished at carry step {step}.");
                    if (step < 4)
                        Assert.Less(Vector3.Distance(startPos, engineView.transform.position), 0.05f, "Train waits in yard during the In grab clip.");
                    lastCarryPos = engineView.transform.position;
                    sawCarry = true;
                }

                Assert.IsTrue(sawCarry);
                Assert.IsFalse(board.IsCraneAnimating, "Crane carry finished and cleaned up within 4 s.");

                board.Draw(sim);
                Assert.Greater(engineView.transform.position.y, startY + 0.1f, "Lifted train moved up onto the upper loop plateau.");
                Assert.Less(Vector3.Distance(lastCarryPos, engineView.transform.position), 0.35f, "Landing on loop stays continuous after release.");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static bool IsFaded(TrainCarView car)
        {
            foreach (var renderer in car.GetComponentsInChildren<MeshRenderer>(false))
            {
                // RollingStockOpacity creates transparent fade clones; SharedColorMaterials creates opaque runtime tint clones.
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material != null && !AssetDatabase.Contains(material) && !SharedColorMaterials.IsTintMaterial(material))
                        return true;
                }
            }
            return false;
        }

        private static List<Renderer> Renderers(SerializedObject so, string field)
        {
            var property = so.FindProperty(field);
            Assert.That(property, Is.Not.Null, field);
            var list = new List<Renderer>();
            for (var i = 0; i < property.arraySize; i++)
                list.Add((Renderer)property.GetArrayElementAtIndex(i).objectReferenceValue);
            return list;
        }

        private static void AssertTint(Color expected, Renderer renderer, string message)
        {
            var actual = CatExpress.Game.SharedColorMaterials.ReadColor(renderer, 0);
            Assert.AreEqual(expected.r, actual.r, 1e-3f, message);
            Assert.AreEqual(expected.g, actual.g, 1e-3f, message);
            Assert.AreEqual(expected.b, actual.b, 1e-3f, message);
        }
    }
}
