using System;
using UnityEngine;

// What is hidden inside a tile. The label appears once a tunnel touches the tile,
// and the content comes out once the tile is dug out.
[RequireComponent(typeof(HexTile))]
public class TileContent : MonoBehaviour
{
    [SerializeField]
    private CellContentTable contentTable;
    [SerializeField]
    private ContentLabel labelPrefab;
    [SerializeField]
    private FoodPile foodPilePrefab;

    private CellContentTable.Entry entry; // Null for plain soil, which is not in the table.
    private ContentLabel label;
    private Enemy enemy; // The prefab. Null when the tile is harmless.

    public CellContent Content { get; private set; } = CellContent.Soil;
    public string DisplayName => entry?.displayName;
    public bool IsRevealed { get; private set; }

    // Only what the player can already see, so that it never gives a hidden enemy away.
    public bool IsKnownDanger => IsRevealed && enemy;
    public bool HasKnownFood => IsRevealed && entry != null && entry.rewardAmount > 0;
    public EnemyData KnownBoss => IsKnownDanger && enemy.Data.IsBoss ? enemy.Data : null;

    public bool IsSealed => IsRevealed && entry != null && entry.unlockedBy != CellContent.Open
                            && !Colony.Instance.IsBossDefeated(entry.unlockedBy);
    public string SealedMessage =>
        contentTable.TryGet(entry.unlockedBy, out var boss) ? $"먼저 {boss.displayName} 처치 필요" : "봉인됨";

    public event Action<TileContent> Revealed;

    private void Awake()
    {
        GetComponent<HexTile>().Excavated += Open;
    }

    public void Initialize(CellContent content)
    {
        Content = content;
        if (!contentTable.TryGet(content, out entry)) return;

        if (entry.spawnPrefab) entry.spawnPrefab.TryGetComponent(out enemy);
        if (entry.unlockedBy != CellContent.Open) Colony.Instance.BossDefeated += RefreshLabel;
    }

    public void Reveal()
    {
        if (IsRevealed || !gameObject.activeSelf) return;
        IsRevealed = true;

        if (entry != null)
        {
            Bounds bounds = GetComponent<Collider>().bounds;
            var top = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            // The tile is stretched, so the label is placed next to it instead of inside it.
            label = Instantiate(labelPrefab, top, Quaternion.identity, transform.parent);
            var settings = FindAnyObjectByType<UndergroundLighting>();
            if (settings && (IsKnownDanger ? settings.CreatureIndicators : settings.ResourceOutlines))
            {
                Color tint = IsKnownDanger ? new Color(1f, 0.32f, 0.2f) : entry.color;
                label.AddIndicator(tint);
            }
            RefreshLabel();
        }

        Revealed?.Invoke(this);
    }

    private void RefreshLabel()
    {
        if (label) label.Show(IsSealed ? $"{entry.displayName}\n(봉인)" : entry.displayName, entry.color);
    }

    private void Open()
    {
        if (entry == null) return;

        if (label) Destroy(label.gameObject);

        Bounds bounds = GetComponent<Collider>().bounds;
        var ground = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        if (entry.spawnPrefab) Instantiate(entry.spawnPrefab, ground, Quaternion.identity, transform.parent);
        if (entry.rewardAmount > 0) foodPilePrefab.Drop(entry.rewardType, entry.rewardAmount, ground);
    }
}
