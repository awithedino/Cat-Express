using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Builds the bed ribbon under the rails: even samples and edges that wander in and out.</summary>
    public static class BallastMesh
    {
        /// <param name="points">Path in board space; the Y of the first point is the bed height.</param>
        /// <param name="halfWidth">Half width in world units.</param>
        /// <param name="jitter">Edge wander as a share of the half width.</param>
        public static Mesh Build(IReadOnlyList<Vector3> points, bool closed, float halfWidth, float jitter,
            float wavelength, float spacing, int seed, string label)
        {
            var path = Resample(points, closed, spacing);
            var count = path.Count;
            var vertices = new Vector3[count * 2];
            var distance = 0f;
            for (var i = 0; i < count; i++)
            {
                var previous = path[closed ? (i + count - 1) % count : Math.Max(i - 1, 0)];
                var next = path[closed ? (i + 1) % count : Math.Min(i + 1, count - 1)];
                var tangent = next - previous;
                tangent.y = 0f;
                tangent = tangent.sqrMagnitude > 1e-8f ? tangent.normalized : Vector3.forward;
                var normal = new Vector3(-tangent.z, 0f, tangent.x);
                if (i > 0)
                    distance += (path[i] - path[i - 1]).magnitude;

                var left = halfWidth * (1f + jitter * (Noise(distance / wavelength, seed) * 2f - 1f));
                var right = halfWidth * (1f + jitter * (Noise(distance / wavelength, seed + 101) * 2f - 1f));
                vertices[i * 2] = path[i] + normal * left;
                vertices[i * 2 + 1] = path[i] - normal * right;
            }

            var segments = closed ? count : count - 1;
            var triangles = new int[segments * 6];
            for (var i = 0; i < segments; i++)
            {
                var a = i * 2;
                var b = ((i + 1) % count) * 2;
                var t = i * 6;
                triangles[t] = a; triangles[t + 1] = b; triangles[t + 2] = a + 1;
                triangles[t + 3] = a + 1; triangles[t + 4] = b; triangles[t + 5] = b + 1;
            }

            var normals = new Vector3[vertices.Length];
            for (var i = 0; i < normals.Length; i++)
                normals[i] = Vector3.up;

            var mesh = new Mesh { name = label, vertices = vertices, normals = normals, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static List<Vector3> Resample(IReadOnlyList<Vector3> points, bool closed, float spacing)
        {
            var length = 0f;
            var segments = closed ? points.Count : points.Count - 1;
            for (var i = 0; i < segments; i++)
                length += (points[(i + 1) % points.Count] - points[i]).magnitude;

            var count = Mathf.Max(closed ? 8 : 2, Mathf.CeilToInt(length / spacing));
            var result = new List<Vector3>(count);
            var step = length / (closed ? count : count - 1);
            var segment = 0;
            var travelled = 0f;
            for (var n = 0; n < count; n++)
            {
                var target = n * step;
                while (segment < segments - 1)
                {
                    var segmentLength = (points[(segment + 1) % points.Count] - points[segment]).magnitude;
                    if (travelled + segmentLength >= target)
                        break;

                    travelled += segmentLength;
                    segment++;
                }

                var from = points[segment];
                var to = points[(segment + 1) % points.Count];
                var run = (to - from).magnitude;
                var t = run > 1e-6f ? Mathf.Clamp01((target - travelled) / run) : 0f;
                result.Add(Vector3.Lerp(from, to, t));
            }

            return result;
        }

        private static float Noise(float t, int seed)
        {
            var cell = Mathf.FloorToInt(t);
            var f = t - cell;
            f = f * f * (3f - 2f * f);
            return Mathf.Lerp(Hash(cell, seed), Hash(cell + 1, seed), f);
        }

        private static float Hash(int i, int seed)
        {
            unchecked
            {
                var n = i * 374761393 + seed * 668265263;
                n = (n ^ (n >> 13)) * 1274126177;
                return ((n ^ (n >> 16)) & 0xFFFF) / 65535f;
            }
        }
    }
}
