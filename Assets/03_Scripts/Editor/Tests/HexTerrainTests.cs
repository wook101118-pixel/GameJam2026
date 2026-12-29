using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class HexTerrainTests
{
    [Test]
    public void ExposedFaces_MeetTheFloorAndNeighborAlongAllSixEdges()
    {
        const float spacing = 8.52f;
        var rotation = Quaternion.Euler(0f, 17f, 0f);
        var terrain = new HexTerrain(spacing, 3.6f, rotation, 431);
        var wall = terrain.CreateWall(Vector3.zero);
        var floor = terrain.CreateFloor();
        var vertices = wall.vertices;
        var roof = wall.GetTriangles(0).Select(index => vertices[index]).Distinct().ToArray();
        var ground = floor.vertices;
        try
        {
            Assert.That(wall.GetIndexCount(1), Is.Zero);
            for (int side = 0; side < HexCoord.DirectionCount; side++)
            {
                var center = Quaternion.Euler(0f, 30f - side * 60f, 0f) * rotation * Vector3.right * spacing;
                var neighbor = terrain.CreateWall(center);
                try
                {
                    var otherRoof = neighbor.vertices.Select(point => point + center).ToArray();
                    terrain.SetExposedFaces(wall, 1 << side);
                    var face = wall.GetTriangles(1).Select(index => vertices[index]).Distinct().ToArray();
                    Assert.That(face.Length, Is.GreaterThan(0));
                    foreach (var point in face)
                    {
                        var flat = new Vector3(point.x, 0f, point.z);
                        Assert.That(Vector3.Dot(flat, center.normalized), Is.EqualTo(spacing / 2f).Within(0.001f));
                        Assert.That(ground.Any(p => Vector3.Distance(p, flat) < 0.001f));
                        if (point.y <= 0f) continue;
                        Assert.That(roof.Any(p => Vector3.Distance(p, point) < 0.001f));
                        Assert.That(otherRoof.Any(p => Vector3.Distance(p, point) < 0.001f));
                    }
                }
                finally
                {
                    Object.DestroyImmediate(neighbor);
                }
            }
        }
        finally
        {
            Object.DestroyImmediate(wall);
            Object.DestroyImmediate(floor);
        }
    }
}
