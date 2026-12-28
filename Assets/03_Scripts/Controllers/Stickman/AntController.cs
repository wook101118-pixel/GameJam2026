using UnityEngine;
using UnityEngine.AI;

public enum EAntState { Idle, Move, MoveToDig, Dig }

public class AntController : UnitController
{
    [SerializeField]
    private Animator animator;

    [SerializeField, Min(0.1f)]
    private float digPower = 20f;

    private static readonly int Working = Animator.StringToHash("Working_01");
    private int animationState;
    private HexagonController target;
    private int targetEdge;
    private Vector3 workPoint;

    public EAntState State { get; private set; }
    private bool OnMesh => Agent.isActiveAndEnabled && Agent.isOnNavMesh;
    public bool CanDig => isActiveAndEnabled && State == EAntState.Idle && OnMesh;

    public override void MoveTo(Vector3 endPosition)
    {
        if (!OnMesh || !NavMesh.SamplePosition(endPosition, out var hit, 0.5f, Agent.areaMask)) return;
        var path = new NavMeshPath();
        if (!Agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return;

        CancelDig();
        if (Agent.SetPath(path)) State = EAntState.Move;
    }

    public bool TryStartDig(HexagonController tile, int edge, NavMeshPath path)
    {
        if (!CanDig || !tile.TryReserve(this, edge)) return false;
        if (!Agent.SetPath(path))
        {
            tile.Release(this);
            return false;
        }

        target = tile;
        targetEdge = edge;
        workPoint = Agent.destination;
        State = EAntState.MoveToDig;
        return true;
    }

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
        else if (State == EAntState.Move && (!OnMesh || (!Agent.pathPending && !Agent.hasPath)))
            State = EAntState.Idle;

        bool moving = OnMesh && Agent.velocity.sqrMagnitude > 0.01f;
        int next = State == EAntState.Dig ? Working : moving ? Define.MOVE : Define.IDLE;
        if (animationState == next) return;
        animationState = next;
        animator.CrossFade(next, 0.1f);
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
            if (!Agent.hasPath || Agent.pathStatus != NavMeshPathStatus.PathComplete) CancelDig();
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

        target.Dig(this, targetEdge, digPower * Time.deltaTime);
    }
}
