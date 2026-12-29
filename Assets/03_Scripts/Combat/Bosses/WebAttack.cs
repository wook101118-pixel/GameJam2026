using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The cave spider covers the most crowded cell and its neighbors with a web.
public class WebAttack : BossSkill
{
    [SerializeField, Min(0f)]
    private float stunSeconds = 3f;

    protected override List<HexCoord> ChooseCells()
    {
        var cells = new List<HexCoord>();
        List<Health> ants = FindAnts();
        if (ants.Count == 0) return cells;

        HexCoord center = FindMostCrowded(ants);
        cells.Add(center);
        for (int direction = 0; direction < HexCoord.DirectionCount; direction++)
            if (Map.IsOpen(center.Neighbor(direction))) cells.Add(center.Neighbor(direction));
        return cells;
    }

    protected override IEnumerator Hit(List<HexCoord> cells)
    {
        foreach (var ant in FindAnts())
            if (cells.Contains(CellOf(ant))) Stun.Apply(ant, stunSeconds, stunEffect);
        yield break;
    }

    private HexCoord FindMostCrowded(List<Health> ants)
    {
        var counts = new Dictionary<HexCoord, int>();
        HexCoord best = CellOf(ants[0]);
        foreach (var ant in ants)
        {
            HexCoord cell = CellOf(ant);
            counts[cell] = counts.TryGetValue(cell, out int count) ? count + 1 : 1;
            if (counts[cell] > counts[best]) best = cell;
        }
        return best;
    }
}
