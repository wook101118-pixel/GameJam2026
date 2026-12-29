using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Something that can be attacked: ants, the queen and enemies.
[RequireComponent(typeof(NavMeshAgent))]
public class Health : MonoBehaviour
{
    private static readonly List<Health> active = new List<Health>();
    public static IReadOnlyList<Health> Active => active;

    [SerializeField]
    private Team team;
    [SerializeField, Min(0f), Tooltip("Opponents within this distance attack it before anyone else")]
    private float tauntRange;

    private NavMeshAgent agent;

    public Team Team => team;
    public float TauntRange => tauntRange;
    public float Max { get; private set; } = 1f;
    public float Current { get; private set; } = 1f;
    public bool IsAlive => Current > 0f;
    public bool DamageBlocked { get; set; }
    private AttackSlots meleeSlots, rangedSlots;
    internal AttackSlots Slots(bool ranged) =>
        ranged ? (rangedSlots ??= new AttackSlots()) : (meleeSlots ??= new AttackSlots());
    public float Radius => agent.radius * transform.lossyScale.x;
    // Newly spawned enemies sit on the ground until their agent binds to the NavMesh.
    public Vector3 GroundPosition => agent.isActiveAndEnabled && agent.isOnNavMesh
        ? transform.position + Vector3.down * (agent.baseOffset * transform.lossyScale.y)
        : transform.position;

    private const float RecoveryDelay = 5f;
    private const float RecoveryInterval = 3f;
    private const float RecoveryFraction = 0.02f;
    private float nextRecovery;
    public event Action Changed;
    public event Action Damaged;
    public event Action Died;

    private void Awake() => agent = GetComponent<NavMeshAgent>();
    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);

    public void Initialize(float maxHealth)
    {
        Max     = maxHealth;
        Current = maxHealth;
    }

    private void Update()
    {
        if (team != Team.Colony || !IsAlive || Current >= Max || Time.time < nextRecovery) return;
        nextRecovery = Time.time + RecoveryInterval;
        Current = Mathf.Min(Max, Current + Max * RecoveryFraction);
        Changed?.Invoke();
    }

    internal void RestoreHealth(float hp)
    {
        Current = Mathf.Clamp(hp, 0, Max);
        nextRecovery = Time.time + RecoveryDelay;
        Changed?.Invoke();
    }

    public void TakeDamage(float amount)
    {
        if (DamageBlocked || !IsAlive || amount <= 0f) return;

        Current = Mathf.Max(0f, Current - amount);
        nextRecovery = Time.time + RecoveryDelay;
        Changed?.Invoke();
        Damaged?.Invoke();
        if (IsAlive) return;

        Died?.Invoke();
        Destroy(gameObject);
    }
}
