using UnityEngine;
using UnityEngine.AI;

// Puts a new ant next to where it hatched, as strong as the colony's upgrades make it.
public static class Hatchery
{
    public static UnitController Hatch(AntData kind, Vector3 center, float distance, RTSController rts)
    {
        var prefab = kind.UnitPrefab.GetComponent<NavMeshAgent>();
        float radius = prefab.radius * prefab.transform.lossyScale.x;
        Vector3 point = center;
        float bestGap = float.NegativeInfinity;
        // Prefer a free spot, but a crowded chamber must still hatch its paid ant.
        for (int i = 0; i < 16; i++)
        {
            Vector2 side = Random.insideUnitCircle * distance;
            var candidate = center + new Vector3(side.x, 0f, side.y);
            if (!NavMesh.SamplePosition(candidate, out var hit, 5f, prefab.areaMask)) continue;
            float gap = float.PositiveInfinity;
            foreach (var unit in rts.UnitList)
            {
                if (!unit) continue;
                Vector3 delta = hit.position - unit.transform.position;
                delta.y = 0f;
                gap = Mathf.Min(gap, delta.magnitude - unit.Health.Radius - radius);
            }
            if (gap <= bestGap) continue;
            point = hit.position;
            bestGap = gap;
            if (gap >= 0.5f) break;
        }

        UnitController ant = Object.Instantiate(kind.UnitPrefab, point, Quaternion.identity);
        ant.Strengthen(Colony.Instance.StrengthOf(kind));
        rts.AddUnit(ant);
        ColonyAudio.At("SFX_queenegg", point, 0.55f, 0.15f);
        return ant;
    }
}
