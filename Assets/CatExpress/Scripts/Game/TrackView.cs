using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatExpress.Game
{
    /// <summary>Fits the prefab's straight rail and sleeper tile to a board route.</summary>
    [DisallowMultipleComponent]
    public sealed class TrackView : MonoBehaviour
    {
        [SerializeField, Tooltip("Rail mesh in a tile with its ends at local Z -0.5 and +0.5.")]
        private MeshFilter rails;
        [SerializeField, Tooltip("Sleeper mesh in the same tile coordinate system as the rails.")]
        private MeshFilter sleepers;
        [SerializeField, Min(0.01f), Tooltip("Length of one tile relative to the track width.")]
        private float tileAspect = 1.25f;

        private Mesh railMesh;
        private Mesh sleeperMesh;

        public void Build(IReadOnlyList<Vector3> points, float width, bool closed)
        {
            var path = new List<Vector3>(points.Count + 1);
            foreach (var point in points)
            {
                if (path.Count == 0 || (point - path[path.Count - 1]).sqrMagnitude > 0.00000001f)
                    path.Add(point);
            }

            if (closed && path.Count > 1 && path[0] == path[path.Count - 1])
                path.RemoveAt(path.Count - 1);
            if (path.Count < 2)
            {
                gameObject.SetActive(false);
                return;
            }

            if (closed)
                path.Add(path[0]);

            var distances = new float[path.Count];
            var directions = new Vector3[path.Count - 1];
            for (var i = 0; i < directions.Length; i++)
            {
                var delta = path[i + 1] - path[i];
                var length = delta.magnitude;
                directions[i] = delta / length;
                distances[i + 1] = distances[i] + length;
            }

            var rotations = new Quaternion[path.Count];
            for (var i = 0; i < rotations.Length; i++)
            {
                var incoming = i == 0 && closed ? directions[directions.Length - 1] : directions[Mathf.Max(0, i - 1)];
                var outgoing = i == directions.Length && closed ? directions[0] : directions[Mathf.Min(i, directions.Length - 1)];
                var tangent = incoming + outgoing;
                rotations[i] = Quaternion.LookRotation(tangent.sqrMagnitude > 0.0001f ? tangent : outgoing);
            }

            var lengthOfTrack = distances[distances.Length - 1];
            var tileCount = Mathf.Max(1, Mathf.RoundToInt(lengthOfTrack / (width * tileAspect)));
            railMesh = FitTile(rails, path, distances, rotations, tileCount, width);
            sleeperMesh = FitTile(sleepers, path, distances, rotations, tileCount, width);
        }

        private static Mesh FitTile(MeshFilter filter, List<Vector3> path, float[] distances,
            Quaternion[] rotations, int tileCount, float width)
        {
            var source = filter.sharedMesh;
            if (!source.isReadable)
                throw new System.InvalidOperationException($"{source.name} must be readable to fit the track.");

            var template = filter.transform;
            var sourceToTile = Matrix4x4.TRS(template.localPosition, template.localRotation, template.localScale);
            var tileLength = distances[distances.Length - 1] / tileCount;
            var tileScale = Matrix4x4.Scale(new Vector3(width, width, tileLength));
            var sourceToTrack = tileScale * sourceToTile;
            var normalToTrack = sourceToTrack.inverse.transpose;
            var vertices = source.vertices;
            var normals = source.normals;
            var uv = source.uv;
            var triangles = source.triangles;
            var fittedVertices = new Vector3[vertices.Length * tileCount];
            var fittedNormals = new Vector3[fittedVertices.Length];
            var fittedUv = new Vector2[uv.Length * tileCount];
            var fittedTriangles = new int[triangles.Length * tileCount];
            for (var tile = 0; tile < tileCount; tile++)
            {
                var vertexOffset = tile * vertices.Length;
                System.Array.Copy(uv, 0, fittedUv, tile * uv.Length, uv.Length);
                for (var i = 0; i < vertices.Length; i++)
                {
                    var point = sourceToTrack.MultiplyPoint3x4(vertices[i]);
                    var distance = Mathf.Clamp((tile + 0.5f) * tileLength + point.z, 0f, distances[distances.Length - 1]);
                    var next = System.Array.BinarySearch(distances, distance);
                    next = Mathf.Clamp(next < 0 ? ~next : next, 1, distances.Length - 1);
                    var previous = next - 1;
                    var mix = Mathf.InverseLerp(distances[previous], distances[next], distance);
                    var rotation = Quaternion.Slerp(rotations[previous], rotations[next], mix);
                    fittedVertices[vertexOffset + i] = Vector3.Lerp(path[previous], path[next], mix)
                        + rotation * new Vector3(point.x, point.y, 0f);
                    fittedNormals[vertexOffset + i] = (rotation * normalToTrack.MultiplyVector(normals[i])).normalized;
                }

                for (var i = 0; i < triangles.Length; i++)
                    fittedTriangles[tile * triangles.Length + i] = vertexOffset + triangles[i];
            }

            var mesh = new Mesh { name = source.name + " (route)" };
            if (fittedVertices.Length > ushort.MaxValue)
                mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = fittedVertices;
            mesh.normals = fittedNormals;
            mesh.uv = fittedUv;
            mesh.triangles = fittedTriangles;
            mesh.UploadMeshData(true);
            template.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            template.localScale = Vector3.one;
            filter.sharedMesh = mesh;
            return mesh;
        }

        private void OnDestroy()
        {
            if (railMesh != null)
                Destroy(railMesh);
            if (sleeperMesh != null)
                Destroy(sleeperMesh);
        }
    }
}
