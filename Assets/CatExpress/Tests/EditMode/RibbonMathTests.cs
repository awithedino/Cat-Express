using System;
using CatExpress.Game;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>The glow strip is a ribbon of constant width along the loop path.</summary>
    public class RibbonMathTests
    {
        private const float Tolerance = 1e-4f;

        private static float TriangleNormalY(RibbonData data, int triangle)
        {
            var a = data.Triangles[3 * triangle];
            var b = data.Triangles[3 * triangle + 1];
            var c = data.Triangles[3 * triangle + 2];
            var bx = data.X[b] - data.X[a];
            var bz = data.Z[b] - data.Z[a];
            var cx = data.X[c] - data.X[a];
            var cz = data.Z[c] - data.Z[a];
            return bz * cx - bx * cz;
        }

        [Test]
        public void StraightOpenRibbon_HasTwoVerticesPerPointAndConstantWidth()
        {
            var data = RibbonMath.Build(new[] { 0f, 0f, 0f }, new[] { 0f, 1f, 3f }, 0.5f, false);
            Assert.AreEqual(6, data.VertexCount);
            Assert.AreEqual(12, data.Triangles.Length, "two segments, two triangles each");
            for (var i = 0; i < 3; i++)
            {
                Assert.AreEqual(-0.5f, data.X[2 * i], Tolerance, "left edge");
                Assert.AreEqual(0.5f, data.X[2 * i + 1], Tolerance, "right edge");
                Assert.AreEqual(data.Z[2 * i], data.Z[2 * i + 1], Tolerance);
                Assert.AreEqual(0f, data.V[2 * i]);
                Assert.AreEqual(1f, data.V[2 * i + 1]);
            }
        }

        [Test]
        public void EveryTriangleFacesUp()
        {
            var data = RibbonMath.Build(new[] { 0f, 4f, 4f, 0f }, new[] { 0f, 0f, 4f, 4f }, 0.5f, true);
            for (var t = 0; t < data.Triangles.Length / 3; t++)
                Assert.Greater(TriangleNormalY(data, t), 0f, $"triangle {t}");
        }

        [Test]
        public void ClosedRibbon_WrapsFromTheLastPointToTheFirst()
        {
            var data = RibbonMath.Build(new[] { 0f, 4f, 4f, 0f }, new[] { 0f, 0f, 4f, 4f }, 0.5f, true);
            Assert.AreEqual(8, data.VertexCount);
            Assert.AreEqual(24, data.Triangles.Length, "four segments, no gap at the seam");
            var lastSegment = new int[6];
            Array.Copy(data.Triangles, 18, lastSegment, 0, 6);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 6, 7 }, new System.Collections.Generic.HashSet<int>(lastSegment),
                "the last segment joins the last pair of vertices back to the first pair");
        }

        [Test]
        public void ARepeatedLastPointIsDroppedWhenClosed_AndDuplicatesAreSkipped()
        {
            var a = RibbonMath.Build(new[] { 0f, 4f, 4f, 0f }, new[] { 0f, 0f, 4f, 4f }, 0.5f, true);
            var b = RibbonMath.Build(new[] { 0f, 0f, 4f, 4f, 0f, 0f }, new[] { 0f, 0f, 0f, 4f, 4f, 0f }, 0.5f, true);
            Assert.AreEqual(a.VertexCount, b.VertexCount);
            CollectionAssert.AreEqual(a.X, b.X);
        }

        [Test]
        public void RightAngleCornersAreMitered_SoTheEdgesStayHalfAWidthFromTheSides()
        {
            var data = RibbonMath.Build(new[] { 0f, 4f, 4f, 0f }, new[] { 0f, 0f, 4f, 4f }, 0.5f, true);
            // Corner (4,0): the outer vertex sits half a width beyond both sides, i.e. 0.5 off each axis.
            var found = false;
            for (var i = 0; i < data.VertexCount; i++)
            {
                if (Math.Abs(data.X[i] - 4.5f) < Tolerance && Math.Abs(data.Z[i] + 0.5f) < Tolerance)
                    found = true;
            }

            Assert.IsTrue(found, "outer miter vertex");
        }

        [Test]
        public void ACircleKeepsItsEdgesAtTheRadiusPlusOrMinusHalfAWidth()
        {
            const int n = 96;
            const float radius = 10f;
            const float half = 0.6f;
            var x = new float[n];
            var z = new float[n];
            for (var i = 0; i < n; i++)
            {
                x[i] = radius * (float)Math.Cos(2 * Math.PI * i / n);
                z[i] = radius * (float)Math.Sin(2 * Math.PI * i / n);
            }

            var data = RibbonMath.Build(x, z, half, true);
            for (var i = 0; i < n; i++)
            {
                var left = Math.Sqrt(data.X[2 * i] * data.X[2 * i] + data.Z[2 * i] * data.Z[2 * i]);
                var right = Math.Sqrt(data.X[2 * i + 1] * data.X[2 * i + 1] + data.Z[2 * i + 1] * data.Z[2 * i + 1]);
                Assert.AreEqual(radius - half, left, 0.02, "counter-clockwise path: the left edge is inside");
                Assert.AreEqual(radius + half, right, 0.02);
            }
        }

        [Test]
        public void ASharpBendIsClampedSoTheRibbonDoesNotSpike()
        {
            var data = RibbonMath.Build(new[] { 0f, 10f, 0.1f }, new[] { 0f, 0f, 0.5f }, 0.5f, false);
            for (var i = 0; i < data.VertexCount; i++)
            {
                var px = i / 2 == 0 ? 0f : i / 2 == 1 ? 10f : 0.1f;
                var pz = i / 2 == 2 ? 0.5f : 0f;
                var distance = Math.Sqrt((data.X[i] - px) * (data.X[i] - px) + (data.Z[i] - pz) * (data.Z[i] - pz));
                Assert.LessOrEqual(distance, 0.5f * RibbonMath.MaxMiter + Tolerance);
            }
        }

        [Test]
        public void BadInputThrows()
        {
            Assert.Throws<ArgumentException>(() => RibbonMath.Build(new[] { 0f }, new[] { 0f }, 0.5f, false));
            Assert.Throws<ArgumentException>(() => RibbonMath.Build(new[] { 0f, 1f }, new[] { 0f }, 0.5f, false));
            Assert.Throws<ArgumentException>(() => RibbonMath.Build(new[] { 0f, 1f }, new[] { 0f, 0f }, 0.5f, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => RibbonMath.Build(new[] { 0f, 1f }, new[] { 0f, 0f }, 0f, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => RibbonMath.Build(new[] { 0f, 1f }, new[] { 0f, 0f }, float.NaN, false));
        }
    }
}
