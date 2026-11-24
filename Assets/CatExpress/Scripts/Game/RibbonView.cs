using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>A flat ribbon mesh along a path, drawn with the material on its renderer.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class RibbonView : MonoBehaviour
    {
        [SerializeField, Tooltip("Mesh filter that receives the ribbon mesh.")]
        private MeshFilter filter;
        [SerializeField, Tooltip("Renderer that draws the ribbon; its material decides colour and blending.")]
        private MeshRenderer ribbonRenderer;

        private Mesh mesh;

        public Renderer Renderer => ribbonRenderer;

        private void Awake()
        {
            if (filter == null || ribbonRenderer == null)
                throw new InvalidOperationException($"RibbonView on {name} needs its mesh filter and renderer.");
        }

        /// <param name="points">Path in this object's local space; the Y of each point is the ribbon height.</param>
        public void Build(IReadOnlyList<Vector3> points, float width, bool closed)
        {
            var x = new float[points.Count];
            var z = new float[points.Count];
            for (var i = 0; i < x.Length; i++)
            {
                x[i] = points[i].x;
                z[i] = points[i].z;
            }

            var data = RibbonMath.Build(x, z, width * 0.5f, closed);
            var vertices = new Vector3[data.VertexCount];
            var normals = new Vector3[data.VertexCount];
            var uv = new Vector2[data.VertexCount];
            var y = points[0].y;
            for (var i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new Vector3(data.X[i], y, data.Z[i]);
                normals[i] = Vector3.up;
                uv[i] = new Vector2(0.5f, data.V[i]);
            }

            if (mesh == null)
                mesh = new Mesh { name = "Ribbon" };

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.triangles = data.Triangles;
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
        }

        private void OnDestroy()
        {
            if (mesh != null)
                Destroy(mesh);
        }
    }
}
