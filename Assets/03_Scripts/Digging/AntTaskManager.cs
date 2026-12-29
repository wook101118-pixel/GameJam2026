using UnityEngine;

// Entry point for digging: takes requests and sends idle ants to them.
[RequireComponent(typeof(RTSController))]
public class AntTaskManager : MonoBehaviour
{
    private readonly DigTaskQueue queue = new DigTaskQueue();

    private RTSController rts;
    private DigPathFinder pathFinder;
    private DigAssigner assigner;
    public bool DiggingEnabled { get; private set; } = true;
    public int PendingCount => queue.Count;

    public void SetDigging(bool enabled)
    {
        DiggingEnabled = enabled;
        if (enabled) return;
        foreach (var unit in rts.UnitList)
            if (unit is AntController worker) worker.CancelDig();
    }

    private void Awake()
    {
        rts = GetComponent<RTSController>();
        pathFinder = new DigPathFinder();
        assigner = new DigAssigner(pathFinder);
    }

    public bool IsRequested(HexTile tile) => tile.GetComponent<DigSite>().IsRequested;

    public void RequestDragged(HexTile tile)
    {
        RequestDig(tile);
        if (tile && IsRequested(tile)) queue.MarkDragged(tile.GetComponent<DigSite>());
    }

    public void ClickDig(HexTile tile, bool shift)
    {
        if (!isActiveAndEnabled || !tile || !tile.CanBeDug) return;
        queue.RemoveFinished();
        if (shift || !queue.HasDragSelection)
        {
            if (IsRequested(tile)) CancelDig(tile);
            else RequestDig(tile);
            return;
        }

        // Keep the clicked site's workers, and preserve all orders if the new tile is sealed.
        RequestDig(tile);
        var keep = tile.GetComponent<DigSite>();
        if (!keep.IsRequested) return;
        for (int i = queue.Count - 1; i >= 0; i--)
            if (queue[i] != keep) TryCancel(queue[i]);
        queue.EndDragSelection();
    }

    public void CancelDig(HexTile tile) => TryCancel(tile.GetComponent<DigSite>());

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
        if (!DiggingEnabled) return;
        if (!queue.HasOpenTask()) assigner.ForgetReleasedWorkers();

        // Limit path searches to one tile per frame, even for a large selection.
        var site = queue.FindNext();
        if (!site || !assigner.HasIdleAnt(rts.UnitList)) return;

        if (assigner.TryAssign(site, rts.UnitList)) queue.ClearRetry(site);
        else queue.RetryLater(site);
    }
}
