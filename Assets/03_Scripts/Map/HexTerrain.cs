using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The visual mesh follows the same six edges as the click collider. Neighboring
// cells sample the same height field at their shared vertices.
public sealed class HexTerrain
{
    private const int Segments = 4;
    private const int Rings = 4;
    private const int Perimeter = HexCoord.DirectionCount * Segments;
    private readonly Vector3[] rim = new Vector3[Perimeter];
    private readonly Vector2 noiseOffset;
    private readonly float height;
    private readonly float spacing;
    private readonly List<Vector3> vertices = new();
    private readonly List<Vector3> normals = new();
    private readonly List<Vector2> uv = new();
    private readonly List<int> roof = new();
    private readonly List<int> sides = new();
    private readonly List<Mesh> meshes = new();

    public HexTerrain(float spacing, float height, Quaternion rotation, int seed)
    {
        this.spacing = spacing;
        this.height = height;
        var random = new System.Random(seed);
        noiseOffset = new Vector2(random.Next(1000), random.Next(1000));
        for (int i = 0; i < rim.Length; i++)
        {
            int edge = i / Segments;
            float fraction = (i % Segments) / (float)Segments;
            rim[i] = Vector3.Lerp(Corner(edge, spacing, rotation), Corner(edge + 1, spacing, rotation), fraction);
        }
    }

    public static Vector3 Corner(int index, float spacing, Quaternion rotation)
    {
        float angle = index * Mathf.PI / 3f;
        return rotation * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (spacing / Mathf.Sqrt(3f));
    }

    public Mesh CreateWall(Vector3 center)
    {
        AddRoof(center);
        for (int i = 0; i < vertices.Count; i++) vertices[i] -= center;
        // Only the exposed faces need a cut surface. Use separate vertices
        // here to keep the hard edge and the vertical texture projection.
        int outerRing = 1 + (Rings - 1) * Perimeter;
        for (int i = 0; i < Perimeter; i++)
        {
            Vector3 a = vertices[outerRing + i];
            Vector3 b = vertices[outerRing + (i + 1) % Perimeter];
            Vector3 normal = Vector3.Cross(b - a, Vector3.down).normalized;
            float u = Vector3.Dot(center + a, (b - a).normalized) / spacing;
            float v = u + Vector3.Distance(a, b) / spacing;
            AddVertex(a, normal, new Vector2(u, a.y / spacing));
            AddVertex(b, normal, new Vector2(v, b.y / spacing));
            AddVertex(new Vector3(a.x, -0.08f, a.z), normal, new Vector2(u, 0f));
            AddVertex(new Vector3(b.x, -0.08f, b.z), normal, new Vector2(v, 0f));
        }
        return Finish("Hex wall", true);
    }

    public Mesh CreateFloor()
    {
        // The ground plane and the wall base meet on exactly the same vertices.
        AddVertex(Vector3.zero, Vector3.up, Vector2.zero);
        for (int i = 0; i < Perimeter; i++)
        {
            var point = rim[i];
            AddVertex(point, Vector3.up, new Vector2(point.x, point.z) / spacing);
            AddTriangle(roof, 0, 1 + (i + 1) % Perimeter, 1 + i);
        }
        return Finish("Hex floor", false);
    }

    public void SetExposedFaces(Mesh mesh, int mask)
    {
        sides.Clear();
        int start = 1 + Perimeter * Rings;
        for (int i = 0; i < Perimeter; i++)
        {
            // Corner zero is the right tip. The first side faces axial direction 1.
            int direction = (i / Segments + 1) % HexCoord.DirectionCount;
            if ((mask & (1 << direction)) == 0) continue;
            int a = start + i * 4;
            AddTriangle(sides, a, a + 1, a + 2);
            AddTriangle(sides, a + 1, a + 3, a + 2);
        }
        mesh.SetTriangles(sides, 1, false);
    }

    // The solid background has no exposed sides and never changes.
    public Mesh CreateBackground(IEnumerable<Vector3> centers)
    {
        foreach (var center in centers) AddRoof(center);
        return Finish("Outer rock", false);
    }

    private void AddRoof(Vector3 center)
    {
        int start = vertices.Count;
        AddRoofVertex(center);
        for (int ring = 1; ring <= Rings; ring++)
        {
            int first = vertices.Count;
            for (int i = 0; i < Perimeter; i++)
            {
                AddRoofVertex(center + rim[i] * (ring / (float)Rings));
                int a = first + i;
                int b = first + (i + 1) % Perimeter;
                if (ring == 1) AddTriangle(roof, start, b, a);
                else
                {
                    AddTriangle(roof, a - Perimeter, b, a);
                    AddTriangle(roof, a - Perimeter, b - Perimeter, b);
                }
            }
        }
    }

    private void AddRoofVertex(Vector3 point)
    {
        Vector2 p = new Vector2(point.x, point.z) / spacing;
        float y = SurfaceHeight(p);
        const float step = 0.04f;
        var normal = new Vector3(y - SurfaceHeight(p + Vector2.right * step), step * spacing,
            y - SurfaceHeight(p + Vector2.up * step)).normalized;
        point.y += y;
        AddVertex(point, normal, p * 0.65f);
    }

    private float SurfaceHeight(Vector2 point)
    {
        Vector2 p = point + noiseOffset;
        float large = Mathf.PerlinNoise(p.x * 0.63f, p.y * 0.63f);
        float small = Mathf.PerlinNoise(p.x * 2.3f, p.y * 2.3f);
        return height * (0.68f + 0.24f * large + 0.16f * small);
    }

    private void AddVertex(Vector3 point, Vector3 normal, Vector2 texture)
    {
        vertices.Add(point);
        normals.Add(normal);
        uv.Add(texture);
    }

    private static void AddTriangle(List<int> indices, int a, int b, int c)
    {
        indices.Add(a);
        indices.Add(b);
        indices.Add(c);
    }

    private Mesh Finish(string name, bool hasSides)
    {
        var mesh = new Mesh { name = name };
        if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
        mesh.subMeshCount = hasSides ? 2 : 1;
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(roof, 0);
        if (hasSides)
        {
            // Calculate tangent space for the side vertices before hiding them.
            SetExposedFaces(mesh, (1 << HexCoord.DirectionCount) - 1);
            mesh.RecalculateTangents();
            SetExposedFaces(mesh, 0);
        }
        else mesh.RecalculateTangents();
        meshes.Add(mesh);
        vertices.Clear();
        normals.Clear();
        uv.Clear();
        roof.Clear();
        return mesh;
    }

    public void Dispose()
    {
        foreach (var mesh in meshes) Object.Destroy(mesh);
        meshes.Clear();
    }
}
