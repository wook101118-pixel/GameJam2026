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
    private TileContent firstHunt;
    private Health prey;
    private RTSController controls;
    private Colony colony;
    private bool isCompleted;
    public bool IsCompleted => isCompleted;

    public int Area => map.OpenCellCount;
    public int TargetArea => targetArea;
    public int BossCount => bosses.Length;
    public int DefeatedBosses { get; private set; }

    // Early objectives in progressive maps are hints, never extra victory conditions.
    public TileContent NextTarget { get; private set; }
    // 0 once the target is dug out.
    public int StepsToTarget { get; private set; }

    public event Action Changed;
    public event Action Completed;

    private void Start()
    {
        colony = Colony.Instance;
        firstMushroom = map.FindTile(CellContent.FirstMushroom);
        if (map.ProgressiveMap)
        {
            controls = FindAnyObjectByType<RTSController>();
            controls.UnitsChanged += OnUnitsChanged;
            // The closest trilobite is a safe source of protein before the first boss.
            int nearest = int.MaxValue;
            foreach (var (cell, tile) in map.Tiles)
            {
                if (tile.Content != CellContent.Trilobite || cell.DistanceFromCenter >= nearest) continue;
                firstHunt = tile;
                nearest = cell.DistanceFromCenter;
            }
        }
        map.CellOpened += Refresh;
        colony.BossDefeated += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (controls) controls.UnitsChanged -= OnUnitsChanged;
        if (map) map.CellOpened -= Refresh;
        if (colony) colony.BossDefeated -= Refresh;
        if (prey) prey.Died -= Refresh;
    }

    private void OnUnitsChanged()
    {
        if (firstMushroom && NextTarget == firstMushroom && StepsToTarget == 0) Refresh();
    }

    private void Refresh()
    {
        DefeatedBosses = Array.FindAll(bosses, colony.IsBossDefeated).Length;
        NextTarget     = FindNextTarget();
        StepsToTarget  = NextTarget ? StepsTo(NextTarget) : 0;
        Changed?.Invoke();

        if (isCompleted || Area < targetArea || DefeatedBosses < bosses.Length) return;
        isCompleted = true;
        Completed?.Invoke();
    }

    private TileContent FindNextTarget()
    {
        if (firstMushroom && !map.IsOpen(map.WorldToCell(firstMushroom.transform.position))) return firstMushroom;

        if (controls && DefeatedBosses == 0)
        {
            if (firstMushroom && !controls.UnitList.Exists(unit => unit is SoldierController))
                return firstMushroom;
            if (firstHunt && HuntPending()) return firstHunt;
        }

        foreach (var boss in bosses)
            if (!colony.IsBossDefeated(boss)) return map.FindTile(boss);
        return null;
    }

    private bool HuntPending()
    {
        var cell = map.WorldToCell(firstHunt.transform.position);
        if (!map.IsOpen(cell)) return true;
        if (prey && prey.IsAlive) return true;

        // Opening the room spawns a passive animal. Keep the goal until it dies.
        foreach (var hp in Health.Active)
        {
            if (!hp.IsAlive || !hp.TryGetComponent(out Enemy enemy) || enemy.Data.Content != firstHunt.Content)
                continue;
            if (map.WorldToCell(hp.transform.position) != cell) continue;
            prey = hp;
            prey.Died += Refresh;
            return true;
        }
        firstHunt = null;
        return false;
    }

    private int StepsTo(TileContent tile) => map.CountStepsTo(map.WorldToCell(tile.transform.position));
}
