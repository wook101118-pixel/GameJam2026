using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Finds where an ant can stand to dig a tile's edge, and the way there.
public class DigPathFinder
{
    private const float StandDistance  = 0.35f; // Gap between the ant and the edge.
    private const float SearchRadius   = 0.75f; // How far the NavMesh may be from that spot.
    private const float WallCheckHeight = 10f;

    private readonly int tileMask = LayerMask.GetMask("Hexagon");
    private readonly NavMeshPath reachPath = new NavMeshPath();

    public bool TryFindPath(NavMeshAgent agent, DigSite site, int edge, NavMeshPath path)
    {
        Bounds bounds      = site.GetComponent<MeshFilter>().sharedMesh.bounds;
        Vector3 center     = site.transform.TransformPoint(bounds.center);
        Vector3 edgeCenter = EdgeCenter(site.transform, bounds, edge);

        Vector3 point = edgeCenter + (edgeCenter - center).normalized * (agent.radius + StandDistance);
        // baseOffset is in the agent's local space, so it grows with the unit's scale.
        point.y = agent.transform.position.y - agent.baseOffset * agent.transform.lossyScale.y;

        if (!NavMesh.SamplePosition(point, out var hit, SearchRadius, agent.areaMask)) return false;
        if (IsUnderTile(hit.position)) return false;
        return agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete;
    }

    // Edges being dug count too, and it does not matter whether the ants are idle.
    public int ReachableEdgeMask(DigSite site, List<UnitController> units)
    {
        int mask = 0;
        for (int edge = 0; edge < DigSite.EdgeCount; ++edge)
        {
            var worker = site.WorkerAt(edge);
            bool isBeingDug = worker && worker.State == EAntState.Dig;
            if (isBeingDug || CanAnyAntReach(site, edge, units)) mask |= 1 << edge;
        }
        return mask;
    }

    public static float Length(NavMeshPath path)
    {
        Vector3[] corners = path.corners;
        float length = 0f;
        for (int i = 1; i < corners.Length; ++i)
            length += Vector3.Distance(corners[i - 1], corners[i]);
        return length;
    }

    private bool CanAnyAntReach(DigSite site, int edge, List<UnitController> units)
    {
        foreach (var unit in units)
        {
            if (!(unit is AntController ant) || !ant || !ant.isActiveAndEnabled) continue;

            var agent = ant.GetComponent<NavMeshAgent>();
            if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) continue;
            if (TryFindPath(agent, site, edge, reachPath)) return true;
        }
        return false;
    }

    private bool IsUnderTile(Vector3 position)
    {
        return Physics.Raycast(position + Vector3.up * WallCheckHeight, Vector3.down, WallCheckHeight,
            tileMask, QueryTriggerInteraction.Ignore);
    }

    // Edges 0 and 1 are the front and back, 2 and 3 the right side, 4 and 5 the left side.
    public static Vector3 EdgeCenter(Transform tile, Bounds bounds, int edge)
    {
        float x = edge < 2 ? 0f : edge < 4 ? 0.75f : -0.75f;
        float z = (edge % 2 == 0 ? 1f : -1f) * (edge < 2 ? 1f : 0.5f);

        return tile.TransformPoint(bounds.center + new Vector3(x * bounds.extents.x, 0f, z * bounds.extents.z));
    }
}
