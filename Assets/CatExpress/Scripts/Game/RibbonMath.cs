using System;
using System.Collections.Generic;

namespace CatExpress.Game
{
    /// <summary>Vertices and triangles of a flat ribbon lying in the XZ plane. V runs 0 on the left edge to 1 on the right edge.</summary>
    public sealed class RibbonData
    {
        public float[] X;
        public float[] Z;
        public float[] V;
        public int[] Triangles;

        public int VertexCount => X.Length;
    }

    /// <summary>Builds a ribbon of constant width along a polyline. Pure arithmetic, no engine types.</summary>
    public static class RibbonMath
    {
        // Corners are mitered; a very sharp bend is clamped so the ribbon never spikes.
        public const float MaxMiter = 2f;
        private const float MinSegment = 1e-6f;

        /// <param name="closed">Whether the last point joins the first. A repeated last point is dropped.</param>
        public static RibbonData Build(IReadOnlyList<float> x, IReadOnlyList<float> z, float halfWidth, bool closed)
        {
            if (x == null || z == null || x.Count != z.Count)
                throw new ArgumentException("x and z need the same number of points.");
            if (!(halfWidth > 0f) || float.IsInfinity(halfWidth))
                throw new ArgumentOutOfRangeException(nameof(halfWidth), halfWidth, "The half width must be positive and finite.");

            var px = new List<float>();
            var pz = new List<float>();
            for (var i = 0; i < x.Count; i++)
            {
                if (px.Count > 0 && Distance(px[px.Count - 1], pz[pz.Count - 1], x[i], z[i]) <= MinSegment)
                    continue;

                px.Add(x[i]);
                pz.Add(z[i]);
            }

            if (closed && px.Count > 1 && Distance(px[0], pz[0], px[px.Count - 1], pz[pz.Count - 1]) <= MinSegment)
            {
                px.RemoveAt(px.Count - 1);
                pz.RemoveAt(pz.Count - 1);
            }

            var n = px.Count;
            if (n < (closed ? 3 : 2))
                throw new ArgumentException(closed ? "A closed ribbon needs at least 3 distinct points." : "A ribbon needs at least 2 distinct points.");

            // Unit direction of the segment leaving each point (closed: wraps; open: the last point reuses the previous one).
            var dx = new float[n];
            var dz = new float[n];
            var segments = closed ? n : n - 1;
            for (var i = 0; i < segments; i++)
            {
                var j = (i + 1) % n;
                var length = Distance(px[i], pz[i], px[j], pz[j]);
                dx[i] = (px[j] - px[i]) / length;
                dz[i] = (pz[j] - pz[i]) / length;
            }

            if (!closed)
            {
                dx[n - 1] = dx[n - 2];
                dz[n - 1] = dz[n - 2];
            }

            var data = new RibbonData { X = new float[2 * n], Z = new float[2 * n], V = new float[2 * n], Triangles = new int[6 * segments] };
            for (var i = 0; i < n; i++)
            {
                var previous = i == 0 ? (closed ? n - 1 : 0) : i - 1;
                // Left normal of the incoming and the outgoing segment is (-dz, dx); the offset is their bisector.
                var nx = -(dz[previous] + dz[i]);
                var nz = dx[previous] + dx[i];
                var nl = (float)Math.Sqrt(nx * nx + nz * nz);
                if (nl <= MinSegment)
                {
                    nx = -dz[i];
                    nz = dx[i];
                    nl = 1f;
                }

                nx /= nl;
                nz /= nl;
                var along = Math.Max(nx * -dz[i] + nz * dx[i], 1f / MaxMiter);
                var offset = halfWidth / along;
                data.X[2 * i] = px[i] + nx * offset;
                data.Z[2 * i] = pz[i] + nz * offset;
                data.V[2 * i] = 0f;
                data.X[2 * i + 1] = px[i] - nx * offset;
                data.Z[2 * i + 1] = pz[i] - nz * offset;
                data.V[2 * i + 1] = 1f;
            }

            for (var i = 0; i < segments; i++)
            {
                var left = 2 * i;
                var right = 2 * i + 1;
                var nextLeft = 2 * ((i + 1) % n);
                var nextRight = nextLeft + 1;
                var t = 6 * i;
                data.Triangles[t] = left;
                data.Triangles[t + 1] = nextLeft;
                data.Triangles[t + 2] = right;
                data.Triangles[t + 3] = right;
                data.Triangles[t + 4] = nextLeft;
                data.Triangles[t + 5] = nextRight;
            }

            return data;
        }

        private static float Distance(float ax, float az, float bx, float bz)
        {
            var dx = bx - ax;
            var dz = bz - az;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }
    }
}
