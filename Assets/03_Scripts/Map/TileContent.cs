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
    private TileContent roomAnchor; // Holds what the whole room contains. Null outside rooms and for the anchor itself.
    private TileContent entrance;   // The room that opens when this tile is dug. Null for other tiles.

    // The tile that holds what digging this one would let out.
    private TileContent Source => entrance ? entrance : roomAnchor ? roomAnchor : this;

    public CellContent Content { get; private set; } = CellContent.Soil;
    public string DisplayName => Source.entry?.displayName;
    public bool IsRevealed { get; private set; }

    // Only what the player can already see, so that it never gives a hidden enemy away.
    public bool IsKnownDanger => IsRevealed && Source.enemy;
    public bool HasKnownFood => IsRevealed && Source.entry != null && Source.entry.rewardAmount > 0;
    public EnemyData KnownBoss => IsKnownDanger && Source.enemy.Data.IsBoss ? Source.enemy.Data : null;

    // The map asks this for hidden tiles too. The player only learns IsSealed.
    public bool IsLocked => roomAnchor ? roomAnchor.IsLocked :
        entry != null && entry.unlockedBy != CellContent.Open && !Colony.Instance.IsBossDefeated(entry.unlockedBy);
    public bool IsSealed => IsRevealed && IsLocked;
    public string SealedMessage => roomAnchor ? roomAnchor.SealedMessage :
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
    }

    public void SetRoomAnchor(TileContent anchor) => roomAnchor = anchor;

    // Called again when a room is unlocked, because then the tile may have become its entrance.
    public void Reveal(TileContent entranceTo = null)
    {
        // Opening a room can revisit this tile during Excavated, before it is deactivated.
        if (!GetComponent<HexTile>().CanBeDug) return;

        bool isFirstTime = !IsRevealed;
        IsRevealed = true;
        entrance   = entranceTo;
        RefreshLabel();
        if (isFirstTime) Revealed?.Invoke(this);
    }

    private void RefreshLabel()
    {
        RemoveLabel();
        var shown = Source.entry;
        if (shown == null) return;

        Bounds bounds = GetComponent<Collider>().bounds;
        var top = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        // The tile is stretched, so the label is placed next to it instead of inside it.
        label = Instantiate(labelPrefab, top, Quaternion.identity, transform.parent);
        if (shown.entranceIcon && !IsSealed)
        {
            label.ShowEntrance(shown.entranceIcon);
            return;
        }

        label.Show(IsSealed ? $"{shown.displayName}\n(봉인)" : shown.displayName, shown.color);
        var settings = FindAnyObjectByType<UndergroundLighting>();
        if (settings && (IsKnownDanger ? settings.CreatureIndicators : settings.ResourceOutlines))
            label.AddIndicator(IsKnownDanger ? new Color(1f, 0.32f, 0.2f) : shown.color);
    }

    private void RemoveLabel()
    {
        if (label) Destroy(label.gameObject);
        label = null;
    }

    private void Open()
    {
        RemoveLabel();
        if (entry == null) return;

        Bounds bounds = GetComponent<Collider>().bounds;
        var ground = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        if (entry.spawnPrefab) Instantiate(entry.spawnPrefab, ground, Quaternion.identity, transform.parent);
        if (entry.rewardAmount > 0) foodPilePrefab.Drop(entry.rewardType, entry.rewardAmount, ground);
    }
}
