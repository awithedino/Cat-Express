using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.Game
{
    /// <summary>Tessellates the cat C and rail X in the fitted glyph boxes.</summary>
    internal static class LogoShapes
    {
        private const int ArcSegments = 40;
        private const int CornerSegments = 3;
        private const float CornerRounding = 0.24f;
        private const float OuterSleeperPosition = 0.72f;
        internal const float MaxSleeperSpan = 0.8f;

        internal static void CatC(MeshWriter mesh, Rect box, float stroke, float halfOpening, float earSize,
            float earRise, float earAngle, float flick, float expansion, Color32 tint)
        {
            var gap = halfOpening * Mathf.Deg2Rad;
            var radii = new Vector2(box.width / (1f + Mathf.Cos(gap)), box.height * 0.5f);
            var center = new Vector2(box.xMin + radii.x, box.center.y);
            var shortRadius = Mathf.Min(radii.x, radii.y);
            var weight = Mathf.Min(box.height * stroke, shortRadius * 0.8f);
            var endExpansion = Mathf.Min(gap * 0.5f, Mathf.Atan2(expansion, shortRadius));
            RingArc(mesh, center, radii, weight, gap - endExpansion, expansion, tint);

            Ear(mesh, box, center, radii, weight, -earAngle, earSize, earRise, flick, expansion, tint);
            var rightAngle = Mathf.Min(earAngle, 90f - halfOpening - 8f);
            Ear(mesh, box, center, radii, weight, rightAngle, earSize, earRise, flick, expansion, tint);
        }

        internal static void RailX(MeshWriter mesh, Rect box, float stroke, float tilt, int sleeperCount,
            float sleeperSpan, float sleeperThickness, float outlineWidth, Color32 outlineColor, Color32 fillColor)
        {
            var radians = tilt * Mathf.Deg2Rad;
            var horizontal = Mathf.Cos(radians);
            var vertical = Mathf.Sin(radians);
            var weight = Mathf.Min(box.height * stroke, Mathf.Min(box.width, box.height) * 0.44f);
            var halfWeight = weight * 0.5f;
            var halfRun = Mathf.Min((box.width * 0.5f - vertical * halfWeight) / horizontal,
                (box.height * 0.5f - horizontal * halfWeight) / vertical);

            var rising = new Vector2(horizontal, vertical);
            var falling = new Vector2(horizontal, -vertical);
            if (outlineWidth > 0f)
            {
                Bar(mesh, box.center, rising, halfRun + outlineWidth, halfWeight + outlineWidth, outlineColor);
                Bar(mesh, box.center, falling, halfRun + outlineWidth, halfWeight + outlineWidth, outlineColor);
            }

            Bar(mesh, box.center, rising, halfRun, halfWeight, fillColor);
            Bar(mesh, box.center, falling, halfRun, halfWeight, fillColor);
            if (sleeperCount <= 0)
                return;

            var halfSpan = halfWeight * Mathf.Clamp(sleeperSpan, 0f, MaxSleeperSpan);
            var halfThickness = halfWeight * sleeperThickness;
            // Project the sleeper onto the other rail's normal to leave the crossing clear.
            var crossingClearance = (halfWeight + halfSpan * Mathf.Abs(Vector2.Dot(rising, falling)))
                / (2f * horizontal * vertical) + halfThickness;
            var innerOffset = Mathf.Max(halfRun * 0.28f, crossingClearance);
            var pairs = (sleeperCount + 1) / 2;
            var minimumSpacing = halfThickness * 2.5f;
            var outerOffset = Mathf.Max(halfRun * OuterSleeperPosition, innerOffset + minimumSpacing * (pairs - 1));
            outerOffset = Mathf.Min(outerOffset, halfRun - halfThickness * 1.5f);
            var spacing = Mathf.Max((outerOffset - innerOffset) / pairs, minimumSpacing);

            Sleepers(mesh, box.center, rising, innerOffset, outerOffset, spacing, sleeperCount, halfSpan, halfThickness, outlineColor);
            Sleepers(mesh, box.center, falling, innerOffset, outerOffset, spacing, sleeperCount, halfSpan, halfThickness, outlineColor);
        }

        private static void RingArc(MeshWriter mesh, Vector2 center, Vector2 radii, float weight, float gap,
            float expansion, Color32 tint)
        {
            var outer = radii + Vector2.one * expansion;
            var inner = Vector2.Max(radii - Vector2.one * (weight + expansion), Vector2.zero);
            var first = mesh.Count;
            for (var segment = 0; segment <= ArcSegments; segment++)
            {
                var angle = Mathf.Lerp(gap, 2f * Mathf.PI - gap, segment / (float)ArcSegments);
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var index = mesh.Count;
                mesh.Add(center + Vector2.Scale(direction, outer), tint);
                mesh.Add(center + Vector2.Scale(direction, inner), tint);
                if (index > first)
                    mesh.Quad(index - 2, index - 1, index + 1, index);
            }
        }

        private static void Ear(MeshWriter mesh, Rect box, Vector2 center, Vector2 radii, float weight,
            float angle, float size, float rise, float flick, float expansion, Color32 tint)
        {
            var radians = angle * Mathf.Deg2Rad;
            var anchor = center + new Vector2(radii.x * Mathf.Sin(radians), radii.y * Mathf.Cos(radians) - weight * 0.55f);
            var width = box.height * size;
            var baseOffset = new Vector2(width * 0.5f, 0f);
            var tip = new Vector2(anchor.x + Mathf.Sign(angle) * width * 0.18f, box.yMax + box.height * (rise - flick));
            RoundedTriangle(mesh, anchor - baseOffset, tip, anchor + baseOffset, expansion, tint);
        }

        private static void RoundedTriangle(MeshWriter mesh, Vector2 a, Vector2 b, Vector2 c, float expansion, Color32 tint)
        {
            var center = (a + b + c) / 3f;
            a += (a - center).normalized * expansion;
            b += (b - center).normalized * expansion;
            c += (c - center).normalized * expansion;
            var hub = mesh.Count;
            mesh.Add(center, tint);
            RoundedCorner(mesh, c, a, b, tint);
            RoundedCorner(mesh, a, b, c, tint);
            RoundedCorner(mesh, b, c, a, tint);
            for (var index = hub + 1; index < mesh.Count - 1; index++)
                mesh.Triangle(hub, index, index + 1);
            mesh.Triangle(hub, mesh.Count - 1, hub + 1);
        }

        private static void RoundedCorner(MeshWriter mesh, Vector2 previous, Vector2 corner, Vector2 next, Color32 tint)
        {
            var entrance = Vector2.Lerp(corner, previous, CornerRounding);
            var exit = Vector2.Lerp(corner, next, CornerRounding);
            for (var segment = 0; segment <= CornerSegments; segment++)
            {
                var t = segment / (float)CornerSegments;
                mesh.Add(Vector2.Lerp(Vector2.Lerp(entrance, corner, t), Vector2.Lerp(corner, exit, t), t), tint);
            }
        }

        private static void Sleepers(MeshWriter mesh, Vector2 center, Vector2 direction, float innerOffset,
            float outerOffset, float spacing, int count, float halfSpan, float halfThickness, Color32 tint)
        {
            var cross = new Vector2(-direction.y, direction.x);
            for (var index = 0; index < count; index++)
            {
                var offset = outerOffset - (index / 2) * spacing;
                if (offset < innerOffset)
                    break;
                offset *= index % 2 == 0 ? 1f : -1f;
                Bar(mesh, center + direction * offset, cross, halfSpan, halfThickness, tint);
            }
        }

        private static void Bar(MeshWriter mesh, Vector2 center, Vector2 direction, float halfLength, float halfWidth, Color32 tint)
        {
            var along = direction * halfLength;
            var across = new Vector2(-direction.y, direction.x) * halfWidth;
            var index = mesh.Count;
            mesh.Add(center - along + across, tint);
            mesh.Add(center + along + across, tint);
            mesh.Add(center + along - across, tint);
            mesh.Add(center - along - across, tint);
            mesh.Quad(index, index + 1, index + 2, index + 3);
        }

        internal readonly struct MeshWriter
        {
            private readonly VertexHelper vertices;
            private readonly Matrix4x4 toLocal;

            internal MeshWriter(VertexHelper vertices, Matrix4x4 toLocal)
            {
                this.vertices = vertices;
                this.toLocal = toLocal;
            }

            internal int Count => vertices.currentVertCount;

            internal void Add(Vector2 point, Color32 tint) => vertices.AddVert(toLocal.MultiplyPoint3x4(point), tint, Vector2.zero);

            internal void Triangle(int a, int b, int c) => vertices.AddTriangle(a, b, c);

            internal void Quad(int a, int b, int c, int d)
            {
                Triangle(a, b, c);
                Triangle(a, c, d);
            }
        }
    }
}
