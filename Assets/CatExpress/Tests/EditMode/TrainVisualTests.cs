using System.Collections.Generic;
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
    }
}
