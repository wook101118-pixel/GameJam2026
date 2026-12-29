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
    public float Radius => agent.radius * transform.lossyScale.x;
    // baseOffset is in the agent's local space, so it grows with the scale.
    public Vector3 GroundPosition =>
        transform.position + Vector3.down * (agent.baseOffset * transform.lossyScale.y);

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

    public void TakeDamage(float amount)
    {
        if (!IsAlive || amount <= 0f) return;

        Current = Mathf.Max(0f, Current - amount);
        Damaged?.Invoke();
        if (IsAlive) return;

        Died?.Invoke();
        Destroy(gameObject);
    }
}
