using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The armored beetle charges in a straight line, and is stunned when a wall stops it.
public class ChargeAttack : BossSkill
{
    // How far the direction to the ant may be from one of the six hexagon directions.
    private const float MaxAngle = 45f;

    [SerializeField, Min(1), Tooltip("Cells")]
    private int distance = 4;
    [SerializeField, Min(1f)]
    private float speed = 24f;
    [SerializeField, Min(0f)]
    private float damage = 40f;
    [SerializeField, Min(0f), Tooltip("Added to the body when looking for ants to hit")]
    private float extraWidth = 1f;
    [SerializeField, Min(0f), Tooltip("After running into a wall")]
    private float stunSeconds = 3f;

    protected override List<HexCoord> ChooseCells()
    {
        var best = new List<HexCoord>();
        Health ant = FindNearestAnt();
        if (!ant) return best;

        Vector3 toAnt = FlatOffset(ant.transform.position);
        float bestAngle = MaxAngle;
        for (int direction = 0; direction < HexCoord.DirectionCount; direction++)
        {
            List<HexCoord> lane = FindLane(direction);
            if (lane.Count == 0) continue;

            float angle = Vector3.Angle(toAnt, FlatOffset(Map.CellToWorld(lane[lane.Count - 1])));
            if (angle >= bestAngle) continue;
            best = lane;
            bestAngle = angle;
        }
        return best;
    }

    // It stands still and shows where it will go, even if the ants move away.
    protected override void OnWarning(List<HexCoord> cells)
    {
        Fighter.enabled = false;
        transform.rotation = Quaternion.LookRotation(FlatOffset(EndOf(cells)));
    }

    protected override IEnumerator Hit(List<HexCoord> cells)
    {
        Vector3 end = transform.position + FlatOffset(EndOf(cells));
        var alreadyHit = new HashSet<Health>();

        // Without the agent, ants that survive the hit cannot block the way.
        Agent.enabled = false;
        while (transform.position != end)
        {
            transform.position = Vector3.MoveTowards(transform.position, end, speed * Time.deltaTime);
            HitAntsNearby(alreadyHit);
            yield return null;
        }
        Agent.enabled = true;

        bool hitWall = cells.Count < distance;
        if (hitWall)
        {
            Stun.Apply(Health, stunSeconds, stunEffect);
            Colony.Instance.Announce("벽에 부딪혀 기절! 지금 공격하세요");
            yield return new WaitForSeconds(stunSeconds);
        }
        Fighter.enabled = true;
    }

    private void HitAntsNearby(HashSet<Health> alreadyHit)
    {
        foreach (var ant in FindAnts())
        {
            float reach = Health.Radius + ant.Radius + extraWidth;
            if (FlatOffset(ant.transform.position).magnitude <= reach && alreadyHit.Add(ant)) ant.TakeDamage(damage);
        }
    }

    // Open cells ahead. The queen's cell stops the charge like a wall.
    private List<HexCoord> FindLane(int direction)
    {
        var lane = new List<HexCoord>();
        HexCoord cell = CellOf(this).Neighbor(direction);
        while (lane.Count < distance && Map.IsOpen(cell) && cell.DistanceFromCenter > 0)
        {
            lane.Add(cell);
            cell = cell.Neighbor(direction);
        }
        return lane;
    }

    private Health FindNearestAnt()
    {
        Health nearest = null;
        foreach (var ant in FindAnts())
            if (!nearest || FlatOffset(ant.transform.position).magnitude < FlatOffset(nearest.transform.position).magnitude)
                nearest = ant;
        return nearest;
    }

    private Vector3 EndOf(List<HexCoord> cells) => Map.CellToWorld(cells[cells.Count - 1]);

    private Vector3 FlatOffset(Vector3 point)
    {
        Vector3 offset = point - transform.position;
        offset.y = 0f;
        return offset;
    }
}
