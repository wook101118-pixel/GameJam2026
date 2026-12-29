using System.Collections.Generic;
using UnityEngine;

// Static scenery shares a single draw call. The walkable clearing stays flat.
internal sealed class SurfaceScenery
{
    private readonly List<Vector3> vertices = new();
    private readonly List<Color> colors = new();
    private readonly List<int> triangles = new();
    private readonly System.Random random = new(273);
    private static readonly Color Soil = new(0.61f, 0.43f, 0.27f, 0.86f);
    private static readonly Color Moss = new(0.21f, 0.35f, 0.085f, 0.38f);
    private static readonly Color Stone = new(0.29f, 0.27f, 0.22f, 0.37f);
    private static readonly Color Leaf = new(0.21f, 0.45f, 0.055f, 0f);

    public static Mesh CreateClearing()
    {
        var scene = new SurfaceScenery();
        scene.Ground();
        scene.Plants();
        scene.Mound();
        return scene.Finish("Forest clearing");
    }

    public static Mesh CreateEntrance()
    {
        var scene = new SurfaceScenery();
        scene.Mound();
        return scene.Finish("Entrance");
    }

    private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

    private static Vector3 Direction(float angle) => new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

    private int Vertex(Vector3 position, Color color)
    {
        vertices.Add(position);
        colors.Add(color);
        return vertices.Count - 1;
    }

    private void Face(int a, int b, int c)
    {
        triangles.Add(a);
        triangles.Add(b);
        triangles.Add(c);
    }

    private void Quad(int a, int b, int c, int d)
    {
        Face(a, b, c);
        Face(a, c, d);
    }

    private void Ground()
    {
        const int extent = 80;
        const int stride = extent * 2 + 1;
        for (int z = -extent; z <= extent; z++)
        for (int x = -extent; x <= extent; x++)
        {
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            float noise = Mathf.PerlinNoise(x * 0.09f + 5f, z * 0.09f + 6f);
            float cover = Mathf.SmoothStep(0, 1, (noise - 0.34f) * 2f + (edge - 44f) * 0.08f);
            float height = Mathf.Max(0, edge - SurfaceWorld.HalfWidth) * (0.22f + noise * 0.45f);
            int i = Vertex(new Vector3(x, height, z), Color.Lerp(Soil, Moss, cover));
            if (x > -extent && z > -extent) Quad(i - stride - 1, i - 1, i, i - stride);
        }
    }

    private void Mound()
    {
        const int segments = 48;
        Color hollow = new(0.006f, 0.004f, 0.002f, 0f);
        int center = Vertex(Vector3.up * 0.045f, hollow);
        for (int ring = 0; ring < 5; ring++)
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            float bump = 0.15f * Mathf.Sin(angle * 3f) + 0.09f * Mathf.Cos(angle * 7f);
            float radius = new[] { 1.34f, 1.68f, 2.02f, 2.6f, 3.3f }[ring];
            float height = new[] { 0.055f, 0.43f, 0.73f, 0.39f, 0.012f }[ring];
            Color tint = ring == 0 ? hollow : ring == 1 ? new Color(0.09f, 0.035f, 0.01f, 0.3f) : Soil;
            Vector3 p = Direction(angle) * (radius + bump) + Vector3.up * (height * Range(0.82f, 1.14f));
            int v = Vertex(p, tint);
            int prev = i == 0 ? v + segments - 1 : v - 1;
            if (ring == 0) Face(center, v, prev);
            else Quad(prev - segments, v - segments, v, prev);
        }
        for (int i = 0; i < 62; i++)
        {
            float radius = Range(1.98f, 3.35f);
            Vector3 pos = Direction(Range(0, 6.28f)) * radius;
            pos.y = Mathf.Max(0, 0.65f - (radius - 2f) * 0.55f);
            Pebble(pos, Range(0.09f, 0.38f), Color.Lerp(Soil, Stone, Range(0, 1)));
        }
    }

    private void Plants()
    {
        for (int i = 0; i < 1450; i++)
        {
            Vector3 pos = new(Range(-54, 54), 0, Range(-54, 54));
            if (pos.sqrMagnitude < 20f) continue;
            float edge = Mathf.Max(Mathf.Abs(pos.x), Mathf.Abs(pos.z));
            bool border = edge > 45f;
            float cover = Mathf.PerlinNoise(pos.x * 0.09f + 5f, pos.z * 0.09f + 6f);
            if (border || cover > 0.62f)
            {
                float height = border ? Range(2f, 6f) : Range(0.3f, 1.35f);
                for (int j = 0; j < 12; j++)
                {
                    Vector3 dir = Direction(Range(0, 6.28f));
                    Blade(pos + dir * Range(0, 0.6f), dir, height * Range(0.4f, 1f), height * 0.105f);
                }
                if (i % 4 == 0)
                    for (int j = 0; j < 6; j++) Blade(pos, Direction(j * 1.05f), height * 1.65f, height * 0.44f);
            }
            else if (i % 3 == 0)
            {
                Pebble(pos, Range(0.07f, 0.46f), Stone * Range(0.65f, 1.5f));
            }
            else
            {
                Color dry = Color.Lerp(new Color(0.35f, 0.09f, 0.02f, 0f), new Color(0.75f, 0.41f, 0.06f, 0f), Range(0, 1));
                Vector3 dir = Direction(Range(0, 6.28f));
                FoldedLeaf(pos + Vector3.up * 0.024f, dir * Range(0.35f, 1.4f), 0.28f, dry);
            }
        }
        for (int i = 0; i < 130; i++)
        {
            Vector3 p = Direction(Range(0, 6.28f)) * Range(44f, 51f);
            Pebble(p, Range(1.4f, 4.5f), Stone);
        }
    }

    private void Blade(Vector3 pos, Vector3 dir, float size, float width)
    {
        Vector3 reach = size * (dir * Range(0.42f, 0.92f) + Vector3.up * Range(0.6f, 1.1f));
        FoldedLeaf(pos, reach, width, Leaf * Range(0.5f, 1.4f));
    }

    private void FoldedLeaf(Vector3 pos, Vector3 reach, float width, Color color)
    {
        Vector3 side = Vector3.Cross(Vector3.up, reach).normalized * width;
        Vector3 mid = pos + reach * 0.55f + Vector3.up * (width * 0.35f);
        int a = Vertex(pos, color * 0.4f);
        int b = Vertex(mid - side, color);
        int ridge = Vertex(mid + Vector3.up * width * 0.2f, color * 1.18f);
        int c = Vertex(mid + side, color);
        int tip = Vertex(pos + reach, color * 1.32f);
        Quad(a, ridge, tip, b);
        Quad(a, c, tip, ridge);
    }

    private void Pebble(Vector3 pos, float radius, Color tint)
    {
        int peak = Vertex(pos + Vector3.up * radius * Range(0.55f, 0.92f), tint);
        const int sides = 7;
        for (int i = 0; i < sides; i++)
        {
            Vector3 radial = Direction(i * Mathf.PI * 2f / sides) * radius * Range(0.8f, 1.2f);
            int rim = Vertex(pos + radial * 0.77f + Vector3.up * radius * 0.4f, tint);
            Vertex(pos + radial - Vector3.up * radius * 0.18f, tint * 0.58f);
            int prev = i == 0 ? rim + (sides - 1) * 2 : rim - 2;
            Face(peak, rim, prev);
            Quad(prev, rim, rim + 1, prev + 1);
        }
    }

    private Mesh Finish(string name)
    {
        var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;
    }
}
