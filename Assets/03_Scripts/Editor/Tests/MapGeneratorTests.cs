using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class MapGeneratorTests
{
    private const int SeedCount = 300;

    private MapGenerationData data;

    [SetUp]
    public void LoadData()
    {
        data = AssetDatabase.LoadAssetAtPath<MapGenerationData>("Assets/01_Resources/DataBase/MapGenerationData.asset");
        Assert.That(data, Is.Not.Null);
    }

    [TestCase(0, 0, 0)]
    [TestCase(5, 0, 5)]
    [TestCase(3, 2, 5)]
    [TestCase(-5, 2, 5)]
    [TestCase(6, 0, 6)]
    [TestCase(3, 3, 6)]
    public void Distance_CountsStepsFromQueen(int q, int r, int expected)
    {
        Assert.That(new HexCoord(q, r).DistanceFromCenter, Is.EqualTo(expected));
    }

    [Test]
    public void Ring_VisitsEveryCellOnceInOrder()
    {
        for (int distance = 1; distance <= 16; distance++)
        {
            var ring = HexCoord.Ring(distance).ToList();

            Assert.That(ring[0], Is.EqualTo(new HexCoord(distance, 0)));
            Assert.That(ring.Distinct().Count(), Is.EqualTo(6 * distance));
            Assert.That(ring.All(cell => cell.DistanceFromCenter == distance));
            for (int i = 0; i < ring.Count; i++)
                Assert.That(AreNeighbors(ring[i], ring[(i + 1) % ring.Count]));
        }
    }

    [Test]
    public void StartArea_IsOpenAndSurroundedBySoil()
    {
        ForEachSeed(map =>
        {
            Assert.That(map.Count(cell => cell.Value == CellContent.Open), Is.EqualTo(7));
            foreach (var (cell, content) in map)
            {
                int distance = cell.DistanceFromCenter;
                if (distance <= data.OpenRadius) Assert.That(content, Is.EqualTo(CellContent.Open));
                else if (distance < data.Reservations.Min(r => r.distance)) Assert.That(content, Is.EqualTo(CellContent.Soil));
            }
        });
    }

    [Test]
    public void Map_IsFullHexagonClosedByBoundary()
    {
        int radius = data.BoundaryDistance;
        ForEachSeed(map =>
        {
            Assert.That(map.Count, Is.EqualTo(1 + 3 * radius * (radius + 1)));
            foreach (var (cell, content) in map)
                Assert.That(content == CellContent.Boundary, Is.EqualTo(cell.DistanceFromCenter == radius));
        });
    }

    [Test]
    public void Reservations_AreAllPlacedAtTheirDistance()
    {
        ForEachSeed(map =>
        {
            foreach (var reservation in data.Reservations)
                Assert.That(map.Any(cell => cell.Value == reservation.content && IsOnAxis(cell.Key, reservation.distance)),
                    $"{reservation.content} is missing");
        });
    }

    [Test]
    public void ClearPaths_HaveNoRandomContent()
    {
        var reserved = data.Reservations.Select(r => r.content).ToHashSet();
        ForEachSeed(map =>
        {
            foreach (var reservation in data.Reservations.Where(r => r.clearPath))
            {
                var target = reservation.content == CellContent.Mushroom
                    ? FixedMushroom(map)
                    : map.First(cell => cell.Value == reservation.content && IsOnAxis(cell.Key, reservation.distance)).Key;
                Assert.That(map[target], Is.EqualTo(reservation.content));
                var step   = new HexCoord(target.Q / reservation.distance, target.R / reservation.distance);
                for (int distance = data.OpenRadius + 1; distance < reservation.distance; distance++)
                {
                    var content = map[step * distance];
                    bool isFixed = distance <= data.SoilRadius && reserved.Contains(content);
                    Assert.That(content == CellContent.Soil || isFixed, $"{content} blocks {reservation.content}");
                }
            }
        });
    }

    [Test]
    public void RandomEnemies_MatchTheirZone()
    {
        var enemies = new[] { CellContent.SoilBeetle, CellContent.HuntingSpider, CellContent.TermiteRaider };
        ForEachSeed(map =>
        {
            foreach (var (cell, content) in map)
                if (cell.DistanceFromCenter > data.SoilRadius && enemies.Contains(content))
                    Assert.That(content, Is.EqualTo(data.EnemyAt(cell.DistanceFromCenter)));
        });
    }

    [Test]
    public void RoomFootprints_RespectQueenAndRandomPlacementExclusionZones()
    {
        for (int seed = 0; seed < SeedCount; seed++)
        {
            var map = MapGenerator.Generate(data, seed, out var rooms);
            var fixedMushroom = FixedMushroom(map);
            foreach (var room in rooms.Values.Distinct())
            {
                var content = map[room.Anchor];
                int anchorDistance = room.Anchor.DistanceFromCenter;
                bool randomRoom = (content == CellContent.Mushroom && room.Anchor != fixedMushroom) ||
                                  (anchorDistance > data.SoilRadius && content == data.EnemyAt(anchorDistance));
                int exclusionRadius = randomRoom
                    ? Mathf.Max(data.RoomExclusionRadius, data.SoilRadius)
                    : data.RoomExclusionRadius;
                foreach (var cell in room.Cells)
                {
                    Assert.That(cell.DistanceFromCenter, Is.GreaterThan(exclusionRadius),
                        $"Seed {seed}: {content} at {room.Anchor} crosses radius {exclusionRadius} at {cell}");
                }
            }
        }
    }

    [Test]
    public void RoomFootprints_HaveCompactHexDiameter()
    {
        for (int seed = 0; seed < SeedCount; seed++)
        {
            MapGenerator.Generate(data, seed, out var rooms);
            foreach (var room in rooms.Values.Distinct())
            {
                int diameter = 0;
                foreach (var a in room.Cells)
                    foreach (var b in room.Cells)
                        diameter = Mathf.Max(diameter, new HexCoord(a.Q - b.Q, a.R - b.R).DistanceFromCenter);

                Assert.That(diameter, Is.LessThanOrEqualTo(4),
                    $"Seed {seed}: room at {room.Anchor} has diameter {diameter}");
            }
        }
    }

    [Test]
    public void SpecialRooms_AreConnectedSeparatedAndSpawnOnce()
    {
        for (int seed = 0; seed < SeedCount; seed++)
        {
            var map = MapGenerator.Generate(data, seed, out var rooms);
            var unique = rooms.Values.Distinct().ToList();
            Assert.That(unique.Count, Is.EqualTo(map.Values.Count(content =>
                content != CellContent.Open && content != CellContent.Boundary && content != CellContent.Soil)));
            foreach (var room in unique)
            {
                var content = map[room.Anchor];
                bool monster = content == CellContent.SoilBeetle || content == CellContent.HuntingSpider ||
                               content == CellContent.TermiteRaider || content == CellContent.GiantCentipede ||
                               content == CellContent.CaveSpider || content == CellContent.ArmoredBeetle;
                Assert.That(room.Cells.Count, monster ? Is.InRange(6, 8) : Is.InRange(4, 5));
                var connected = new HashSet<HexCoord> { room.Anchor };
                var pending = new Queue<HexCoord>();
                pending.Enqueue(room.Anchor);
                while (pending.Count > 0)
                {
                    var cell = pending.Dequeue();
                    if (cell != room.Anchor) Assert.That(map[cell], Is.EqualTo(CellContent.Soil));
                    for (int i = 0; i < HexCoord.DirectionCount; i++)
                    {
                        var neighbor = cell.Neighbor(i);
                        if (!rooms.TryGetValue(neighbor, out var other)) continue;
                        Assert.That(other, Is.SameAs(room));
                        if (connected.Add(neighbor)) pending.Enqueue(neighbor);
                    }
                }
                CollectionAssert.AreEquivalent(room.Cells, connected);
            }
        }
    }

    [Test]
    public void SameSeed_GivesSameMap_AndSeedsDiffer()
    {
        for (int seed = 0; seed < SeedCount; seed++)
            Assert.That(Describe(MapGenerator.Generate(data, seed)), Is.EqualTo(Describe(MapGenerator.Generate(data, seed))));

        int different = Enumerable.Range(0, SeedCount).Select(seed => Describe(MapGenerator.Generate(data, seed))).Distinct().Count();
        Assert.That(different, Is.EqualTo(SeedCount));
    }

    // Rings must not depend on each other, so a bigger map keeps its inner cells.
    [Test]
    public void BiggerMap_KeepsInnerCells()
    {
        var bigger     = Object.Instantiate(data);
        var serialized = new SerializedObject(bigger);
        serialized.FindProperty("boundaryDistance").intValue = data.BoundaryDistance + 6;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        for (int seed = 0; seed < SeedCount; seed++)
        {
            var bigMap = MapGenerator.Generate(bigger, seed);
            foreach (var (cell, content) in MapGenerator.Generate(data, seed))
                if (content != CellContent.Boundary) Assert.That(bigMap[cell], Is.EqualTo(content));
        }
        Object.DestroyImmediate(bigger);
    }

    private void ForEachSeed(System.Action<Dictionary<HexCoord, CellContent>> check)
    {
        for (int seed = 0; seed < SeedCount; seed++)
            check(MapGenerator.Generate(data, seed));
    }

    private static bool AreNeighbors(HexCoord a, HexCoord b) =>
        Enumerable.Range(0, HexCoord.DirectionCount).Any(direction => a.Neighbor(direction) == b);

    // The second guaranteed mushroom is on the same ray as the first one.
    private HexCoord FixedMushroom(Dictionary<HexCoord, CellContent> map)
    {
        var first = map.Single(pair => pair.Value == CellContent.FirstMushroom).Key;
        int distance = data.Reservations.Single(r => r.content == CellContent.Mushroom).distance;
        return new HexCoord(first.Q / first.DistanceFromCenter, first.R / first.DistanceFromCenter) * distance;
    }

    private static bool IsOnAxis(HexCoord cell, int distance) =>
        Enumerable.Range(0, HexCoord.DirectionCount).Any(direction => HexCoord.Direction(direction) * distance == cell);

    private static string Describe(Dictionary<HexCoord, CellContent> map) =>
        string.Join(",", map.OrderBy(cell => cell.Key.Q).ThenBy(cell => cell.Key.R).Select(cell => (int)cell.Value));
}
