using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(RTSController))]
public class AntTaskManager : MonoBehaviour
{
    private RTSController rts;
    // Keep reservations in the list until excavation finishes. Releasing a
    // reservation makes an interrupted job available to another idle ant.
    private readonly List<HexagonController> tasks = new List<HexagonController>();
    private readonly HashSet<AntController> releasedWorkers = new HashSet<AntController>();
    private readonly Dictionary<HexagonController, float> retryAt = new Dictionary<HexagonController, float>();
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

    public void RequestDig(HexagonController tile)
    {
        if (!isActiveAndEnabled || !tile || !tile.isActiveAndEnabled || tile.Durability <= 0f) return;
        if (tasks.Remove(tile))
        {
            retryAt.Remove(tile);
            for (int edge = 0; edge < HexagonController.EdgeCount; edge++)
            {
                var worker = tile.WorkerAt(edge);
                if (!worker) continue;
                worker.CancelDig();
                releasedWorkers.Add(worker);
            }
            tile.SetDigRequested(false, this);
            return;
        }

        tasks.Add(tile);
        tile.SetDigRequested(true, this);
    }

    private void LateUpdate()
    {
        if (!rts.isActiveAndEnabled) return;

        HexagonController next = null;
        bool pending = false;
        for (int i = tasks.Count - 1; i >= 0; --i)
        {
            var tile = tasks[i];
            if (!tile || !tile.isActiveAndEnabled || tile.Durability <= 0f)
            {
                if (tile) tile.SetDigRequested(false, this);
                retryAt.Remove(tile);
                tasks.RemoveAt(i);
                continue;
            }
            if (tile.AssignedCount >= HexagonController.EdgeCount) continue;
            pending = true;
            if (retryAt.TryGetValue(tile, out float time) && Time.time < time) continue;
            // Spread workers across the requested tiles before filling extra edges.
            if (!next || tile.AssignedCount <= next.AssignedCount) next = tile;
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

    private bool TryAssign(HexagonController tile)
    {
        if (!tile.TryGetComponent(out MeshFilter mesh) || !mesh.sharedMesh) return false;

        AntController worker    = null;
        int bestEdge            = -1;
        bool prioritizeWorker   = false;
        float bestDistance      = float.PositiveInfinity;
        Bounds bounds           = mesh.sharedMesh.bounds;
        Vector3 center          = tile.transform.TransformPoint(bounds.center);

        foreach (var unit in rts.UnitList)
        {
            if (!unit || !(unit is AntController ant) || !ant.CanDig) continue;

            bool released = releasedWorkers.Contains(ant);
            if (prioritizeWorker && !released) continue;
            var agent = ant.GetComponent<NavMeshAgent>();

            for (int i = 0; i < HexagonController.EdgeCount; ++i)
            {
                if (tile.WorkerAt(i)) continue;
                Vector3 edge = EdgeCenter(tile.transform, bounds, i);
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

        if (!worker || !worker.TryStartDig(tile, bestEdge, bestPath)) return false;
        releasedWorkers.Remove(worker);
        return true;
    }

    public int CountReachableEdges(HexagonController tile)
    {
        Bounds bounds = tile.GetComponent<MeshFilter>().sharedMesh.bounds;
        Vector3 center = tile.transform.TransformPoint(bounds.center);
        int count = 0;
        for (int i = 0; i < HexagonController.EdgeCount; ++i)
        {
            // Capacity includes occupied edges and doesn't depend on idle worker count.
            var worker = tile.WorkerAt(i);
            if (worker && worker.State == EAntState.Dig)
            {
                count++;
                continue;
            }

            Vector3 edge = EdgeCenter(tile.transform, bounds, i);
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
        point.y = agent.transform.position.y - agent.baseOffset;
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
