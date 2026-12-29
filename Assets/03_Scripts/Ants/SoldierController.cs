using UnityEngine;

// A unit that fights on its own. While it follows an order it ignores enemies until it arrives.
[RequireComponent(typeof(Fighter))]
public class SoldierController : UnitController
{
    private const float MarkerDistance = 5f;

    private Fighter fighter;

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
        // Disabled first, because losing its target clears the path.
        fighter.enabled = false;
        base.MoveTo(endPosition);
    }

    private void Update()
    {
        if (fighter.enabled) StayNearMarker();
        else if (HasArrived()) fighter.enabled = true;
    }

    private bool HasArrived() =>
        !Agent.pathPending && (!Agent.hasPath || Agent.remainingDistance <= Agent.stoppingDistance + 0.5f);

    // Newly hatched soldiers and soldiers that chased an enemy walk to the group's marker.
    private void StayNearMarker()
    {
        if (Group == null || !Group.Marker.HasValue || fighter.HasTarget) return;
        if (Agent.hasPath || Agent.pathPending || !Agent.isOnNavMesh) return;

        Vector3 offset = Group.Marker.Value - transform.position;
        offset.y = 0f;
        if (offset.magnitude > MarkerDistance) Agent.SetDestination(Group.PointNearMarker());
    }
}
