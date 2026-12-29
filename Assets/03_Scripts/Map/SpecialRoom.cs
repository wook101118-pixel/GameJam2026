using System;
using System.Collections.Generic;

// All cells share one room. Only the anchor holds the creature or food.
public sealed class SpecialRoom
{
    public HexCoord Anchor { get; }
    public IReadOnlyList<HexCoord> Cells { get; }

    private SpecialRoom(HexCoord anchor, List<HexCoord> cells)
    {
        Anchor = anchor;
        Cells = cells;
    }

    internal static Dictionary<HexCoord, SpecialRoom> Place(Dictionary<HexCoord, CellContent> map,
        MapGenerationData data, List<HexCoord> anchors, HashSet<HexCoord> paths, int seed)
    {
        var random = new Random(seed);
        var rooms = new Dictionary<HexCoord, SpecialRoom>();
        var fixedCells = new HashSet<HexCoord>(anchors);
        int fixedRadius = data.SoilRadius;
        foreach (var cell in anchors) fixedRadius = Math.Max(fixedRadius, cell.DistanceFromCenter);

        // Reserve every guaranteed room before considering the shuffled candidates.
        for (int attempt = 0; ; attempt++)
        {
            rooms.Clear();
            foreach (var anchor in anchors)
                if (!TryPlace(anchor, fixedRadius)) break;
            if (anchors.TrueForAll(rooms.ContainsKey)) break;
            if (attempt >= 63)
                throw new InvalidOperationException("Not enough space between reserved rooms. Check MapGenerationData.");
        }

        // Fill outward so extending the boundary never replaces existing rooms.
        for (int distance = data.SoilRadius + 1; distance < data.BoundaryDistance; distance++)
        {
            foreach (var cell in HexCoord.Ring(distance))
            {
                if (fixedCells.Contains(cell) || map[cell] == CellContent.Soil) continue;
                if (!TryPlace(cell, Math.Max(distance, fixedRadius))) map[cell] = CellContent.Soil;
            }
        }
        return rooms;

        bool TryPlace(HexCoord anchor, int radius)
        {
            int excluded = fixedCells.Contains(anchor) ? data.RoomExclusionRadius :
                Math.Max(data.RoomExclusionRadius, data.SoilRadius);
            var content = map[anchor];
            bool small = content == CellContent.Mushroom || content == CellContent.FirstMushroom ||
                         content == CellContent.RootAphid || content == CellContent.LanternLarva ||
                         content == CellContent.DiggerWorm || content == CellContent.ThornBeetle;
            if (data.Progressive && !small && content != CellContent.Trilobite)
                excluded = Math.Max(excluded, MapGenerationData.FirstHostileRing - 1);
            if (anchor.DistanceFromCenter <= excluded || Blocked(anchor, anchor)) return false;
            int size = small ? random.Next(4, 6) : random.Next(6, 9);
            var cells = new List<HexCoord>(size) { anchor };

            bool CanUse(HexCoord cell) =>
                cell.DistanceFromCenter > excluded && cell.DistanceFromCenter <= radius &&
                cell.DistanceFromCenter < data.BoundaryDistance &&
                !paths.Contains(cell) && !Blocked(cell, anchor);

            // The spawn point can sit on the rim when the center is near another room or wall.
            // Try a disk first. A partial ring uses consecutive edges to keep the room rounded.
            int start = random.Next(HexCoord.DirectionCount);
            for (int offset = -1; offset < HexCoord.DirectionCount; offset++)
            {
                var center = offset < 0 ? anchor : anchor.Neighbor(start + offset);
                if (center != anchor && !CanUse(center)) continue;
                int rim = Math.Min(size - 1, HexCoord.DirectionCount);
                for (int turn = 0; turn < (rim == HexCoord.DirectionCount ? 1 : HexCoord.DirectionCount); turn++)
                {
                    cells.Clear();
                    cells.Add(center);
                    for (int i = 0; i < rim; i++)
                    {
                        var edge = center.Neighbor(start + turn + i);
                        if (!CanUse(edge)) break;
                        cells.Add(edge);
                    }
                    if (cells.Count != rim + 1 || !cells.Contains(anchor)) continue;
                    if (size == 8)
                    {
                        for (int i = 0; i < HexCoord.DirectionCount; i++)
                        {
                            var extra = center.Neighbor(start + i).Neighbor(start + i + 1);
                            if (!CanUse(extra)) continue;
                            cells.Add(extra);
                            break;
                        }
                    }
                    if (cells.Count == size) return Register();
                }
            }

            // In tight spaces, grow a connected footprint within the diameter limit.
            cells.Clear();
            cells.Add(anchor);
            var frontier = new List<HexCoord>();
            var seen = new HashSet<HexCoord> { anchor };
            while (cells.Count < size)
            {
                var last = cells[cells.Count - 1];
                for (int i = 0; i < HexCoord.DirectionCount; i++)
                {
                    var next = last.Neighbor(i);
                    if (!seen.Add(next) || !CanUse(next)) continue;
                    frontier.Add(next);
                }
                if (frontier.Count == 0) return false;

                // Prefer a short diameter, then a short perimeter. Never grow a long corridor.
                int best = -1, bestScore = int.MinValue;
                for (int i = 0; i < frontier.Count; i++)
                {
                    int longest = 0, total = 0, sharedEdges = 0;
                    foreach (var member in cells)
                    {
                        int distance = (frontier[i] + member * -1).DistanceFromCenter;
                        longest = Math.Max(longest, distance);
                        total += distance;
                        if (distance == 1) sharedEdges++;
                    }
                    if (longest > (small ? 3 : 4)) continue;
                    int score = (sharedEdges * 8 - longest * 16 - total) * 8 + random.Next(8);
                    if (score <= bestScore) continue;
                    best = i;
                    bestScore = score;
                }
                if (best < 0) return false;
                cells.Add(frontier[best]);
                frontier.RemoveAt(best);
            }

            return Register();

            bool Register()
            {
                var room = new SpecialRoom(anchor, cells);
                foreach (var cell in cells) rooms.Add(cell, room);
                return true;
            }
        }

        // Keep at least one wall between rooms, including anchors not placed yet.
        bool Blocked(HexCoord cell, HexCoord anchor)
        {
            if (rooms.ContainsKey(cell) || (cell != anchor && fixedCells.Contains(cell))) return true;
            for (int i = 0; i < HexCoord.DirectionCount; i++)
            {
                var neighbor = cell.Neighbor(i);
                if (rooms.ContainsKey(neighbor) || (neighbor != anchor && fixedCells.Contains(neighbor))) return true;
            }
            return false;
        }
    }
}
