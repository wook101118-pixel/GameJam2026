using UnityEngine;

// A unit that fights on its own. While it follows an order it ignores enemies until it arrives.
[RequireComponent(typeof(Fighter))]
public class SoldierController : UnitController
{
    private const float MarkerDistance = 5f;
    private const float BlockedGrace = 0.4f;

    private Fighter fighter;
    private bool movingToOrder;
    private float blockedTime;
    private bool carrying;
    private Vector3? squadDestination; // Comes before the group's marker.
    public bool CanGather => Group != null && Group.GatherEnabled && Group.Marker.HasValue &&
        !movingToOrder && !carrying && !fighter.HasTarget && !fighter.IsStunned &&
        (Health.GroundPosition - Group.Marker.Value).sqrMagnitude <= MarkerDistance * MarkerDistance &&
        Agent.isActiveAndEnabled && Agent.isOnNavMesh && !Agent.pathPending && !Agent.hasPath;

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
        if (carrying && TryGetComponent(out AntCarrier carrier)) carrier.Interrupt();
        squadDestination = null;
        blockedTime = 0f;
        movingToOrder = true;
        RefreshOrders();
        base.MoveTo(endPosition);
    }

    // A numbered squad may only contain some of the group's soldiers.
    public void MoveWithSquad(Vector3 destination)
    {
        Group?.FinishMarkerMove(this);
        MoveTo(destination);
        squadDestination = destination;
    }

    public void SetCarrying(bool value)
    {
        carrying = value;
        RefreshOrders();
    }

    public void RefreshOrders()
    {
        fighter.enabled = !movingToOrder && !carrying && (Group == null || Group.AttackEnabled);
    }

    private void Update()
    {
        if (carrying) return;
        if (movingToOrder && (HasArrived() || IsBlockedNearDestination()))
        {
            if (Agent.hasPath && !Agent.isOnOffMeshLink) Agent.ResetPath();
            movingToOrder = false;
            Group?.FinishMarkerMove(this);
            RefreshOrders();
        }
        if (!movingToOrder) StayNearMarker();
    }

    private bool HasArrived() =>
        !Agent.pathPending && (!Agent.hasPath || Agent.remainingDistance <= Agent.stoppingDistance + 0.5f);

    // Two soldiers may occupy each other's final spot. Ignore a brief stop or a stun.
    private bool IsBlockedNearDestination()
    {
        Vector3? destination = squadDestination ?? Group?.Marker;
        if (!destination.HasValue || Agent.pathPending || Agent.isOnOffMeshLink || fighter.IsStunned ||
            Agent.velocity.sqrMagnitude >= 0.04f || Agent.remainingDistance > Health.Radius * 2f ||
            (destination.Value - Health.GroundPosition).sqrMagnitude > MarkerDistance * MarkerDistance)
        {
            blockedTime = 0f;
            return false;
        }
        blockedTime += Time.deltaTime;
        return blockedTime >= BlockedGrace;
    }

    // Newly hatched soldiers and soldiers that chased an enemy walk to the group's marker.
    private void StayNearMarker()
    {
        Vector3? marker = squadDestination ?? Group?.Marker;
        if (!marker.HasValue || fighter.HasTarget) return;
        if (!Agent.isActiveAndEnabled || !Agent.isOnNavMesh || Agent.hasPath || Agent.pathPending) return;

        Vector3 offset = marker.Value - transform.position;
        offset.y = 0f;
        if (offset.magnitude > MarkerDistance) Agent.SetDestination(squadDestination ?? Group.PointNearMarker());
    }
}
