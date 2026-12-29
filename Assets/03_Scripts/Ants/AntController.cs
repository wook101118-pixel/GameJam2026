using UnityEngine;
using UnityEngine.AI;

public enum EAntState { Idle, Move, MoveToDig, Dig, Carry }

public class AntController : UnitController
{
    private const float ArriveDistance = 0.5f;
    private const float StuckTimeLimit = 2f;
    private const float ProgressThreshold = 0.1f;

    [SerializeField]
    private Animator animator;

    private AntAnimation motion;

    private DigSite target;
    private int targetEdge;
    private Vector3 workPoint;
    private float stuckTimer;
    private float lastRemainingDistance;

    public EAntState State { get; private set; }
    private bool OnMesh => Agent.isActiveAndEnabled && Agent.isOnNavMesh;
    public bool CanDig => isActiveAndEnabled && State == EAntState.Idle && OnMesh;

    public override void MoveTo(Vector3 endPosition)
    {
        if (!OnMesh || !NavMesh.SamplePosition(endPosition, out var hit, 0.5f, Agent.areaMask)) return;
        var path = new NavMeshPath();
        if (!Agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return;

        CancelDig();
        if (!Agent.SetPath(path)) return;

        State = EAntState.Move;
        stuckTimer = 0f;
        lastRemainingDistance = float.PositiveInfinity;
    }

    public bool TryStartDig(DigSite site, int edge, NavMeshPath path)
    {
        if (!CanDig || !site.TryReserve(this, edge)) return false;
        if (!Agent.SetPath(path))
        {
            site.Release(this);
            return false;
        }

        target = site;
        targetEdge = edge;
        workPoint = Agent.destination;
        stuckTimer = 0f;
        lastRemainingDistance = float.PositiveInfinity;
        State = EAntState.MoveToDig;
        return true;
    }

    // AntCarrier moves the ant while it carries food.
    public void BeginCarry() => State = EAntState.Carry;

    public void EndCarry()
    {
        if (State != EAntState.Carry) return;
        if (OnMesh) Agent.ResetPath();
        State = EAntState.Idle;
    }

    private void OnEnable() => motion ??= new AntAnimation(animator, Health);
    private void OnDisable() => CancelDig();

    public void CancelDig()
    {
        if (State != EAntState.MoveToDig && State != EAntState.Dig) return;
        if (target) target.Release(this);
        if (OnMesh) Agent.ResetPath();
        target = null;
        State = EAntState.Idle;
    }

    private void Update()
    {
        if (State == EAntState.MoveToDig || State == EAntState.Dig)
            UpdateDig();
        else if (State == EAntState.Move)
            UpdateMove();

        bool moving = OnMesh && Agent.velocity.sqrMagnitude > 0.01f;
        motion.Update(moving, State == EAntState.Dig);
    }

    private void UpdateMove()
    {
        if (!OnMesh)
        {
            FinishMove();
            return;
        }
        if (Agent.pathPending) return;

        float remaining = Agent.remainingDistance;
        if (!Agent.hasPath || Agent.pathStatus != NavMeshPathStatus.PathComplete ||
            remaining <= Agent.stoppingDistance + ArriveDistance)
        {
            FinishMove();
            return;
        }

        // Crowded workers can keep a valid path without getting closer to the goal.
        if (!float.IsInfinity(remaining) && remaining <= lastRemainingDistance - ProgressThreshold)
        {
            lastRemainingDistance = remaining;
            stuckTimer = 0f;
            return;
        }

        stuckTimer += Time.deltaTime;
        if (stuckTimer >= StuckTimeLimit) FinishMove();
    }

    private void FinishMove()
    {
        if (OnMesh) Agent.ResetPath();
        stuckTimer = 0f;
        lastRemainingDistance = float.PositiveInfinity;
        State = TryGetComponent(out AntCarrier carrier) && carrier.IsHolding
            ? EAntState.Carry : EAntState.Idle;
    }

    private void UpdateDig()
    {
        if (!target || !target.isActiveAndEnabled || target.WorkerAt(targetEdge) != this || !OnMesh)
        {
            CancelDig();
            return;
        }
        if (Agent.pathPending) return;

        Vector3 offset = workPoint - transform.position;
        offset.y = 0f;
        if (offset.sqrMagnitude > 0.25f)
        {
            if (Agent.isOnOffMeshLink) return;
            if (!Agent.hasPath || Agent.pathStatus != NavMeshPathStatus.PathComplete) CancelDig();
            else if (Agent.remainingDistance < lastRemainingDistance - ProgressThreshold)
            {
                lastRemainingDistance = Agent.remainingDistance;
                stuckTimer = 0f;
            }
            else if ((stuckTimer += Time.deltaTime) > StuckTimeLimit) CancelDig();
            return;
        }

        if (State == EAntState.MoveToDig)
        {
            Agent.ResetPath();
            Vector3 facing = target.transform.position - transform.position;
            facing.y = 0f;
            transform.rotation = Quaternion.LookRotation(facing);
            State = EAntState.Dig;
        }

        target.Dig(this, targetEdge, Data.DigPower * Colony.Instance.DigMultiplier * Time.deltaTime);
    }
}
