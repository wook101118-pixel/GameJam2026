using System;
using UnityEngine;

// Fighting numbers shared by ants and enemies.
[Serializable]
public class CombatStats
{
    [Min(1f)]
    public float maxHealth = 50f;
    [Min(0f)]
    public float attackDamage = 10f;
    [Min(0.1f), Tooltip("Seconds between attacks")]
    public float attackInterval = 1f;
    [Min(0f), Tooltip("Gap between the two bodies at which an attack still hits")]
    public float attackRange = 0.8f;
    [Min(0f), Tooltip("Attacks targets within this walking distance")]
    public float sightRange = 20f;
}
