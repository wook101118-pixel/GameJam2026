using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Coordinates are in cell spacings. Shared vertices use the same arrival time,
// so the liquid surface stays continuous where two galleries meet.
internal static class ColonyCastMesh
{
    internal static Vector3 Position(HexCoord c) =>
        new Vector3(c.Q + c.R * .5f, 0, c.R * Mathf.Sqrt(3f) * .5f);

    internal static Mesh Build(HashSet<HexCoord> cells)
    {
        var depth = new Dictionary<HexCoord, int>();
        var queue = new Queue<HexCoord>();
        int farthest = 1;
        void Flood(HexCoord start)
        {
            depth[start] = 0;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var here = queue.Dequeue();
                for (int i = 0; i < 6; i++)
                {
                    var next = here.Neighbor(i);
                    if (!cells.Contains(next) || depth.ContainsKey(next)) continue;
                    depth[next] = depth[here] + 1;
                    farthest = Mathf.Max(farthest, depth[next]);
                    queue.Enqueue(next);
                }
            }
        }
        if (cells.Contains(default)) Flood(default);
        foreach (var cell in cells)
            if (!depth.ContainsKey(cell)) Flood(cell);

        var points = new List<Vector3>();
        var attributes = new List<Vector2>();
        var triangles = new List<int>();
        void Vertex(Vector3 point, float arrival, float edge)
        {
            points.Add(point);
            attributes.Add(new Vector2(arrival / farthest, edge));
        }
        void Triangle(int a, int b, int c)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
        }

        var rim = new Vector3[6];
        var time = new float[6];
        var border = new bool[6];
        foreach (var cell in cells)
        {
            Vector3 center = Position(cell) + Vector3.up * .48f;
            for (int i = 0; i < 6; i++)
            {
                var a = cell.Neighbor(i);
                var b = cell.Neighbor(i + 1);
                rim[i] = center + (Position(HexCoord.Direction(i)) + Position(HexCoord.Direction(i + 1))) / 3;
                bool hasA = depth.TryGetValue(a, out int stepA);
                bool hasB = depth.TryGetValue(b, out int stepB);
                time[i] = (depth[cell] + stepA + stepB) / (1f + (hasA ? 1 : 0) + (hasB ? 1 : 0));
                border[i] = !hasA || !hasB;
            }

            for (int i = 0; i < 6; i++)
            {
                int j = (i + 5) % 6;
                int n = points.Count;
                Vertex(center, depth[cell], 0);
                Vertex(rim[i], time[i], border[i] ? 1 : 0);
                Vertex(rim[j], time[j], border[j] ? 1 : 0);
                Triangle(n, n + 1, n + 2);
                if (cells.Contains(cell.Neighbor(i))) continue;

                n = points.Count;
                Vertex(rim[j], time[j], 1);
                Vertex(rim[i], time[i], 1);
                Vertex(rim[i] - Vector3.up * .48f, time[i], 0);
                Vertex(rim[j] - Vector3.up * .48f, time[j], 0);
                Triangle(n, n + 1, n + 2);
                Triangle(n, n + 2, n + 3);
            }
        }

        var mesh = new Mesh { name = "Colony casting", indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(points);
        mesh.SetUVs(0, attributes);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
