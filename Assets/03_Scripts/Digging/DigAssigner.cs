using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Chooses which idle ant digs a tile, and from which edge.
public class DigAssigner
{
    private readonly DigPathFinder pathFinder;
    private readonly HashSet<AntController> releasedWorkers = new HashSet<AntController>();

    // Swapped while searching so that no path is allocated per edge.
    private NavMeshPath bestPath = new NavMeshPath();
    private NavMeshPath path     = new NavMeshPath();

    public DigAssigner(DigPathFinder pathFinder)
    {
        this.pathFinder = pathFinder;
    }

    // Ants whose job was cancelled get the next reachable job first.
    public void ReleaseWorkers(DigSite site)
    {
        for (int edge = 0; edge < DigSite.EdgeCount; edge++)
        {
            var worker = site.WorkerAt(edge);
            if (!worker) continue;

            worker.CancelDig();
            releasedWorkers.Add(worker);
        }
    }

    public void ForgetReleasedWorkers() => releasedWorkers.Clear();

    public bool HasIdleAnt(List<UnitController> units)
    {
        foreach (var unit in units)
            if (IsIdleAnt(unit, out _)) return true;
        return false;
    }

    public bool TryAssign(DigSite site, List<UnitController> units)
    {
        AntController bestAnt = null;
        int   bestEdge        = -1;
        bool  bestIsReleased  = false;
        float bestLength      = float.PositiveInfinity;

        foreach (var unit in units)
        {
            if (!IsIdleAnt(unit, out var ant)) continue;

            bool released = releasedWorkers.Contains(ant);
            if (bestIsReleased && !released) continue;
            var agent = ant.GetComponent<NavMeshAgent>();

            for (int edge = 0; edge < DigSite.EdgeCount; ++edge)
            {
                if (site.WorkerAt(edge)) continue;
                if (!pathFinder.TryFindPath(agent, site, edge, path)) continue;

                // A released ant beats any other ant. Otherwise the shorter path wins.
                float length = DigPathFinder.Length(path);
                if (released == bestIsReleased && length >= bestLength) continue;

                bestAnt        = ant;
                bestEdge       = edge;
                bestIsReleased = released;
                bestLength     = length;
                (bestPath, path) = (path, bestPath);
            }
        }

        if (!bestAnt || !bestAnt.TryStartDig(site, bestEdge, bestPath)) return false;

        releasedWorkers.Remove(bestAnt);
        return true;
    }

    private static bool IsIdleAnt(UnitController unit, out AntController ant)
    {
        ant = unit as AntController;
        return ant && ant.CanDig;
    }
}
