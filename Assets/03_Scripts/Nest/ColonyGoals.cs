using System;
using UnityEngine;

// What the player has to do to win, and where to go next.
public class ColonyGoals : MonoBehaviour
{
    [SerializeField]
    private UndergroundHexMap map;
    [SerializeField, Min(1), Tooltip("Open cells, including the start area")]
    private int targetArea = 60;
    [SerializeField, Tooltip("All of them must be defeated. The next one is shown to the player")]
    private CellContent[] bosses = { CellContent.GiantCentipede, CellContent.CaveSpider, CellContent.ArmoredBeetle };

    private TileContent firstMushroom;
    private bool isCompleted;
    public bool IsCompleted => isCompleted;

    public int Area => map.OpenCellCount;
    public int TargetArea => targetArea;
    public int BossCount => bosses.Length;
    public int DefeatedBosses { get; private set; }

    // Null once every boss is defeated.
    public TileContent NextTarget { get; private set; }
    // 0 once the target is dug out.
    public int StepsToTarget { get; private set; }

    public event Action Changed;
    public event Action Completed;

    private void Start()
    {
        firstMushroom = map.FindTile(CellContent.FirstMushroom);
        map.CellOpened                += Refresh;
        Colony.Instance.BossDefeated  += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        DefeatedBosses = Array.FindAll(bosses, Colony.Instance.IsBossDefeated).Length;
        NextTarget     = FindNextTarget();
        StepsToTarget  = NextTarget ? StepsTo(NextTarget) : 0;
        Changed?.Invoke();

        if (isCompleted || Area < targetArea || DefeatedBosses < bosses.Length) return;
        isCompleted = true;
        Completed?.Invoke();
    }

    private TileContent FindNextTarget()
    {
        if (firstMushroom && StepsTo(firstMushroom) > 0) return firstMushroom;

        foreach (var boss in bosses)
            if (!Colony.Instance.IsBossDefeated(boss)) return map.FindTile(boss);
        return null;
    }

    private int StepsTo(TileContent tile) => map.CountStepsTo(map.WorldToCell(tile.transform.position));
}
