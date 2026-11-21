using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace CatExpress.EditorTools.Art
{
    /// <summary>Rasterizes train face directions into the existing paint atlas without changing the source meshes.</summary>
    internal static class TrainNormalPaletteBake
    {
        public static void Apply(PaletteBakeSpec spec, Color32[] mask, Color32[] baked, int width, int height)
        {
            var faceGray = new float[baked.Length];
            foreach (var part in spec.PaintedParts)
                Rasterize(part, spec.SideGray, spec.UndersideGray, faceGray, width, height);

            for (var i = 0; i < faceGray.Length; i++)
            {
                if (faceGray[i] == 0)
                    continue;

                var source = mask[i];
                var intensity = Mathf.Max(source.r, Mathf.Max(source.g, source.b));
                var inkEdge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(spec.LineworkCutoff, spec.LineworkCutoff + 36, intensity));
                var detail = Mathf.Lerp(0.94f, 1f, baked[i].r / 255f);
                var value = Mathf.Lerp(Mathf.Max(spec.UndersideGray, faceGray[i] * detail), 1f,
                    Mathf.InverseLerp(spec.SideGray, 1f, faceGray[i]));
                var gray = (byte)Mathf.RoundToInt(Mathf.Clamp01(value * inkEdge) * byte.MaxValue);
                baked[i] = new Color32(gray, gray, gray, source.a);
            }
        }

        public static float GrayForUp(float up, float sideGray, float undersideGray)
        {
            var underside = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.75f, -up));
            var top = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.75f, up));
            return Mathf.Lerp(Mathf.Lerp(sideGray, undersideGray, underside), 1f, top);
        }

        private static void Rasterize(MeshFilter part, float side, float underside, float[] atlas, int width, int height)
        {
            var mesh = part.sharedMesh;
            using var meshes = MeshUtility.AcquireReadOnlyMeshData(mesh);
            var data = meshes[0];
            using var positions = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
            using var normals = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
            using var uvs = new NativeArray<Vector2>(mesh.vertexCount, Allocator.Temp);
            using var indices = new NativeArray<int>((int)mesh.GetIndexCount(0), Allocator.Temp);
            data.GetVertices(positions);
            data.GetNormals(normals);
            data.GetUVs(0, uvs);
            data.GetIndices(indices, 0);
            var rootFromPart = part.transform.root.worldToLocalMatrix * part.transform.localToWorldMatrix;
            var normalToRoot = rootFromPart.inverse.transpose;
            for (var i = 0; i < indices.Length; i += 3)
            {
                var a = indices[i];
                var b = indices[i + 1];
                var c = indices[i + 2];
                var face = Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]);
                if (Vector3.Dot(face, normals[a] + normals[b] + normals[c]) < 0f)
                    face = -face;
                var up = normalToRoot.MultiplyVector(face).normalized.y;
                var gray = GrayForUp(up, side, underside);
                FillTriangle(atlas, width, height, uvs[a], uvs[b], uvs[c], gray);
            }
        }

        private static void FillTriangle(float[] atlas, int width, int height, Vector2 a, Vector2 b, Vector2 c, float gray)
        {
            var area = Cross(b - a, c - a);
            if (Mathf.Abs(area) < 0.00000001f)
                return;

            var min = Vector2.Min(a, Vector2.Min(b, c));
            var max = Vector2.Max(a, Vector2.Max(b, c));
            var minX = Mathf.Max(0, Mathf.FloorToInt(min.x * width));
            var minY = Mathf.Max(0, Mathf.FloorToInt(min.y * height));
            var maxX = Mathf.Min(width - 1, Mathf.CeilToInt(max.x * width));
            var maxY = Mathf.Min(height - 1, Mathf.CeilToInt(max.y * height));
            for (var y = minY; y <= maxY; y++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    var uv = new Vector2((x + 0.5f) / width, (y + 0.5f) / height);
                    var u = Cross(b - a, uv - a) / area;
                    var v = Cross(c - b, uv - b) / area;
                    var w = Cross(a - c, uv - c) / area;
                    if (u >= 0f && v >= 0f && w >= 0f)
                    {
                        var index = y * width + x;
                        atlas[index] = Mathf.Max(atlas[index], gray);
                    }
                }
            }
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
