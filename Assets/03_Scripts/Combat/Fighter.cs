using UnityEngine;
using UnityEngine.AI;

// Walks to the nearest opponent in sight and attacks it. Disable it to make the owner ignore opponents.
[RequireComponent(typeof(Health), typeof(NavMeshAgent))]
public class Fighter : MonoBehaviour
{
    private const float SearchInterval = 0.4f;

    private Health       health;
    private NavMeshAgent agent;
    private NavMeshPath  path;
    private CombatStats  stats;

    private Health target;
    private float  nextSearchTime;
    private float  nextAttackTime;

    public bool IsAttacking { get; private set; }
    public bool HasTarget => target;
    public float SightRange { get; set; }
    public float DamageMultiplier { get; set; } = 1f;

    private void Awake()
    {
        health = GetComponent<Health>();
        agent  = GetComponent<NavMeshAgent>();
        path   = new NavMeshPath();
    }

    public void Initialize(CombatStats combatStats)
    {
        stats      = combatStats;
        SightRange = combatStats.sightRange;
    }

    private void OnDisable() => LoseTarget();

    private void Update()
    {
        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) return;

        if (Time.time >= nextSearchTime)
        {
            nextSearchTime = Time.time + SearchInterval;
            ChaseNearestTarget();
        }

        if (!target || !target.IsAlive)
        {
            LoseTarget();
            return;
        }

        IsAttacking = GapTo(target) <= stats.attackRange;
        if (IsAttacking) Attack();
    }

    private void ChaseNearestTarget()
    {
        target = FindNearestTarget();
        if (target && GapTo(target) > stats.attackRange) agent.SetDestination(target.GroundPosition);
    }

    // Distance is measured along the tunnels, so nobody attacks through a wall.
    private Health FindNearestTarget()
    {
        Health nearest = null;
        float nearestDistance = SightRange;

        foreach (var other in Health.Active)
        {
            if (other.Team == health.Team || !other.IsAlive) continue;
            // The straight line is never longer than the path, and much cheaper to check.
            if (FlatOffsetTo(other).magnitude > nearestDistance) continue;
            if (!agent.CalculatePath(other.GroundPosition, path)) continue;
            if (path.status != NavMeshPathStatus.PathComplete) continue;

            float distance = DigPathFinder.Length(path);
            if (distance > nearestDistance) continue;

            nearest = other;
            nearestDistance = distance;
        }
        return nearest;
    }

    private void Attack()
    {
        if (agent.hasPath) agent.ResetPath();

        Vector3 direction = FlatOffsetTo(target);
        if (direction != Vector3.zero) transform.rotation = Quaternion.LookRotation(direction);

        if (Time.time < nextAttackTime) return;
        nextAttackTime = Time.time + stats.attackInterval;
        target.TakeDamage(stats.attackDamage * DamageMultiplier);
    }

    private void LoseTarget()
    {
        IsAttacking = false;
        // Compare with a real null: a destroyed target must still stop the chase.
        if (target is null) return;

        target = null;
        if (agent.isActiveAndEnabled && agent.isOnNavMesh) agent.ResetPath();
    }

    private float GapTo(Health other) => FlatOffsetTo(other).magnitude - health.Radius - other.Radius;

    private Vector3 FlatOffsetTo(Health other)
    {
        Vector3 offset = other.transform.position - transform.position;
        offset.y = 0f;
        return offset;
    }
}
