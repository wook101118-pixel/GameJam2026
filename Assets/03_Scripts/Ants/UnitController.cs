using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class UnitController : MonoBehaviour
{
    [SerializeField]
    private GameObject unitMarker;
    [SerializeField]
    private AntData data;

    public Health Health { get; private set; }
    public AntData Kind => data;
    // Null for units that are commanded one by one.
    public AntGroup Group { get; set; }
    protected NavMeshAgent Agent { get; private set; }
    protected AntData Data => data;

    protected virtual void Awake()
    {
        Agent = GetComponent<NavMeshAgent>();
        Agent.speed = data.MoveSpeed;

        Health = GetComponent<Health>();
        Health.Initialize(data.Combat.maxHealth);
    }

    // Called once, right after hatching.
    public virtual void Strengthen(float multiplier) => Health.Initialize(data.Combat.maxHealth * multiplier);

    public void SelectUnit()
    {
        unitMarker.SetActive(true);
    }

    public void DeselectUnit()
    {
        unitMarker.SetActive(false);
    }

    public virtual void MoveTo(Vector3 endPosition)
    {
        if (Agent.isActiveAndEnabled && Agent.isOnNavMesh)
            Agent.SetDestination(endPosition);
    }
}
