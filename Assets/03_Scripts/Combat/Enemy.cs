using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// A wild creature that was behind a tile. Fighting itself is done by Fighter.
[RequireComponent(typeof(Health), typeof(Fighter), typeof(NavMeshAgent))]
public class Enemy : MonoBehaviour, ITooltipSource
{
    [SerializeField]
    private EnemyData data;
    [SerializeField]
    private ContentLabel nameLabel;
    [SerializeField]
    private FoodPile foodPilePrefab;

    private const float SugarDropChance = 0.15f;
    private const int SugarDropAmount = 10;
    private NavMeshAgent agent;

    public EnemyData Data => data;
    public bool IsAdult { get; private set; }
    public string TooltipName => IsAdult ? $"성체 {data.DisplayName}" : data.DisplayName;
    public string TooltipDescription => data.Description;

    internal void MakeAdult()
    {
        if (IsAdult || data.IsBoss) return;
        IsAdult = true;
        transform.localScale *= 1.2f;
        nameLabel.Show(TooltipName, data.NameColor);
    }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = data.MoveSpeed;

        var health = GetComponent<Health>();
        health.Initialize(data.Combat.maxHealth);
        health.Died += OnDied;

        var fighter = GetComponent<Fighter>();
        fighter.Initialize(data.Combat);
        if (data.Passive) fighter.enabled = false;
        nameLabel.Show(data.DisplayName, data.NameColor);
        var settings = FindAnyObjectByType<UndergroundLighting>();
        if (settings && settings.CreatureIndicators) nameLabel.AddIndicator(data.NameColor);
    }

    // The agent is disabled in the prefab, because the ground under a tile
    // becomes walkable only a moment after the tile is gone.
    private IEnumerator Start()
    {
        while (!NavMesh.SamplePosition(transform.position, out _, 0.5f, agent.areaMask)) yield return null;
        agent.enabled = true;

        if (data.IsBoss) Colony.Instance.Announce($"{data.DisplayName} 출현! 여왕을 지키세요");
    }

    // Raiders know where the colony is, however far away.
    public void JoinRaid() => GetComponent<Fighter>().SightRange = float.PositiveInfinity;

    private void OnDied()
    {
        Vector3 point = GetComponent<Health>().GroundPosition;
        foodPilePrefab.Drop(data.RewardType, data.RewardAmount, point);
        if (Random.value < SugarDropChance)
        {
            Vector3 offset = point + Vector3.right * 1.8f;
            if (NavMesh.SamplePosition(offset, out var hit, 1f, agent.areaMask)) point = hit.position;
            foodPilePrefab.Drop(ResourceType.Sugar, SugarDropAmount, point);
        }
        if (data.IsBoss) Colony.Instance.ReportBossDefeated(data.Content, data.DisplayName);
    }
}
