using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Chooses which idle ant digs a tile, and from which edge.
public class DigAssigner
{
    private readonly DigPathFinder pathFinder;

    // Swapped while searching so that no path is allocated per edge.
    private NavMeshPath bestPath = new NavMeshPath();
    private NavMeshPath path     = new NavMeshPath();

    public DigAssigner(DigPathFinder pathFinder)
    {
        this.pathFinder = pathFinder;
    }

    public void ReleaseWorkers(DigSite site)
    {
        for (int edge = 0; edge < DigSite.EdgeCount; edge++)
        {
            var worker = site.WorkerAt(edge);
            if (!worker) continue;

            worker.CancelDig();
        }
    }


    public bool HasIdleAnt(List<UnitController> units)
    {
        foreach (var unit in units)
            if (IsIdleAnt(unit, out _)) return true;
        return false;
    }

    public void Assign(List<DigSite> sites, List<UnitController> units, DigTaskQueue queue)
    {
        AntController bestAnt = null;
        DigSite bestSite = null;
        int bestEdge = -1;
        float bestLength = float.PositiveInfinity;

        foreach (var site in sites)
        {
            bool reachable = false;
            foreach (var unit in units)
            {
                if (!IsIdleAnt(unit, out var ant)) continue;
                var agent = ant.GetComponent<NavMeshAgent>();
                for (int edge = 0; edge < DigSite.EdgeCount; edge++)
                {
                    if (site.WorkerAt(edge) || !pathFinder.TryFindPath(agent, site, edge, path)) continue;
                    reachable = true;
                    float length = DigPathFinder.Length(path);
                    if (length >= bestLength) continue;
                    bestAnt = ant;
                    bestSite = site;
                    bestEdge = edge;
                    bestLength = length;
                    (bestPath, path) = (path, bestPath);
                }
            }
            if (!reachable) queue.RetryLater(site);
        }
        if (!bestAnt) return;
        if (bestAnt.TryStartDig(bestSite, bestEdge, bestPath)) queue.ClearRetry(bestSite);
        else queue.RetryLater(bestSite);
    }

    private static bool IsIdleAnt(UnitController unit, out AntController ant)
    {
        ant = unit as AntController;
        return ant && ant.CanDig;
    }
}
