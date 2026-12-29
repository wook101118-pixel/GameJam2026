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
    private TileContent labelTile;
    private TileContent roomAnchor; // Holds what the whole room contains. Null outside rooms and for the anchor itself.
    private TileContent entrance;   // The room that opens when this tile is dug. Null for other tiles.
    private Vector3[] spawnPoints;
    private bool hasAdult;
    private const double AdultChance = 0.20;

    // The tile that holds what digging this one would let out.
    private TileContent Source => entrance ? entrance : roomAnchor ? roomAnchor : this;

    public CellContent Content { get; private set; } = CellContent.Soil;
    public string DisplayName => Source.entry?.displayName;
    public bool IsRevealed { get; private set; }

    // Only what the player can already see, so that it never gives a hidden enemy away.
    public bool IsKnownDanger => IsRevealed && Source.enemy && !Source.enemy.Data.Passive;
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

    // Roll once per room, independently of excavation order and other random events.
    internal void PlanEncounter(UndergroundHexMap map, SpecialRoom room, int seed)
    {
        if (!enemy || enemy.Data.IsBoss) return;
        var random = new System.Random(unchecked(seed ^ room.Anchor.Q * 73856093 ^ room.Anchor.R * 19349663));
        var cells = new System.Collections.Generic.List<HexCoord>(room.Cells);
        spawnPoints = new Vector3[random.Next(1, Math.Min(3, cells.Count) + 1)];
        hasAdult = random.NextDouble() < AdultChance;
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            var cell = i == 0 ? room.Anchor : cells[random.Next(cells.Count)];
            spawnPoints[i] = map.CellToWorld(cell);
            cells.Remove(cell);
        }
    }

    // Called again when a room is unlocked, because then the tile may have become its entrance.
    public void Reveal(TileContent entranceTo = null)
    {
        // Opening a room can revisit this tile during Excavated, before it is deactivated.
        if (!GetComponent<HexTile>().CanBeDug) return;

        bool isFirstTime = !IsRevealed;
        IsRevealed = true;
        entrance   = entranceTo;
        Source.ShowRoomLabel(this);
        if (isFirstTime) Revealed?.Invoke(this);
    }

    // Only the anchor owns an icon, even when several entrances reveal the same room.
    private void ShowRoomLabel(TileContent trigger)
    {
        if (entry == null || !isActiveAndEnabled) return;
        // The anchor can still be under black fog when a room's entrance is discovered.
        if (!labelTile || !labelTile.isActiveAndEnabled) labelTile = trigger;
        if (!label)
        {
            var bounds = labelTile.GetComponent<Collider>().bounds;
            var top = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            label = Instantiate(labelPrefab, top, Quaternion.identity, transform.parent);
        }
        if (entry.entranceIcon) label.ShowEntrance(entry.entranceIcon);
        else if (enemy && !enemy.Data.Passive) label.Show("!", Color.red);
        else label.Show(entry.displayName, entry.color);
    }

    private void OnDisable() => RemoveLabel();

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
        if (spawnPoints != null)
        {
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                var point = spawnPoints[i];
                point.y = ground.y;
                var creature = Instantiate(enemy, point, Quaternion.identity, transform.parent);
                if (i == 0 && hasAdult) creature.MakeAdult();
            }
        }
        else if (entry.spawnPrefab) Instantiate(entry.spawnPrefab, ground, Quaternion.identity, transform.parent);
        if (entry.rewardAmount > 0) foodPilePrefab.Drop(entry.rewardType, entry.rewardAmount, ground);
    }
}
