using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Builds the plateau mesh and the open field from a terrain shape.</summary>
    public static class PlateauTerrain
    {
        /// <summary>Height of the field surface under everything; mats sit just above it.</summary>
        public const float FieldHeight = -0.07f;

        /// <summary>Sub-mesh order of the plateau mesh: grass, rock, bright lip, dark foot, tunnel wall.</summary>
        public const int SubMeshCount = 5;

        /// <summary>Colours follow the stage shape; the vertices land where the stage map puts them.</summary>
        public static Mesh BuildPlateau(TerrainShape shape, StageMap map)
        {
            var plateau = shape.Plateau;
            var settings = shape.Settings;
            var left = plateau.FlatTop.MinX - settings.SideSlope - settings.EdgeWobble;
            var right = plateau.FlatTop.MaxX + settings.SideSlope + settings.EdgeWobble;
            var back = plateau.BackHillside.MinY - settings.EdgeWobble;
            var front = Math.Max(plateau.Ramp.MaxY, shape.Layout.InMouth) + 1;
            var step = settings.GridStep;
            var columns = Mathf.CeilToInt((float)(right - left) / step);
            var rows = Mathf.CeilToInt((float)(front - back) / step);
            var stepX = (right - left) / columns;
            var stepY = (front - back) / rows;

            var vertices = new Vector3[(columns + 1) * (rows + 1)];
            var stageVertices = new Vector3[vertices.Length];
            var heights = new float[vertices.Length];
            for (var r = 0; r <= rows; r++)
            {
                var y = back + r * stepY;
                for (var c = 0; c <= columns; c++)
                {
                    var i = r * (columns + 1) + c;
                    var x = left + c * stepX;
                    heights[i] = (float)shape.Height(x, y);
                    stageVertices[i] = BoardProjection.World(x, y, FieldHeight + heights[i]);
                    map.Map(x, y, out var mappedX, out var mappedY);
                    vertices[i] = BoardProjection.World(mappedX, mappedY,
                        FieldHeight + (float)map.HeightAt(heights[i], plateau.Height, y));
                }
            }

            var parts = new List<int>[SubMeshCount];
            for (var i = 0; i < parts.Length; i++)
                parts[i] = new List<int>();

            var top = (float)plateau.Height;
            var ridge = settings.RidgeHeight;
            for (var r = 0; r < rows; r++)
            {
                var rowY = back + (r + 0.5) * stepY;
                var frontBand = rowY >= plateau.Ramp.MinY - stepY && rowY <= front;
                var wallBand = rowY >= shape.Layout.OutMouth - shape.OutputShellRear - settings.FaceDepth - stepY
                    && rowY <= shape.Layout.OutMouth + stepY;
                for (var c = 0; c < columns; c++)
                {
                    var v00 = r * (columns + 1) + c;
                    var v10 = v00 + 1;
                    var v01 = v00 + columns + 1;
                    var v11 = v01 + 1;
                    var tunnel = shape.InTunnelWall(left + (c + 0.5) * stepX, rowY);
                    var yardTunnel = shape.InYardTunnelWall(left + (c + 0.5) * stepX, rowY);
                    var yardHill = shape.InYardHill(left + (c + 0.5) * stepX, rowY);
                    var part = Classify(stageVertices, heights, settings, frontBand, wallBand, tunnel, yardTunnel, yardHill,
                        top, ridge, v00, v10, v01, v11);
                    parts[part].AddRange(new[] { v00, v10, v01, v10, v11, v01 });
                }
            }

            var mesh = new Mesh { name = "Plateau" };
            mesh.indexFormat = vertices.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.subMeshCount = SubMeshCount;
            for (var i = 0; i < parts.Length; i++)
                mesh.SetTriangles(parts[i], i);

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A flat grass quad that fills the screen around the board.</summary>
        public static Mesh BuildField(float halfExtent)
        {
            var mesh = new Mesh { name = "Field" };
            mesh.vertices = new[]
            {
                new Vector3(-halfExtent, FieldHeight, -halfExtent), new Vector3(-halfExtent, FieldHeight, halfExtent),
                new Vector3(halfExtent, FieldHeight, halfExtent), new Vector3(halfExtent, FieldHeight, -halfExtent)
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // One sub-mesh per grid cell, so the two triangles of a steep cell never take different colours.
        private static int Classify(Vector3[] vertices, float[] heights, PlateauSettings settings, bool frontBand,
            bool wallBand, bool tunnel, bool yardTunnel, bool yardHill, float top, float ridge, int a, int b, int c, int d)
        {
            var part = 0;
            var normal = Vector3.Cross(vertices[d] - vertices[a], vertices[c] - vertices[b]).normalized;
            var average = (heights[a] + heights[b] + heights[c] + heights[d]) * 0.25f;
            if (tunnel && normal.y < settings.RockBelowNormalY && average - top < settings.TunnelDarkHeight)
                part = 4;
            else if (yardTunnel && normal.y < settings.RockBelowNormalY && average < settings.YardTunnelDarkHeight)
                part = 4;
            else if (yardHill && normal.y < settings.RockBelowNormalY)
                part = 1;
            else if ((frontBand || wallBand || tunnel) && normal.y < settings.RockBelowNormalY)
            {
                // The front slope climbs from the field to the plateau; the wall from the plateau to the hill top.
                var share = frontBand && average <= top + 0.001f ? average / top : (average - top) / ridge;
                part = share > settings.LipFromShare ? 2 : share < settings.FootToShare ? 3 : 1;
            }

            return part;
        }
    }
}
