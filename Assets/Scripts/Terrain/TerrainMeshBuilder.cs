using System.Collections.Generic;
using UnityEngine;

namespace MudRider.Terrain
{
    /// <summary>
    /// Builds the 3D ground mesh for a run of samples: a top ribbon extruded along z with a soft
    /// front bevel, a front face down to a floor, and end caps. Submesh 0 = top, submesh 1 = sides.
    /// </summary>
    public static class TerrainMeshBuilder
    {
        public const float FrontZ = -2.6f;
        public const float BackZ = 9f;
        public const float BevelWidth = 0.55f;
        public const float BevelDrop = 0.22f;

        public static Mesh Build(IReadOnlyList<TrackProfile.Sample> samples, int start, int end, float floorY, float yOffset, float uvScale, int seed)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var topTris = new List<int>();
            var sideTris = new List<int>();

            int count = end - start + 1;
            if (count < 2)
            {
                return new Mesh();
            }

            var rng = new System.Random(seed);

            // Top ribbon rows: back edge, front-top edge, front bevel edge.
            // Row layout per column: [back(0), frontTop(1), bevel(2)]
            for (int i = start; i <= end; i++)
            {
                var s = samples[i];
                float y = s.y + yOffset;
                float backWobble = (float)(rng.NextDouble() * 0.6 - 0.3);
                verts.Add(new Vector3(s.x, y + backWobble * 0.25f, BackZ + backWobble));
                uvs.Add(new Vector2(s.x * uvScale, BackZ * uvScale));
                verts.Add(new Vector3(s.x, y, FrontZ + BevelWidth));
                uvs.Add(new Vector2(s.x * uvScale, (FrontZ + BevelWidth) * uvScale));
                verts.Add(new Vector3(s.x, y - BevelDrop, FrontZ));
                uvs.Add(new Vector2(s.x * uvScale, FrontZ * uvScale));
            }

            for (int c = 0; c < count - 1; c++)
            {
                int a = c * 3;
                int b = (c + 1) * 3;
                // back -> frontTop quad
                Quad(topTris, a + 0, b + 0, b + 1, a + 1);
                // frontTop -> bevel quad
                Quad(topTris, a + 1, b + 1, b + 2, a + 2);
            }

            // Front face: from bevel edge down to floor, duplicated verts for a hard edge.
            int frontBase = verts.Count;
            for (int i = start; i <= end; i++)
            {
                var s = samples[i];
                float y = s.y + yOffset - BevelDrop;
                verts.Add(new Vector3(s.x, y, FrontZ));
                uvs.Add(new Vector2(s.x * uvScale, y * uvScale));
                verts.Add(new Vector3(s.x, floorY, FrontZ));
                uvs.Add(new Vector2(s.x * uvScale, floorY * uvScale));
            }
            for (int c = 0; c < count - 1; c++)
            {
                int a = frontBase + c * 2;
                int b = frontBase + (c + 1) * 2;
                Quad(sideTris, a + 0, b + 0, b + 1, a + 1);
            }

            // End caps (vertical faces at the start and end of the run, spanning z).
            AddCap(verts, uvs, sideTris, samples[start], yOffset, floorY, uvScale, true);
            AddCap(verts, uvs, sideTris, samples[end], yOffset, floorY, uvScale, false);

            var mesh = new Mesh { name = "GroundRun" };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(topTris, 0);
            mesh.SetTriangles(sideTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddCap(List<Vector3> verts, List<Vector2> uvs, List<int> tris, TrackProfile.Sample s, float yOffset, float floorY, float uvScale, bool isStart)
        {
            int b = verts.Count;
            float yTop = s.y + yOffset;
            verts.Add(new Vector3(s.x, yTop, BackZ));
            verts.Add(new Vector3(s.x, yTop, FrontZ));
            verts.Add(new Vector3(s.x, floorY, FrontZ));
            verts.Add(new Vector3(s.x, floorY, BackZ));
            uvs.Add(new Vector2(BackZ * uvScale, yTop * uvScale));
            uvs.Add(new Vector2(FrontZ * uvScale, yTop * uvScale));
            uvs.Add(new Vector2(FrontZ * uvScale, floorY * uvScale));
            uvs.Add(new Vector2(BackZ * uvScale, floorY * uvScale));
            if (isStart)
            {
                tris.AddRange(new[] { b + 0, b + 1, b + 2, b + 0, b + 2, b + 3 });
            }
            else
            {
                tris.AddRange(new[] { b + 2, b + 1, b + 0, b + 3, b + 2, b + 0 });
            }
        }

        private static void Quad(List<int> tris, int a, int b, int c, int d)
        {
            // a,b along +x on the far row; c,d along +x on the near row. Winding faces up / towards -z.
            tris.Add(a); tris.Add(c); tris.Add(b);
            tris.Add(a); tris.Add(d); tris.Add(c);
        }

        /// <summary>Flat quad for water surfaces / sky planes.</summary>
        public static Mesh BuildQuad(float width, float depth)
        {
            var mesh = new Mesh { name = "Quad" };
            mesh.vertices = new[]
            {
                new Vector3(0f, 0f, FrontZ), new Vector3(width, 0f, FrontZ),
                new Vector3(width, 0f, FrontZ + depth), new Vector3(0f, 0f, FrontZ + depth)
            };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(width / 4f, 0), new Vector2(width / 4f, depth / 4f), new Vector2(0, depth / 4f) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Silhouette ridge mesh for parallax layers: a band with a noisy top edge, facing the camera.</summary>
        public static Mesh BuildRidge(float width, float baseHeight, float amplitude, float frequency, int seed, int columns = 96)
        {
            var mesh = new Mesh { name = "Ridge" };
            var verts = new Vector3[(columns + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[columns * 6];
            float offset = seed * 13.37f;
            for (int i = 0; i <= columns; i++)
            {
                float t = i / (float)columns;
                float x = t * width;
                float n = Mathf.PerlinNoise(t * frequency + offset, offset * 0.37f) * 0.7f
                          + Mathf.PerlinNoise(t * frequency * 2.3f + offset, offset) * 0.3f;
                // Make it tile: blend first and last columns.
                float wrap = Mathf.SmoothStep(0f, 1f, Mathf.Min(t, 1f - t) * 8f);
                float nWrapped = Mathf.Lerp(0.5f, n, wrap);
                float top = baseHeight + nWrapped * amplitude;
                verts[i * 2] = new Vector3(x, -40f, 0f);
                verts[i * 2 + 1] = new Vector3(x, top, 0f);
                uvs[i * 2] = new Vector2(t, 0f);
                uvs[i * 2 + 1] = new Vector2(t, 1f);
            }
            for (int i = 0; i < columns; i++)
            {
                int a = i * 2;
                int ti = i * 6;
                tris[ti] = a; tris[ti + 1] = a + 1; tris[ti + 2] = a + 3;
                tris[ti + 3] = a; tris[ti + 4] = a + 3; tris[ti + 5] = a + 2;
            }
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
