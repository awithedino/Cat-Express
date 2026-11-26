using System;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Ground height under a point, read from the top surface of a terrain mesh in board space.</summary>
    public sealed class TerrainHeightMap
    {
        private readonly float minX;
        private readonly float minZ;
        private readonly float cell;
        private readonly int countX;
        private readonly int countZ;
        private readonly float[] heights;

        private TerrainHeightMap(float minX, float minZ, float cell, int countX, int countZ)
        {
            this.minX = minX;
            this.minZ = minZ;
            this.cell = cell;
            this.countX = countX;
            this.countZ = countZ;
            heights = new float[countX * countZ];
            Array.Fill(heights, float.NegativeInfinity);
        }

        public static TerrainHeightMap Build(Mesh mesh, float cell)
        {
            if (mesh == null)
                throw new ArgumentNullException(nameof(mesh));
            if (!mesh.isReadable)
                throw new InvalidOperationException($"Mesh '{mesh.name}' needs Read/Write enabled in its import settings.");
            if (cell <= 0f)
                throw new ArgumentOutOfRangeException(nameof(cell));

            var bounds = mesh.bounds;
            var map = new TerrainHeightMap(bounds.min.x, bounds.min.z, cell,
                Mathf.CeilToInt(bounds.size.x / cell) + 1, Mathf.CeilToInt(bounds.size.z / cell) + 1);
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            for (var i = 0; i < triangles.Length; i += 3)
                map.Raster(vertices[triangles[i]], vertices[triangles[i + 1]], vertices[triangles[i + 2]]);

            return map;
        }

        /// <summary>False when the point is off the mesh.</summary>
        public bool TryHeight(float x, float z, out float height)
        {
            var ix = Mathf.RoundToInt((x - minX) / cell);
            var iz = Mathf.RoundToInt((z - minZ) / cell);
            height = 0f;
            if (ix < 0 || iz < 0 || ix >= countX || iz >= countZ)
                return false;

            height = heights[iz * countX + ix];
            return !float.IsNegativeInfinity(height);
        }

        /// <summary>Slope of the ground around a point, in degrees; off-mesh neighbours count as level.</summary>
        public float SlopeDegrees(float x, float z)
        {
            if (!TryHeight(x, z, out var centre))
                return 0f;

            var rise = Mathf.Max(Rise(x + cell, z, centre), Rise(x - cell, z, centre),
                Rise(x, z + cell, centre), Rise(x, z - cell, centre));
            return Mathf.Atan(rise / cell) * Mathf.Rad2Deg;
        }

        private float Rise(float x, float z, float centre) =>
            TryHeight(x, z, out var other) ? Mathf.Abs(other - centre) : 0f;

        private void Raster(Vector3 a, Vector3 b, Vector3 c)
        {
            var fromX = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x, c.x) - minX) / cell));
            var toX = Mathf.Min(countX - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x, c.x) - minX) / cell));
            var fromZ = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.z, b.z, c.z) - minZ) / cell));
            var toZ = Mathf.Min(countZ - 1, Mathf.CeilToInt((Mathf.Max(a.z, b.z, c.z) - minZ) / cell));
            var area = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z);
            if (Mathf.Abs(area) < 1e-9f)
                return;

            const float edge = -1e-4f;
            for (var iz = fromZ; iz <= toZ; iz++)
            {
                for (var ix = fromX; ix <= toX; ix++)
                {
                    var px = minX + ix * cell;
                    var pz = minZ + iz * cell;
                    var wb = ((px - a.x) * (c.z - a.z) - (c.x - a.x) * (pz - a.z)) / area;
                    var wc = ((b.x - a.x) * (pz - a.z) - (px - a.x) * (b.z - a.z)) / area;
                    var wa = 1f - wb - wc;
                    if (wa < edge || wb < edge || wc < edge)
                        continue;

                    var height = wa * a.y + wb * b.y + wc * c.y;
                    var index = iz * countX + ix;
                    if (height > heights[index])
                        heights[index] = height;
                }
            }
        }
    }
}
