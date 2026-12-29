using System;
using UnityEngine;
using UnityEngine.AI;

// Walks to the nearest opponent in sight and attacks it. Disable it to make the owner ignore opponents.
[RequireComponent(typeof(Health), typeof(NavMeshAgent))]
public class Fighter : MonoBehaviour
{
    // Lower ones are attacked first. Within one priority the nearest is.
    private enum Priority { Taunting, Favorite, Normal }

    private const float SearchInterval = 0.4f;
    // Longer attacks are shots, and need a free line to the target.
    private const float MeleeRange = 2f;

    [SerializeField, Tooltip("Leave empty for bites, which hit at once")]
    private Projectile projectilePrefab;
    [SerializeField, Tooltip("Goes past soldiers to reach a worker in sight")]
    private bool prefersWorkers;

    private Health       health;
    private NavMeshAgent agent;
    private NavMeshPath  path;
    private CombatStats  stats;

    private Health target;
    private AttackSlots reserved;
    private Vector3 attackOffset;
    private bool UsesSlots => health.Team == Team.Colony;
    private bool Ranged => stats.attackRange > MeleeRange;

    private void ReleaseSlot()
    {
        reserved?.Release(this);
        reserved = null;
    }
    public bool HasAttackOrder { get; private set; }

    public bool OrderAttack(Health enemy)
    {
        if (!enemy || !enemy.IsAlive || enemy.Team == health.Team ||
            !agent.isActiveAndEnabled || !agent.isOnNavMesh || !CanReach(enemy)) return false;

        if (target != enemy) ReleaseSlot();
        target = enemy;
        HasAttackOrder = true;
        nextSearchTime = 0f;
        return true;
    }

    private bool CanReach(Health enemy) =>
        agent.CalculatePath(enemy.GroundPosition, path) && path.status == NavMeshPathStatus.PathComplete;
    private float  nextSearchTime;
    private float  nextAttackTime;

    public bool IsAttacking { get; private set; }
    public bool HasTarget => target;
    public bool IsStunned { get; set; }
    public float SightRange { get; set; }
    public float DamageMultiplier { get; set; } = 1f;

    // Raised after a bite, not after a shot.
    public event Action<Health> Bit;
    public event Action Attacked;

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
        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh)
        {
            ReleaseSlot();
            IsAttacking = false;
            return;
        }

        if (IsStunned)
        {
            ReleaseSlot();
            IsAttacking = false;
            return;
        }

        if (Time.time >= nextSearchTime)
        {
            nextSearchTime = Time.time + SearchInterval;
            ChaseNearestTarget();
        }

        if (!target || !target.isActiveAndEnabled || !target.IsAlive)
        {
            LoseTarget();
            return;
        }

        IsAttacking = (!UsesSlots || (reserved != null && InPosition())) && CanHit(target);
        if (IsAttacking) Attack();
    }

    private void ChaseNearestTarget()
    {
        if (HasAttackOrder)
        {
            if (!target || !target.isActiveAndEnabled || !target.IsAlive || !CanReach(target))
            {
                LoseTarget();
                return;
            }
        }
        else
        {
            var next = FindNearestTarget();
            if (!next) { LoseTarget(); return; }
            if (target != next) ReleaseSlot();
            target = next;
        }

        if (!UsesSlots)
        {
            if (!CanHit(target)) agent.SetDestination(target.GroundPosition);
            return;
        }

        // A distant order must not lock a slot away from a nearby fighter.
        var slots = target.Slots(Ranged);
        if (!slots.Available(this))
        {
            if (agent.hasPath) agent.ResetPath();
            return;
        }
        if (GapTo(target) > stats.attackRange + 5f || (Ranged && !CanHit(target)))
        {
            ReleaseSlot();
            agent.SetDestination(target.GroundPosition);
            return;
        }
        float reach = target.Radius + health.Radius + stats.attackRange;
        if (!slots.Reserve(this, agent, target, reach, Ranged, out var point))
        {
            ReleaseSlot();
            if (agent.hasPath) agent.ResetPath();
            return;
        }
        reserved = slots;
        attackOffset = point - target.GroundPosition;
        if (!InPosition() || !CanHit(target)) agent.SetDestination(point);
    }

    private bool InPosition()
    {
        Vector3 delta = FlatOffsetTo(target) + attackOffset;
        delta.y = 0;
        return delta.sqrMagnitude <= (Ranged ? .36f : .09f);
    }

    // Distance is measured along the tunnels, so nobody attacks through a wall.
    private Health FindNearestTarget()
    {
        Health nearest = null;
        Priority nearestPriority = Priority.Normal;
        float nearestDistance = SightRange;

        // A higher priority wins at any distance in sight.
        bool IsBetter(Priority priority, float distance) =>
            distance <= SightRange &&
            (priority < nearestPriority || (priority == nearestPriority && distance <= nearestDistance));

        foreach (var other in Health.Active)
        {
            if (other.Team == health.Team || !other.IsAlive) continue;
            // The straight line is never longer than the path, and much cheaper to check.
            float straight = FlatOffsetTo(other).magnitude;
            if (!IsBetter(PriorityOf(other, straight), straight)) continue;
            if (UsesSlots && !other.Slots(Ranged).Available(this)) continue;
            if (!agent.CalculatePath(other.GroundPosition, path)) continue;
            if (path.status != NavMeshPathStatus.PathComplete) continue;

            float distance = DigPathFinder.Length(path);
            Priority priority = PriorityOf(other, distance);
            if (!IsBetter(priority, distance)) continue;

            nearest = other;
            nearestPriority = priority;
            nearestDistance = distance;
        }
        return nearest;
    }

    private Priority PriorityOf(Health other, float distance)
    {
        if (distance <= other.TauntRange) return Priority.Taunting;
        return prefersWorkers && other.TryGetComponent(out AntController _) ? Priority.Favorite : Priority.Normal;
    }

    private void Attack()
    {
        if (agent.hasPath) agent.ResetPath();

        Vector3 direction = FlatOffsetTo(target);
        if (direction != Vector3.zero) transform.rotation = Quaternion.LookRotation(direction);

        if (Time.time < nextAttackTime) return;
        nextAttackTime = Time.time + stats.attackInterval;
        Attacked?.Invoke();
        if (health.Team == Team.Colony)
        {
            if (projectilePrefab) ColonyAudio.At("SFX_acid", transform.position, 1f, 0.1f);
            else ColonyAudio.At("SFX_armyantclosemouth", transform.position, 0.35f, 0.14f);
        }

        float damage = stats.attackDamage * DamageMultiplier;
        if (projectilePrefab)
        {
            projectilePrefab.Shoot(transform.position, target, damage);
            return;
        }

        target.TakeDamage(damage);
        Bit?.Invoke(target);
    }

    private void LoseTarget()
    {
        ReleaseSlot();
        IsAttacking = false;
        HasAttackOrder = false;
        // Compare with a real null: a destroyed target must still stop the chase.
        if (target is null) return;

        target = null;
        if (agent.isActiveAndEnabled && agent.isOnNavMesh) agent.ResetPath();
    }

    private bool CanHit(Health other)
    {
        if (GapTo(other) > stats.attackRange) return false;
        return stats.attackRange <= MeleeRange || !agent.Raycast(other.GroundPosition, out _);
    }

    private float GapTo(Health other) => FlatOffsetTo(other).magnitude - health.Radius - other.Radius;

    private Vector3 FlatOffsetTo(Health other)
    {
        Vector3 offset = other.transform.position - transform.position;
        offset.y = 0f;
        return offset;
    }
}
