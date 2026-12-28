using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(RTSController))]
public class AntTaskManager : MonoBehaviour
{
    private RTSController rts;
    // Keep reservations in the list until excavation finishes. Releasing a
    // reservation makes an interrupted job available to another idle ant.
    private readonly List<DigSite> tasks = new List<DigSite>();
    private readonly HashSet<AntController> releasedWorkers = new HashSet<AntController>();
    private readonly Dictionary<DigSite, float> retryAt = new Dictionary<DigSite, float>();
    private NavMeshPath bestPath;
    private NavMeshPath path;
    private int tileMask;

    private void Awake()
    {
        rts = GetComponent<RTSController>();
        bestPath = new NavMeshPath();
        path = new NavMeshPath();
        tileMask = LayerMask.GetMask("Hexagon");
    }

    public void RequestDig(HexTile tile)
    {
        if (!isActiveAndEnabled || !tile || !tile.CanBeDug) return;

        var site = tile.GetComponent<DigSite>();
        if (tasks.Remove(site))
        {
            retryAt.Remove(site);
            for (int edge = 0; edge < DigSite.EdgeCount; edge++)
            {
                var worker = site.WorkerAt(edge);
                if (!worker) continue;
                worker.CancelDig();
                releasedWorkers.Add(worker);
            }
            site.SetRequested(false);
            return;
        }

        tasks.Add(site);
        site.SetRequested(true);
    }

    private void LateUpdate()
    {
        if (!rts.isActiveAndEnabled) return;

        DigSite next = null;
        bool pending = false;
        for (int i = tasks.Count - 1; i >= 0; --i)
        {
            var site = tasks[i];
            if (!site || !site.Tile.CanBeDug)
            {
                if (site) site.SetRequested(false);
                retryAt.Remove(site);
                tasks.RemoveAt(i);
                continue;
            }
            if (site.AssignedCount >= DigSite.EdgeCount) continue;
            pending = true;
            if (retryAt.TryGetValue(site, out float time) && Time.time < time) continue;
            // Spread workers across the requested tiles before filling extra edges.
            if (!next || site.AssignedCount <= next.AssignedCount) next = site;
        }

        // Limit path searches to one tile per frame, even for a large selection.
        if (!pending) releasedWorkers.Clear();
        if (!next) return;
        foreach (var unit in rts.UnitList)
        {
            if (!unit || !(unit is AntController ant) || !ant.CanDig) continue;
            if (TryAssign(next)) retryAt.Remove(next);
            else retryAt[next] = Time.time + 0.5f;
            break;
        }
    }

    private bool TryAssign(DigSite site)
    {
        if (!site.TryGetComponent(out MeshFilter mesh) || !mesh.sharedMesh) return false;

        AntController worker    = null;
        int bestEdge            = -1;
        bool prioritizeWorker   = false;
        float bestDistance      = float.PositiveInfinity;
        Bounds bounds           = mesh.sharedMesh.bounds;
        Vector3 center          = site.transform.TransformPoint(bounds.center);

        foreach (var unit in rts.UnitList)
        {
            if (!unit || !(unit is AntController ant) || !ant.CanDig) continue;

            bool released = releasedWorkers.Contains(ant);
            if (prioritizeWorker && !released) continue;
            var agent = ant.GetComponent<NavMeshAgent>();

            for (int i = 0; i < DigSite.EdgeCount; ++i)
            {
                if (site.WorkerAt(i)) continue;
                Vector3 edge = EdgeCenter(site.transform, bounds, i);
                if (!TryEdgePath(agent, center, edge)) continue;

                Vector3[] corners = path.corners;
                float distance    = 0f;

                for (int j = 1; j < corners.Length; ++j)
                    distance += Vector3.Distance(corners[j - 1], corners[j]);

                // Prefer a cancelled worker for the next reachable job, then compare path lengths.
                if (released == prioritizeWorker && distance >= bestDistance) continue;

                prioritizeWorker = released;
                bestDistance     = distance;
                worker           = ant;
                bestEdge         = i;
                (bestPath, path) = (path, bestPath);
            }
        }

        if (!worker || !worker.TryStartDig(site, bestEdge, bestPath)) return false;
        releasedWorkers.Remove(worker);
        return true;
    }

    public int CountReachableEdges(DigSite site)
    {
        Bounds bounds = site.GetComponent<MeshFilter>().sharedMesh.bounds;
        Vector3 center = site.transform.TransformPoint(bounds.center);
        int count = 0;
        for (int i = 0; i < DigSite.EdgeCount; ++i)
        {
            // Capacity includes occupied edges and doesn't depend on idle worker count.
            var worker = site.WorkerAt(i);
            if (worker && worker.State == EAntState.Dig)
            {
                count++;
                continue;
            }

            Vector3 edge = EdgeCenter(site.transform, bounds, i);
            foreach (var unit in rts.UnitList)
            {
                if (!unit || !(unit is AntController ant) || !ant.isActiveAndEnabled) continue;
                var agent = ant.GetComponent<NavMeshAgent>();
                if (!agent.isActiveAndEnabled || !agent.isOnNavMesh || !TryEdgePath(agent, center, edge)) continue;
                count++;
                break;
            }
        }
        return count;
    }

    private bool TryEdgePath(NavMeshAgent agent, Vector3 center, Vector3 edge)
    {
        Vector3 point = edge + (edge - center).normalized * (agent.radius + 0.35f);
        // baseOffset is in the agent's local space, so it grows with the unit's scale.
        point.y = agent.transform.position.y - agent.baseOffset * agent.transform.lossyScale.y;
        if (!NavMesh.SamplePosition(point, out var hit, 0.75f, agent.areaMask)) return false;
        if (Physics.Raycast(hit.position + Vector3.up * 10f, Vector3.down, 10f, tileMask, QueryTriggerInteraction.Ignore)) return false;
        return agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete;
    }

    private static Vector3 EdgeCenter(Transform tile, Bounds bounds, int index)
    {
        float x = index < 2 ? 0f : index < 4 ? 0.75f : -0.75f;
        float z = (index % 2 == 0 ? 1f : -1f) * (index < 2 ? 1f : 0.5f);

        return tile.TransformPoint(bounds.center + new Vector3(x * bounds.extents.x, 0f, z * bounds.extents.z));
    }
}
