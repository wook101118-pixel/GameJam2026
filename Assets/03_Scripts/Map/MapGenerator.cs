using System;
using System.Collections.Generic;

// Decides what every cell holds. It creates no Unity objects, so the same seed
// always gives the same map and many seeds can be tested quickly.
public static class MapGenerator
{
    public static Dictionary<HexCoord, CellContent> Generate(MapGenerationData data, int seed)
        => Generate(data, seed, out _);

    public static Dictionary<HexCoord, CellContent> Generate(MapGenerationData data, int seed,
        out Dictionary<HexCoord, SpecialRoom> rooms)
    {
        var map = new Dictionary<HexCoord, CellContent>();

        // Fixed content goes first. Later steps only fill cells that are still empty.
        var anchors = new List<HexCoord>();
        PlaceReservations(map, data, seed, anchors);
        var paths = new HashSet<HexCoord>(map.Keys);
        paths.ExceptWith(anchors);
        for (int distance = 0; distance <= data.BoundaryDistance; distance++)
        {
            if (distance <= data.OpenRadius)            FillRing(map, distance, CellContent.Open);
            else if (distance == data.BoundaryDistance) FillRing(map, distance, CellContent.Boundary);
            else if (distance <= Math.Max(data.SoilRadius, data.RoomExclusionRadius))
                FillRing(map, distance, CellContent.Soil);
            else                                        FillRingRandomly(map, data, seed, distance);
        }
        rooms = SpecialRoom.Place(map, data, anchors, paths, seed);
        return map;
    }

    private static void PlaceReservations(Dictionary<HexCoord, CellContent> map, MapGenerationData data, int seed,
        List<HexCoord> anchors)
    {
        var random         = CreateRandom(seed, 0, 0);
        int firstDirection = random.Next(HexCoord.DirectionCount);
        int turnSign       = random.Next(2) == 0 ? 1 : -1;

        foreach (var reservation in data.Reservations)
        {
            HexCoord cell = DirectionOf(reservation) * reservation.distance;
            if (reservation.distance <= data.RoomExclusionRadius || reservation.distance >= data.BoundaryDistance)
                throw new InvalidOperationException($"{reservation.content} is outside the diggable area.");
            if (!map.TryAdd(cell, reservation.content))
                throw new InvalidOperationException($"{reservation.content} and {map[cell]} share the cell {cell}.");
            anchors.Add(cell);
        }

        // Paths come after all reservations, so they never replace fixed content.
        foreach (var reservation in data.Reservations)
        {
            if (!reservation.clearPath) continue;
            for (int distance = data.SoilRadius + 1; distance < reservation.distance; distance++)
                map.TryAdd(DirectionOf(reservation) * distance, CellContent.Soil);
        }

        HexCoord DirectionOf(MapGenerationData.Reservation reservation) =>
            HexCoord.Direction(firstDirection + turnSign * reservation.turns);
    }

    private static void FillRing(Dictionary<HexCoord, CellContent> map, int distance, CellContent content)
    {
        foreach (var cell in HexCoord.Ring(distance))
            map.TryAdd(cell, content);
    }

    private static void FillRingRandomly(Dictionary<HexCoord, CellContent> map, MapGenerationData data, int seed, int distance)
    {
        var bag = new List<CellContent>();
        int bagNumber = 0;

        foreach (var cell in HexCoord.Ring(distance))
        {
            if (map.ContainsKey(cell)) continue;
            if (bag.Count == 0) FillBag(bag, data, distance, CreateRandom(seed, distance, bagNumber++));

            int last = bag.Count - 1;
            map.Add(cell, bag[last]);
            bag.RemoveAt(last);
        }
    }

    private static void FillBag(List<CellContent> bag, MapGenerationData data, int distance, Random random)
    {
        for (int i = 0; i < data.SoilPerBag; i++)      bag.Add(CellContent.Soil);
        for (int i = 0; i < data.MushroomsPerBag; i++) bag.Add(CellContent.Mushroom);
        for (int i = 0; i < data.EnemiesPerBag; i++)   bag.Add(data.EnemyAt(distance));
        if (bag.Count == 0) throw new InvalidOperationException("The random content bag is empty.");

        for (int i = bag.Count - 1; i > 0; i--)
        {
            int other = random.Next(i + 1);
            (bag[i], bag[other]) = (bag[other], bag[i]);
        }
    }

    // Every bag has its own random numbers, so one ring never changes another.
    private static Random CreateRandom(int seed, int distance, int bagNumber)
    {
        unchecked
        {
            return new Random(seed * 73856093 ^ distance * 19349663 ^ bagNumber * 83492791);
        }
    }
}
