using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class UnitController : MonoBehaviour, ITooltipSource
{
    [SerializeField]
    private GameObject unitMarker;
    [SerializeField]
    private AntData data;

    public Health Health { get; private set; }
    public AntData Kind => data;
    public string TooltipName => data.DisplayName;
    public string TooltipDescription => data.Description;
    public bool IsSelected => unitMarker.activeSelf;
    private SkinnedMeshRenderer body;
    public Bounds SelectionBounds => body ? body.bounds : new Bounds(transform.position, Vector3.one * Health.Radius * 2f);
    // Null for units that are commanded one by one.
    public AntGroup Group { get; internal set; }
    protected NavMeshAgent Agent { get; private set; }
    protected AntData Data => data;

    protected virtual void Awake()
    {
        Agent = GetComponent<NavMeshAgent>();
        body = GetComponentInChildren<SkinnedMeshRenderer>();
        if (SurfaceWorld.Instance) Agent.autoTraverseOffMeshLink = false;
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

    private float tunnelTime;

    private void LateUpdate()
    {
        if (!Agent.isActiveAndEnabled || !Agent.isOnOffMeshLink)
        {
            tunnelTime = 0f;
            return;
        }

        // Traverse the tunnel in game time without walking across the gap between maps.
        tunnelTime += Time.deltaTime;
        if (tunnelTime < 0.35f) return;
        Agent.CompleteOffMeshLink();
        tunnelTime = 0f;
    }
}
