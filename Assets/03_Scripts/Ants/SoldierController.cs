using UnityEngine;

// A unit that fights on its own. While it follows an order it ignores enemies until it arrives.
[RequireComponent(typeof(Fighter))]
public class SoldierController : UnitController
{
    private const float MarkerDistance = 5f;

    private Fighter fighter;
    private Vector3? squadDestination;

    protected override void Awake()
    {
        base.Awake();
        fighter = GetComponent<Fighter>();
        fighter.Initialize(Data.Combat);
    }

    public override void Strengthen(float multiplier)
    {
        base.Strengthen(multiplier);
        fighter.DamageMultiplier = multiplier;
    }

    public override void MoveTo(Vector3 endPosition)
    {
        squadDestination = null;
        // Disabled first, because losing its target clears the path.
        fighter.enabled = false;
        base.MoveTo(endPosition);
    }

    // A numbered squad may only contain a subset of the chamber's current soldiers.
    public void MoveWithSquad(Vector3 destination)
    {
        MoveTo(destination);
        squadDestination = destination;
    }

    private void Update()
    {
        if (fighter.enabled) StayNearMarker();
        else if (HasArrived()) fighter.enabled = true;
        else if (squadDestination.HasValue && !Agent.pathPending &&
                 Agent.remainingDistance <= Health.Radius * 2f && Agent.velocity.sqrMagnitude < 0.04f)
        {
            // A crowded tunnel may leave the final spot occupied by another squad member.
            Agent.ResetPath();
            fighter.enabled = true;
        }
    }

    private bool HasArrived() =>
        !Agent.pathPending && (!Agent.hasPath || Agent.remainingDistance <= Agent.stoppingDistance + 0.5f);

    // Newly hatched soldiers and soldiers that chased an enemy walk to the group's marker.
    private void StayNearMarker()
    {
        var marker = squadDestination ?? Group?.Marker;
        if (!marker.HasValue || fighter.HasTarget) return;
        if (Agent.hasPath || Agent.pathPending || !Agent.isOnNavMesh) return;

        Vector3 offset = marker.Value - transform.position;
        offset.y = 0f;
        if (offset.magnitude > MarkerDistance) Agent.SetDestination(squadDestination ?? Group.PointNearMarker());
    }
}
