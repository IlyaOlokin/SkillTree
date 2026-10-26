using System.Collections.Generic;
using UnityEngine;

namespace Visual
{
    /// <summary>Builds a compact, deterministic crown of filled angular roots in node-frame-radius units.</summary>
    public static class NodeDarknessAuraMeshBuilder
    {
        private const int BranchCount = 13;
        private const float GlowWidth = 3.2f;

        public static Mesh Build(int seed)
        {
            var random = new System.Random(seed);
            var vertices = new List<Vector3>(256);
            var uv = new List<Vector4>(256);
            var triangles = new List<int>(768);
            var colors = new List<Color>(256);
            AddHalo(vertices, uv, triangles, colors);

            for (int branch = 0; branch < BranchCount; branch++)
            {
                float angle = -Mathf.PI * 0.58f + branch * Mathf.PI * 2f / BranchCount + (Next(random) - 0.5f) * 0.28f;
                float length = 1.31f + Next(random) * 0.45f;
                float width = 0.125f + Next(random) * 0.035f;
                float jaggedness = 0.10f + Next(random) * 0.10f;
                float bend = (Next(random) * 2f - 1f) * 0.11f;
                float phase = branch * 1.73f + Next(random) * 0.3f;
                var points = new Vector2[6];
                for (int point = 0; point < points.Length; point++)
                {
                    float along = point / (float)(points.Length - 1);
                    float x = Mathf.Lerp(0.79f, length, along);
                    float offset = (Next(random) * 2f - 1f) * jaggedness * (point == points.Length - 1 ? 0.35f : 1f);
                    float y = point == 0 ? 0f : offset + bend * along;
                    points[point] = Rotate(new Vector2(x, y), angle);
                }
                AddBranch(points, width, phase, vertices, uv, triangles, colors);
                if (branch % 3 != 1)
                {
                    Vector2 start = points[2];
                    Vector2 direction = points[3] - start;
                    float forkAngle = Mathf.Atan2(direction.y, direction.x) + (branch % 2 == 0 ? -1f : 1f) * (0.56f + Next(random) * 0.22f);
                    var fork = new Vector2[4];
                    fork[0] = start;
                    for (int point = 1; point < fork.Length; point++)
                    {
                        float along = point / 3f;
                        float y = (point % 2 == 0 ? -1f : 1f) * 0.065f * (point == 3 ? 0.15f : 1f);
                        fork[point] = start + Rotate(new Vector2(0.30f * along, y), forkAngle);
                    }
                    AddBranch(fork, 0.047f, phase, vertices, uv, triangles, colors);
                }
            }

            var mesh = new Mesh { name = "Node Darkness Aura " + seed };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            // Includes glow skirts and the shader's maximum small radial pulse.
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(4.4f, 4.4f, 0.04f));
            return mesh;
        }

        private static void AddBranch(Vector2[] points, float width, float phase,
            List<Vector3> vertices, List<Vector4> uv, List<int> triangles, List<Color> colors)
        {
            int first = vertices.Count;
            for (int point = 0; point < points.Length; point++)
            {
                float along = point / (float)(points.Length - 1);
                Vector2 tangent = points[Mathf.Min(points.Length - 1, point + 1)] - points[Mathf.Max(0, point - 1)];
                Vector2 normal = tangent.sqrMagnitude > 0.000001f ? new Vector2(-tangent.y, tangent.x).normalized : Vector2.up;
                float radius = width * Mathf.Pow(1f - along, 1.25f) * (point == 0 ? 1f : 0.96f);
                for (int side = 0; side < 2; side++)
                {
                    float across = side == 0 ? -GlowWidth : GlowWidth;
                    vertices.Add(points[point] + normal * radius * across);
                    uv.Add(new Vector4(across, along, 0f, phase));
                    colors.Add(Color.white);
                }
                if (point == 0) continue;
                int a = first + (point - 1) * 2;
                triangles.Add(a); triangles.Add(a + 1); triangles.Add(a + 2);
                triangles.Add(a + 2); triangles.Add(a + 1); triangles.Add(a + 3);
            }
        }

        private static void AddHalo(List<Vector3> vertices, List<Vector4> uv, List<int> triangles, List<Color> colors)
        {
            vertices.Add(new Vector3(-2.2f, -2.2f)); vertices.Add(new Vector3(2.2f, -2.2f));
            vertices.Add(new Vector3(-2.2f, 2.2f)); vertices.Add(new Vector3(2.2f, 2.2f));
            for (int index = 0; index < 4; index++) { uv.Add(new Vector4(0f, 0f, 1f, 0f)); colors.Add(Color.white); }
            triangles.Add(0); triangles.Add(2); triangles.Add(1);
            triangles.Add(1); triangles.Add(2); triangles.Add(3);
        }

        private static Vector2 Rotate(Vector2 point, float angle)
        {
            float cosine = Mathf.Cos(angle), sine = Mathf.Sin(angle);
            return new Vector2(point.x * cosine - point.y * sine, point.x * sine + point.y * cosine);
        }

        private static float Next(System.Random random) => (float)random.NextDouble();
    }
}
