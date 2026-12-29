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
    private bool isEnemy;
    private TileContent roomAnchor;
    private TileContent entrance;
    private TileContent Preview => entrance ? entrance : roomAnchor ? roomAnchor : this;

    public void SetRoomAnchor(TileContent anchor) => roomAnchor = anchor;

    public CellContent Content { get; private set; } = CellContent.Soil;
    public string DisplayName => Preview.entry?.displayName;
    public bool IsRevealed { get; private set; }

    // Only what the player can already see, so that it never gives a hidden enemy away.
    public bool IsKnownDanger => IsRevealed && Preview.isEnemy;

    public bool IsSealed => roomAnchor ? roomAnchor.IsSealed :
                            entry != null && entry.unlockedBy != CellContent.Open
                            && !Colony.Instance.IsBossDefeated(entry.unlockedBy);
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

        isEnemy = entry.spawnPrefab && entry.spawnPrefab.GetComponent<Enemy>();
    }

    public void Reveal(TileContent entranceTarget = null)
    {
        if (!gameObject.activeSelf) return;
        bool firstReveal = !IsRevealed;
        IsRevealed = true;
        entrance = entranceTarget;
        RefreshLabel();
        if (firstReveal) Revealed?.Invoke(this);
    }

    private void RefreshLabel()
    {
        // Preview the room here, but leave spawning and rewards on its anchor.
        var source = Preview;
        if (source.entry == null)
        {
            RemoveLabel();
            return;
        }
        if (!label)
        {
            Bounds bounds = GetComponent<Collider>().bounds;
            var top = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            // The tile is stretched, so the label is placed next to it instead of inside it.
            label = Instantiate(labelPrefab, top, Quaternion.identity, transform.parent);
        }
        if (source.entry.entranceIcon)
            label.ShowEntrance(source.entry.entranceIcon);
        else
            label.Show(DisplayName, source.entry.color);
    }

    private void RemoveLabel()
    {
        if (!label) return;
        Destroy(label.gameObject);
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
