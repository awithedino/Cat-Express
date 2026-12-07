using System;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>
    /// Procedural curved ribbed coupler tube connecting consecutive cars with a watertight toon outline,
    /// grey-ladder shading, tunnel fade support, and booster/tutorial stencil highlighting.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrainCouplerView : MonoBehaviour
    {
        [SerializeField, Tooltip("MeshFilter for the solid curved hose body.")]
        private MeshFilter bodyFilter;
        [SerializeField, Tooltip("Renderer for the solid curved hose body.")]
        private MeshRenderer bodyRenderer;
        [SerializeField, Tooltip("MeshFilter for the inverted-hull outline silhouette.")]
        private MeshFilter outlineFilter;
        [SerializeField, Tooltip("Renderer for the inverted-hull outline silhouette.")]
        private MeshRenderer outlineRenderer;
        [SerializeField, Range(4, 16), Tooltip("Subdivision rings along the cubic Bezier curve.")]
        private int curveSegments = 10;
        [SerializeField, Range(6, 16), Tooltip("Radial segments around the hose circumference.")]
        private int radialSegments = 10;
        [SerializeField, Range(0f, 0.35f), Tooltip("Accordion rib radius modulation amplitude.")]
        private float ribAmplitude = 0.14f;
        [SerializeField, Range(1, 9), Tooltip("Number of ribbed ridges along the coupler span.")]
        private int ribCount = 5;
        [SerializeField, Range(0.1f, 0.6f), Tooltip("Bezier handle length as a share of the endpoint chord.")]
        private float tangentShare = 0.40f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int WidthId = Shader.PropertyToID("_Width");

        private Mesh mesh;
        private Vector3[] vertices;
        private Vector3[] normals;
        private Vector2[] uvs;
        private int[] triangles;
        private MaterialPropertyBlock outlineBlock;
        private MaterialPropertyBlock outlineMaskBlock;
        private TrainCarView.HighlightMode highlightMode = TrainCarView.HighlightMode.Normal;
        private float lastOpacity = 1f;
        private bool hasGeometry;
        private Vector3 cachedFrom;
        private Vector3 cachedFromForward;
        private Vector3 cachedTo;
        private Vector3 cachedToBackward;
        private float cachedRadius;
        private float cachedOverlap;

        private void Awake()
        {
            if (Application.isPlaying)
                EnsureInitialised();
        }

        private void OnDestroy()
        {
            if (mesh != null)
            {
                if (Application.isPlaying)
                    Destroy(mesh);
                else
                    DestroyImmediate(mesh);
                mesh = null;
            }
        }

        private void EnsureInitialised()
        {
            if (mesh != null)
                return;

            Require(bodyFilter, nameof(bodyFilter));
            Require(bodyRenderer, nameof(bodyRenderer));
            Require(outlineFilter, nameof(outlineFilter));
            Require(outlineRenderer, nameof(outlineRenderer));

            mesh = new Mesh
            {
                name = "TrainCouplerCurve",
                hideFlags = HideFlags.DontSave
            };
            mesh.MarkDynamic();

            var ringCount = curveSegments + 1;
            var vertCount = ringCount * radialSegments + 2;
            var triCount = (curveSegments * radialSegments * 2 + radialSegments * 2) * 3;
            vertices = new Vector3[vertCount];
            normals = new Vector3[vertCount];
            uvs = new Vector2[vertCount];
            triangles = new int[triCount];

            BuildTopology();
            mesh.SetVertices(vertices);
            mesh.triangles = triangles;

            bodyFilter.sharedMesh = mesh;
            outlineFilter.sharedMesh = mesh;

            outlineBlock = new MaterialPropertyBlock();
            outlineMaskBlock = new MaterialPropertyBlock();
        }

        private void BuildTopology()
        {
            var t = 0;
            var ringCount = curveSegments + 1;
            var startCapIdx = ringCount * radialSegments;
            var endCapIdx = startCapIdx + 1;

            for (var i = 0; i < curveSegments; i++)
            {
                var ring0 = i * radialSegments;
                var ring1 = (i + 1) * radialSegments;
                for (var j = 0; j < radialSegments; j++)
                {
                    var j2 = (j + 1) % radialSegments;
                    var a = ring0 + j;
                    var b = ring0 + j2;
                    var c = ring1 + j;
                    var d = ring1 + j2;

                    triangles[t++] = a;
                    triangles[t++] = b;
                    triangles[t++] = c;

                    triangles[t++] = b;
                    triangles[t++] = d;
                    triangles[t++] = c;
                }
            }

            // Start cap facing -tangent (outward from ring 0)
            for (var j = 0; j < radialSegments; j++)
            {
                var j2 = (j + 1) % radialSegments;
                triangles[t++] = startCapIdx;
                triangles[t++] = j2;
                triangles[t++] = j;
            }

            // End cap facing +tangent (outward from last ring)
            var lastRing = curveSegments * radialSegments;
            for (var j = 0; j < radialSegments; j++)
            {
                var j2 = (j + 1) % radialSegments;
                triangles[t++] = endCapIdx;
                triangles[t++] = lastRing + j;
                triangles[t++] = lastRing + j2;
            }
        }

        /// <summary>Tints the curved coupler body using the train's bold coat shade.</summary>
        public void SetColor(Color color)
        {
            EnsureInitialised();
            SharedColorMaterials.Apply(bodyRenderer, color);
        }

        /// <summary>Rebuilds the watertight curved ribbed tube mesh between two hitch points in parent space.</summary>
        public void UpdateCurve(Vector3 from, Vector3 fromForward, Vector3 to, Vector3 toBackward, float radius, float overlap)
        {
            EnsureInitialised();
            var chordVec = to - from;
            var chord = chordVec.magnitude;
            if (chord < 0.001f || radius <= 0.0001f)
            {
                gameObject.SetActive(false);
                hasGeometry = false;
                return;
            }

            gameObject.SetActive(true);
            transform.localPosition = (from + to) * 0.5f;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;

            if (hasGeometry &&
                (from - cachedFrom).sqrMagnitude < 1e-8f &&
                (fromForward - cachedFromForward).sqrMagnitude < 1e-8f &&
                (to - cachedTo).sqrMagnitude < 1e-8f &&
                (toBackward - cachedToBackward).sqrMagnitude < 1e-8f &&
                Mathf.Abs(radius - cachedRadius) < 1e-5f &&
                Mathf.Abs(overlap - cachedOverlap) < 1e-5f)
            {
                return;
            }

            hasGeometry = true;
            cachedFrom = from;
            cachedFromForward = fromForward;
            cachedTo = to;
            cachedToBackward = toBackward;
            cachedRadius = radius;
            cachedOverlap = overlap;

            var mid = transform.localPosition;
            var fwdDir = fromForward.sqrMagnitude > 1e-6f ? fromForward.normalized : chordVec / chord;
            var bwdDir = toBackward.sqrMagnitude > 1e-6f ? toBackward.normalized : -chordVec / chord;

            var safeOverlap = Mathf.Min(overlap, chord * 0.35f);
            var p0 = (from - mid) - fwdDir * safeOverlap;
            var p3 = (to - mid) - bwdDir * safeOverlap;
            var span = (p3 - p0).magnitude;
            var handle = span * tangentShare;
            var p1 = p0 + fwdDir * handle;
            var p2 = p3 + bwdDir * handle;

            var ringCount = curveSegments + 1;
            var startCapIdx = ringCount * radialSegments;
            var endCapIdx = startCapIdx + 1;
            var angleStep = Mathf.PI * 2f / radialSegments;
            var prevTangent = fwdDir;

            for (var i = 0; i < ringCount; i++)
            {
                var u = (float)i / curveSegments;
                var center = EvalCubic(p0, p1, p2, p3, u);
                var deriv = EvalCubicDerivative(p0, p1, p2, p3, u);
                var tangent = deriv.sqrMagnitude > 1e-6f ? deriv.normalized : prevTangent;
                prevTangent = tangent;

                var right = Vector3.Cross(Vector3.up, tangent);
                if (right.sqrMagnitude < 1e-6f)
                    right = Vector3.Cross(Vector3.forward, tangent);
                right.Normalize();
                var up = Vector3.Cross(tangent, right).normalized;

                // Taper the buried tips slightly and apply soft accordion ribbing between cars.
                var endEnvelope = Mathf.Sin(u * Mathf.PI);
                var rib = 1f + ribAmplitude * endEnvelope * Mathf.Sin(u * Mathf.PI * ribCount);
                var ringRadius = radius * rib;

                // How fast the ribbing widens the tube, which tips the surface normal along the hose.
                var ribSlope = radius * ribAmplitude * Mathf.PI *
                    (Mathf.Cos(u * Mathf.PI) * Mathf.Sin(u * Mathf.PI * ribCount) +
                     ribCount * endEnvelope * Mathf.Cos(u * Mathf.PI * ribCount));
                var speed = Mathf.Max(deriv.magnitude, 1e-4f);
                var capLean = i == 0 ? -tangent : i == curveSegments ? tangent : Vector3.zero;

                var baseVert = i * radialSegments;
                for (var j = 0; j < radialSegments; j++)
                {
                    var theta = j * angleStep;
                    var cos = Mathf.Cos(theta);
                    var sin = Mathf.Sin(theta);
                    var radial = right * cos + up * sin;
                    vertices[baseVert + j] = center + radial * ringRadius;
                    var side = (radial * speed - tangent * ribSlope).normalized;
                    SetNormal(baseVert + j, (side + capLean).normalized);
                }

                if (i == 0)
                    SetNormal(startCapIdx, -tangent);
                else if (i == curveSegments)
                    SetNormal(endCapIdx, tangent);
            }

            vertices[startCapIdx] = p0;
            vertices[endCapIdx] = p3;

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateBounds();
        }

        private void SetNormal(int index, Vector3 normal)
        {
            normals[index] = normal;
            uvs[index] = new Vector2(LadderU(normal.y), 0.5f);
        }

        /// <summary>Applies outline highlight colour and thickness when the parent train is highlighted.</summary>
        public void SetHighlight(TrainCarView.HighlightMode mode, Color outlineColor, float outlineWidth)
        {
            EnsureInitialised();
            var prevQualified = highlightMode == TrainCarView.HighlightMode.Qualified;
            highlightMode = mode;

            if (mode == TrainCarView.HighlightMode.Qualified)
            {
                outlineBlock.Clear();
                outlineBlock.SetColor(BaseColor, outlineColor);
                outlineBlock.SetFloat(WidthId, outlineWidth);
                outlineRenderer.SetPropertyBlock(outlineBlock);
            }
            else if (prevQualified)
            {
                outlineRenderer.SetPropertyBlock(null);
            }
        }

        /// <summary>Submits stencil-mask draw calls matching TrainCarView for tutorial/booster spotlights.</summary>
        internal void DrawStencilMask(Material bodyMask, Material outlineMask, float outlineWidth, Camera cam)
        {
            EnsureInitialised();
            if (!gameObject.activeInHierarchy || bodyMask == null || outlineMask == null || mesh == null)
                return;

            if (bodyRenderer.enabled)
                Graphics.DrawMesh(mesh, bodyRenderer.localToWorldMatrix, bodyMask, bodyRenderer.gameObject.layer, cam, 0, null, false, false, false);

            if (outlineRenderer.enabled)
            {
                outlineMaskBlock.Clear();
                outlineMaskBlock.SetFloat(WidthId, outlineWidth);
                Graphics.DrawMesh(mesh, outlineRenderer.localToWorldMatrix, outlineMask, outlineRenderer.gameObject.layer, cam, 0, outlineMaskBlock, false, false, false);
            }
        }

        internal void ApplyOpacity(RollingStockOpacity opacity, float alpha)
        {
            EnsureInitialised();
            if (Mathf.Approximately(alpha, lastOpacity))
                return;

            lastOpacity = alpha;
            opacity.Set(bodyRenderer, alpha);
            opacity.Set(outlineRenderer, alpha);
        }

        private static Vector3 EvalCubic(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            var u = 1f - t;
            var uu = u * u;
            var tt = t * t;
            return (uu * u) * p0 + (3f * uu * t) * p1 + (3f * u * tt) * p2 + (tt * t) * p3;
        }

        private static Vector3 EvalCubicDerivative(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            var u = 1f - t;
            return (3f * u * u) * (p1 - p0) + (6f * u * t) * (p2 - p1) + (3f * t * t) * (p3 - p2);
        }

        private static float LadderU(float normalY)
        {
            if (normalY > 0.65f)
                return 0.125f;
            if (normalY > 0.20f)
                return 0.875f;
            if (normalY < -0.55f)
                return 0.625f;
            return 0.375f;
        }

        private void Require(UnityEngine.Object value, string field)
        {
            if (value == null)
                throw new InvalidOperationException($"TrainCouplerView.{field} is not set on {name}.");
        }
    }
}
