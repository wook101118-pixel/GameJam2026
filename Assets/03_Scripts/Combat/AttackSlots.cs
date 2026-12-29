using UnityEngine;
using UnityEngine.AI;

// Each target owns an inner ring for bites and a separate set of firing positions.
internal sealed class AttackSlots
{
    private const int Count = 6;
    private readonly Fighter[] owners = new Fighter[Count];
    private readonly Vector3[] offsets = new Vector3[Count];

    public bool Available(Fighter fighter)
    {
        foreach (var owner in owners)
            if (!owner || owner == fighter) return true;
        return false;
    }

    public void Release(Fighter fighter)
    {
        for (int i = 0; i < Count; i++)
            if (owners[i] == fighter) owners[i] = null;
    }

    public bool Reserve(Fighter fighter, NavMeshAgent agent, Health target, float reach,
        bool ranged, out Vector3 point)
    {
        Vector3 center = target.GroundPosition;
        Vector3 offset = agent.transform.position - center;
        offset.y = 0;
        point = default;
        float best = float.PositiveInfinity;
        int free = -1;
        for (int i = 0; i < Count; i++)
        {
            if (owners[i] == fighter)
            {
                if (TryPoint(center + offsets[i], out point)) return true;
                owners[i] = null;
            }
            if (!owners[i]) free = i;
        }
        if (free < 0) return false;
        for (int i = 0; i < Count; i++)
        {
            // Test several distances so a shooter can use a narrow corridor.
            float distance = ranged ? Mathf.Clamp(offset.magnitude, 4f, reach * .92f) : reach - .25f;
            Vector3 direction = Quaternion.Euler(0, 60f * i, 0) * Vector3.forward;
            if (ranged && offset.sqrMagnitude > 0.01f)
                direction = Quaternion.Euler(0, 60f * i, 0) * offset.normalized;
            for (int step = 0; step < (ranged ? 3 : 1); step++)
            {
                float radius = Mathf.Lerp(distance, 3f, step * .5f);
                if (!TryPoint(center + direction * radius, out var candidate)) continue;
                float cost = (agent.transform.position - candidate).sqrMagnitude;
                if (cost >= best) continue;
                best = cost;
                point = candidate;
            }
        }
        if (float.IsPositiveInfinity(best)) return false;
        owners[free] = fighter;
        offsets[free] = point - center;
        return true;

        bool TryPoint(Vector3 desired, out Vector3 result)
        {
            result = default;
            if (!NavMesh.SamplePosition(desired, out var hit, .25f, agent.areaMask) ||
                NavMesh.Raycast(center, hit.position, out _, agent.areaMask)) return false;
            result = hit.position;
            for (int j = 0; j < Count; j++)
                if (owners[j] && owners[j] != fighter &&
                    (center + offsets[j] - result).sqrMagnitude < 1f) return false;
            return true;
        }
    }
}
