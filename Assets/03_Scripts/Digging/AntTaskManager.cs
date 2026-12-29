using System.Collections.Generic;
using UnityEngine;

// Entry point for digging: takes requests and sends idle ants to them.
[RequireComponent(typeof(RTSController))]
public class AntTaskManager : MonoBehaviour
{
    private readonly DigTaskQueue queue = new DigTaskQueue();

    private RTSController rts;
    private DigPathFinder pathFinder;
    private DigAssigner assigner;
    private readonly List<DigSite> candidates = new(5);
    public int PendingCount => queue.Count;

    private void Awake()
    {
        rts = GetComponent<RTSController>();
        pathFinder = new DigPathFinder();
        assigner = new DigAssigner(pathFinder);
    }

    public bool IsRequested(HexTile tile) => tile.GetComponent<DigSite>().IsRequested;

    private readonly HashSet<DigSite> selection = new();

    public void ClickDig(HexTile tile)
    {
        if (!isActiveAndEnabled || !tile || !tile.CanBeDug) return;
        if (IsRequested(tile)) CancelDig(tile);
        else RequestDig(tile);
    }

    public void DragDig(HashSet<HexTile> tiles, bool shift)
    {
        foreach (var tile in tiles)
            if (tile && !tile.GetComponent<TileContent>().IsKnownDanger) Include(tile);
        ApplySelection(shift);
    }

    private void Include(HexTile tile)
    {
        if (!isActiveAndEnabled || !tile || !tile.CanBeDug) return;
        RequestDig(tile);
        var site = tile.GetComponent<DigSite>();
        if (site.IsRequested) selection.Add(site);
    }

    private void ApplySelection(bool additive)
    {
        // Keep workers on the intersection. A rejected or empty selection changes nothing.
        if (!additive && selection.Count > 0)
        {
            queue.RemoveFinished();
            for (int i = queue.Count - 1; i >= 0; i--)
                if (!selection.Contains(queue[i])) TryCancel(queue[i]);
        }
        selection.Clear();
    }

    public void CancelDig(HexTile tile) => TryCancel(tile.GetComponent<DigSite>());

    // Tiles keep the damage already done to them.
    public void CancelAllDigs()
    {
        queue.RemoveFinished();
        for (int i = queue.Count - 1; i >= 0; i--) TryCancel(queue[i]);
    }

    public void RequestDig(HexTile tile)
    {
        if (!isActiveAndEnabled || !tile || !tile.CanBeDug || IsRequested(tile)) return;

        var site = tile.GetComponent<DigSite>();
        var content = tile.GetComponent<TileContent>();
        if (content.IsSealed)
        {
            Colony.Instance.Announce(content.SealedMessage);
            return;
        }

        queue.Add(site);
        if (content.IsRevealed) return;
        // The tile may turn out to be dangerous when a tunnel reaches it.
        content.Revealed -= StopIfDangerous;
        content.Revealed += StopIfDangerous;
    }

    private bool TryCancel(DigSite site)
    {
        if (!queue.Remove(site)) return false;

        assigner.ReleaseWorkers(site);
        return true;
    }

    private void StopIfDangerous(TileContent content)
    {
        content.Revealed -= StopIfDangerous;
        if (content.IsKnownDanger && TryCancel(content.GetComponent<DigSite>()))
            Colony.Instance.Announce($"{content.DisplayName} 발견! 굴착을 멈췄습니다");
    }

    public int ReachableEdgeMask(DigSite site) => pathFinder.ReachableEdgeMask(site, rts.UnitList);

    private void LateUpdate()
    {
        if (!rts.isActiveAndEnabled || Time.timeScale == 0f) return;

        queue.RemoveFinished();
        if (queue.Count == 0 || !assigner.HasIdleAnt(rts.UnitList)) return;
        queue.CollectCandidates(rts.UnitList, candidates);
        assigner.Assign(candidates, rts.UnitList, queue);
    }
}
