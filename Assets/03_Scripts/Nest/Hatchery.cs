using UnityEngine;
using UnityEngine.AI;

// Puts a new ant next to where it hatched, as strong as the colony's upgrades make it.
public static class Hatchery
{
    public static UnitController Hatch(AntData kind, Vector3 center, float distance, RTSController rts)
    {
        Vector2 side = Random.insideUnitCircle.normalized * distance;
        Vector3 point = center + new Vector3(side.x, 0f, side.y);
        if (NavMesh.SamplePosition(point, out var hit, 5f, NavMesh.AllAreas)) point = hit.position;

        UnitController ant = Object.Instantiate(kind.UnitPrefab, point, Quaternion.identity);
        ant.Strengthen(Colony.Instance.StrengthOf(kind));
        rts.AddUnit(ant);
        ColonyAudio.At("SFX_queenegg", point, 0.55f, 0.15f);
        return ant;
    }
}
