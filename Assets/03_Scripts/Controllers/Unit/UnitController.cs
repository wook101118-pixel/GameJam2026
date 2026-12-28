using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class UnitController : MonoBehaviour
{
    [SerializeField]
    private GameObject unitMarker;

    protected NavMeshAgent Agent { get; private set; }

    protected virtual void Awake()
    {
        Agent = GetComponent<NavMeshAgent>();
    }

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
