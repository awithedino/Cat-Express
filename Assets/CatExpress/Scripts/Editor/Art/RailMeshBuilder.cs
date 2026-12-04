using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CatExpress.EditorTools.Art
{
    /// <summary>Builds smooth, z-fighting-free rail and sleeper meshes for the yard and station loop tiles.</summary>
    public static class RailMeshBuilder
    {
        private const string MeshFolder = "Assets/CatExpress/Art/Models/Rails";
        private const string MaterialFolder = "Assets/CatExpress/Art/Materials/Toon/Models";
        private const string TemplateMaterialPath = MaterialFolder + "/RailStraight Baked.mat";
        private const string SteelMaterialPath = MaterialFolder + "/RailSteel Smooth.mat";
        private const string SleeperMaterialPath = MaterialFolder + "/RailSleeper Smooth.mat";

        private const string StraightPrefabPath = "Assets/CatExpress/Prefabs/Game/YardRailStraight.prefab";
        private const string CornerPrefabPath = "Assets/CatExpress/Prefabs/Game/YardRailCorner.prefab";
        private const string JunctionLeftPrefabPath = "Assets/CatExpress/Prefabs/Game/JunctionLeft.prefab";
        private const string JunctionRightPrefabPath = "Assets/CatExpress/Prefabs/Game/JunctionRight.prefab";

        private const int CurveSegments = 24;
        private const float GaugeHalf = 0.175f;
        private const float RailHalfWidth = 0.055f;
        private const float RailBottomY = 0.047f;
        private const float RailTopY = 0.085f;
        private const float TileOverlap = 0.003f;

        private const float SleeperHalfSpan = 0.324f;
        private const float SleeperHalfDepth = 0.0575f;
        private const float SleeperBottomY = 0.005f;
        private const float SleeperTopY = 0.038f;

        [MenuItem("CatExpress/Art/Rebuild Smooth Rail Meshes")]
        public static void RebuildAll()
        {
            EnsureFolder("Assets/CatExpress/Art/Models", "Rails");
            var steelMat = EnsureSolidMaterial(SteelMaterialPath, new Color32(210, 215, 220, 255));
            var sleeperMat = EnsureSolidMaterial(SleeperMaterialPath, new Color32(157, 115, 77, 255));

            var straight = SaveMesh("SmoothRailStraight", BuildStraightMesh());
            var corner = SaveMesh("SmoothRailCorner", BuildCornerMesh());
            var junctionLeft = SaveMesh("SmoothRailJunctionLeft", BuildJunctionMesh(leftCurve: true));
            var junctionRight = SaveMesh("SmoothRailJunctionRight", BuildJunctionMesh(leftCurve: false));

            ApplyToPrefab(StraightPrefabPath, straight, steelMat, sleeperMat);
            ApplyToPrefab(CornerPrefabPath, corner, steelMat, sleeperMat);
            ApplyToPrefab(JunctionLeftPrefabPath, junctionLeft, steelMat, sleeperMat);
            ApplyToPrefab(JunctionRightPrefabPath, junctionRight, steelMat, sleeperMat);

            AssetDatabase.SaveAssetIfDirty(steelMat);
            AssetDatabase.SaveAssetIfDirty(sleeperMat);
            AssetDatabase.SaveAssetIfDirty(straight);
            AssetDatabase.SaveAssetIfDirty(corner);
            AssetDatabase.SaveAssetIfDirty(junctionLeft);
            AssetDatabase.SaveAssetIfDirty(junctionRight);
            AssetDatabase.Refresh();
            Debug.Log("Rebuilt smooth rail meshes and updated YardRail/Junction prefabs.");
        }

        private static Mesh BuildStraightMesh()
        {
            var b = new MeshBuilder();
            var spine = new List<Vector2>
            {
                new Vector2(0f, -0.5f - TileOverlap),
                new Vector2(0f, 0.5f + TileOverlap)
            };
            AddTwinRails(b, spine, RailBottomY, RailTopY);
            AddSleeper(b, new Vector2(0f, -0.25f), new Vector2(0f, 1f));
            AddSleeper(b, new Vector2(0f, 0.25f), new Vector2(0f, 1f));
            return b.ToMesh("SmoothRailStraight");
        }

        private static Mesh BuildCornerMesh()
        {
            var b = new MeshBuilder();
            var center = new Vector2(0.5f, -0.5f);
            var spine = new List<Vector2>(CurveSegments + 3);
            spine.Add(new Vector2(0f, -0.5f - TileOverlap));
            for (var i = 0; i <= CurveSegments; i++)
            {
                var angle = (Mathf.PI * 0.5f) * i / CurveSegments;
                spine.Add(center + new Vector2(-0.5f * Mathf.Cos(angle), 0.5f * Mathf.Sin(angle)));
            }
            spine.Add(new Vector2(0.5f + TileOverlap, 0f));

            AddTwinRails(b, spine, RailBottomY, RailTopY);

            foreach (var deg in new[] { 20f, 45f, 70f })
            {
                var rad = deg * Mathf.Deg2Rad;
                var pos = center + new Vector2(-0.5f * Mathf.Cos(rad), 0.5f * Mathf.Sin(rad));
                var tangent = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)).normalized;
                AddSleeper(b, pos, tangent);
            }

            return b.ToMesh("SmoothRailCorner");
        }

        private static Mesh BuildJunctionMesh(bool leftCurve)
        {
            var b = new MeshBuilder();
            var straight = new List<Vector2>
            {
                new Vector2(-0.5f - TileOverlap, 0f),
                new Vector2(0.5f + TileOverlap, 0f)
            };
            // Slight 0.0002 Y separation prevents coplanar z-fighting where branch rails merge with the straight rails.
            AddTwinRails(b, straight, RailBottomY, RailTopY + 0.0002f);

            var sign = leftCurve ? -1f : 1f;
            var center = new Vector2(sign * 0.5f, -0.5f);
            var branch = new List<Vector2>(CurveSegments + 3);
            branch.Add(new Vector2(0f, -0.5f - TileOverlap));
            for (var i = 0; i <= CurveSegments; i++)
            {
                var angle = (Mathf.PI * 0.5f) * i / CurveSegments;
                branch.Add(center + new Vector2(-sign * 0.5f * Mathf.Cos(angle), 0.5f * Mathf.Sin(angle)));
            }
            branch.Add(new Vector2(sign * (0.5f + TileOverlap), 0f));

            AddTwinRails(b, branch, RailBottomY, RailTopY);

            AddSleeper(b, new Vector2(-0.25f, 0f), new Vector2(1f, 0f));
            AddSleeper(b, new Vector2(0.25f, 0f), new Vector2(1f, 0f));
            return b.ToMesh("SmoothRailJunction" + (leftCurve ? "Left" : "Right"));
        }

        private static void AddTwinRails(MeshBuilder b, IReadOnlyList<Vector2> spine, float bottomY, float topY)
        {
            var leftCenters = new List<Vector2>(spine.Count);
            var rightCenters = new List<Vector2>(spine.Count);
            var normals = ComputeMiterNormals(spine);

            for (var i = 0; i < spine.Count; i++)
            {
                var n = normals[i];
                leftCenters.Add(spine[i] - n * GaugeHalf);
                rightCenters.Add(spine[i] + n * GaugeHalf);
            }

            AddRailStrip(b, leftCenters, bottomY, topY);
            AddRailStrip(b, rightCenters, bottomY, topY);
        }

        private static void AddRailStrip(MeshBuilder b, IReadOnlyList<Vector2> path, float bottomY, float topY)
        {
            var normals = ComputeMiterNormals(path);
            var leftPts = new Vector2[path.Count];
            var rightPts = new Vector2[path.Count];
            for (var i = 0; i < path.Count; i++)
            {
                var n = normals[i];
                leftPts[i] = path[i] - n * RailHalfWidth;
                rightPts[i] = path[i] + n * RailHalfWidth;
            }

            for (var i = 0; i < path.Count - 1; i++)
            {
                var l0 = leftPts[i];
                var r0 = rightPts[i];
                var l1 = leftPts[i + 1];
                var r1 = rightPts[i + 1];

                b.AddQuad(0,
                    new Vector3(l0.x, topY, l0.y),
                    new Vector3(l1.x, topY, l1.y),
                    new Vector3(r1.x, topY, r1.y),
                    new Vector3(r0.x, topY, r0.y),
                    Vector3.up);

                b.AddQuad(0,
                    new Vector3(r0.x, bottomY, r0.y),
                    new Vector3(r1.x, bottomY, r1.y),
                    new Vector3(l1.x, bottomY, l1.y),
                    new Vector3(l0.x, bottomY, l0.y),
                    Vector3.down);

                var seg = (path[i + 1] - path[i]).normalized;
                var segRight = new Vector3(seg.y, 0f, -seg.x);
                b.AddQuad(0,
                    new Vector3(r0.x, bottomY, r0.y),
                    new Vector3(r0.x, topY, r0.y),
                    new Vector3(r1.x, topY, r1.y),
                    new Vector3(r1.x, bottomY, r1.y),
                    segRight);

                b.AddQuad(0,
                    new Vector3(l1.x, bottomY, l1.y),
                    new Vector3(l1.x, topY, l1.y),
                    new Vector3(l0.x, topY, l0.y),
                    new Vector3(l0.x, bottomY, l0.y),
                    -segRight);
            }

            var startTangent = (path[1] - path[0]).normalized;
            b.AddQuad(0,
                new Vector3(leftPts[0].x, bottomY, leftPts[0].y),
                new Vector3(leftPts[0].x, topY, leftPts[0].y),
                new Vector3(rightPts[0].x, topY, rightPts[0].y),
                new Vector3(rightPts[0].x, bottomY, rightPts[0].y),
                new Vector3(-startTangent.x, 0f, -startTangent.y));

            var last = path.Count - 1;
            var endTangent = (path[last] - path[last - 1]).normalized;
            b.AddQuad(0,
                new Vector3(rightPts[last].x, bottomY, rightPts[last].y),
                new Vector3(rightPts[last].x, topY, rightPts[last].y),
                new Vector3(leftPts[last].x, topY, leftPts[last].y),
                new Vector3(leftPts[last].x, bottomY, leftPts[last].y),
                new Vector3(endTangent.x, 0f, endTangent.y));
        }

        private static void AddSleeper(MeshBuilder b, Vector2 center, Vector2 tangent)
        {
            var t = tangent.normalized;
            var r = new Vector2(t.y, -t.x);

            var bl = center - r * SleeperHalfSpan - t * SleeperHalfDepth;
            var br = center + r * SleeperHalfSpan - t * SleeperHalfDepth;
            var fl = center - r * SleeperHalfSpan + t * SleeperHalfDepth;
            var fr = center + r * SleeperHalfSpan + t * SleeperHalfDepth;

            b.AddQuad(1,
                new Vector3(bl.x, SleeperTopY, bl.y),
                new Vector3(fl.x, SleeperTopY, fl.y),
                new Vector3(fr.x, SleeperTopY, fr.y),
                new Vector3(br.x, SleeperTopY, br.y),
                Vector3.up);

            b.AddQuad(1,
                new Vector3(br.x, SleeperBottomY, br.y),
                new Vector3(fr.x, SleeperBottomY, fr.y),
                new Vector3(fl.x, SleeperBottomY, fl.y),
                new Vector3(bl.x, SleeperBottomY, bl.y),
                Vector3.down);

            b.AddQuad(1,
                new Vector3(br.x, SleeperBottomY, br.y),
                new Vector3(br.x, SleeperTopY, br.y),
                new Vector3(fr.x, SleeperTopY, fr.y),
                new Vector3(fr.x, SleeperBottomY, fr.y),
                new Vector3(r.x, 0f, r.y));

            b.AddQuad(1,
                new Vector3(fl.x, SleeperBottomY, fl.y),
                new Vector3(fl.x, SleeperTopY, fl.y),
                new Vector3(bl.x, SleeperTopY, bl.y),
                new Vector3(bl.x, SleeperBottomY, bl.y),
                new Vector3(-r.x, 0f, -r.y));

            b.AddQuad(1,
                new Vector3(bl.x, SleeperBottomY, bl.y),
                new Vector3(bl.x, SleeperTopY, bl.y),
                new Vector3(br.x, SleeperTopY, br.y),
                new Vector3(br.x, SleeperBottomY, br.y),
                new Vector3(-t.x, 0f, -t.y));

            b.AddQuad(1,
                new Vector3(fr.x, SleeperBottomY, fr.y),
                new Vector3(fr.x, SleeperTopY, fr.y),
                new Vector3(fl.x, SleeperTopY, fl.y),
                new Vector3(fl.x, SleeperBottomY, fl.y),
                new Vector3(t.x, 0f, t.y));
        }

        private static Vector2[] ComputeMiterNormals(IReadOnlyList<Vector2> pts)
        {
            var normals = new Vector2[pts.Count];
            for (var i = 0; i < pts.Count; i++)
            {
                Vector2 tangent;
                if (i == 0)
                    tangent = (pts[1] - pts[0]).normalized;
                else if (i == pts.Count - 1)
                    tangent = (pts[i] - pts[i - 1]).normalized;
                else
                {
                    var t0 = (pts[i] - pts[i - 1]).normalized;
                    var t1 = (pts[i + 1] - pts[i]).normalized;
                    tangent = (t0 + t1).normalized;
                    if (tangent.sqrMagnitude < 1e-6f)
                        tangent = t0;
                }

                var n = new Vector2(tangent.y, -tangent.x);
                if (i > 0 && i < pts.Count - 1)
                {
                    var seg = (pts[i] - pts[i - 1]).normalized;
                    var segN = new Vector2(seg.y, -seg.x);
                    var dot = Mathf.Max(0.4f, Vector2.Dot(n, segN));
                    n /= dot;
                }

                normals[i] = n;
            }
            return normals;
        }

        private static Material EnsureSolidMaterial(string path, Color color)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var template = AssetDatabase.LoadAssetAtPath<Material>(TemplateMaterialPath);
                if (template == null)
                    throw new InvalidOperationException("Missing template material: " + TemplateMaterialPath);

                mat = new Material(template);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetTexture("_BaseMap", null);
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Mesh SaveMesh(string name, Mesh mesh)
        {
            var path = MeshFolder + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void ApplyToPrefab(string prefabPath, Mesh mesh, Material steelMat, Material sleeperMat)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var toRemove = new List<GameObject>();
                for (var i = 0; i < root.transform.childCount; i++)
                {
                    var child = root.transform.GetChild(i).gameObject;
                    if (child.name != "SmoothTrack")
                        toRemove.Add(child);
                }

                foreach (var child in toRemove)
                    UnityEngine.Object.DestroyImmediate(child);

                var trackTransform = root.transform.Find("SmoothTrack");
                GameObject trackObj;
                if (trackTransform == null)
                {
                    trackObj = new GameObject("SmoothTrack");
                    trackObj.transform.SetParent(root.transform, false);
                }
                else
                {
                    trackObj = trackTransform.gameObject;
                    trackObj.transform.localPosition = Vector3.zero;
                    trackObj.transform.localRotation = Quaternion.identity;
                    trackObj.transform.localScale = Vector3.one;
                }

                var filter = trackObj.GetComponent<MeshFilter>();
                if (filter == null)
                    filter = trackObj.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;

                var renderer = trackObj.GetComponent<MeshRenderer>();
                if (renderer == null)
                    renderer = trackObj.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = new[] { steelMat, sleeperMat };
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = true;

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void EnsureFolder(string parent, string name)
        {
            var full = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, name);
        }

        private sealed class MeshBuilder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int>[] submeshes = { new List<int>(), new List<int>() };

            public void AddQuad(int submesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
            {
                var start = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                vertices.Add(d);

                normals.Add(normal);
                normals.Add(normal);
                normals.Add(normal);
                normals.Add(normal);

                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(0f, 1f));
                uvs.Add(new Vector2(1f, 1f));
                uvs.Add(new Vector2(1f, 0f));

                var tris = submeshes[submesh];
                tris.Add(start);
                tris.Add(start + 1);
                tris.Add(start + 2);
                tris.Add(start);
                tris.Add(start + 2);
                tris.Add(start + 3);
            }

            public Mesh ToMesh(string meshName)
            {
                var mesh = new Mesh { name = meshName };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.subMeshCount = submeshes.Length;
                for (var i = 0; i < submeshes.Length; i++)
                    mesh.SetTriangles(submeshes[i], i);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
