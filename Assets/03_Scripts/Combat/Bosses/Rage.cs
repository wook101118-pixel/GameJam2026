using UnityEngine;

// The giant centipede turns red and hits harder once it is badly hurt.
[RequireComponent(typeof(Health), typeof(Fighter))]
public class Rage : MonoBehaviour
{
    [SerializeField, Range(0f, 1f), Tooltip("Part of the health that is left when it starts")]
    private float healthRatio = 0.5f;
    [SerializeField, Min(1f)]
    private float damageMultiplier = 1.35f;
    [SerializeField]
    private Color color = new Color32(255, 40, 30, 255);

    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();
        health.Damaged += OnDamaged;
    }

    private void OnDamaged()
    {
        if (!health.IsAlive || health.Current > health.Max * healthRatio) return;

        health.Damaged -= OnDamaged;
        GetComponent<Fighter>().DamageMultiplier = damageMultiplier;
        foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>())
            foreach (var material in skin.materials) material.color = color;
        Colony.Instance.Announce("거대 지네가 분노했습니다! 공격이 강해집니다");
    }
}
