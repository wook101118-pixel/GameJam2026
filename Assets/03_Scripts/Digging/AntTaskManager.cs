using UnityEngine;

// Entry point for digging: takes requests and sends idle ants to them.
[RequireComponent(typeof(RTSController))]
public class AntTaskManager : MonoBehaviour
{
    private readonly DigTaskQueue queue = new DigTaskQueue();

    private RTSController rts;
    private DigPathFinder pathFinder;
    private DigAssigner assigner;

    private void Awake()
    {
        rts = GetComponent<RTSController>();
        pathFinder = new DigPathFinder();
        assigner = new DigAssigner(pathFinder);
    }

    // Requesting the same tile again cancels it.
    public void RequestDig(HexTile tile)
    {
        if (!isActiveAndEnabled || !tile || !tile.CanBeDug) return;

        var site = tile.GetComponent<DigSite>();
        if (TryCancel(site)) return;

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

    public int CountReachableEdges(DigSite site) => pathFinder.CountReachableEdges(site, rts.UnitList);

    private void LateUpdate()
    {
        if (!rts.isActiveAndEnabled) return;

        queue.RemoveFinished();
        if (!queue.HasOpenTask()) assigner.ForgetReleasedWorkers();

        // Limit path searches to one tile per frame, even for a large selection.
        var site = queue.FindNext();
        if (!site || !assigner.HasIdleAnt(rts.UnitList)) return;

        if (assigner.TryAssign(site, rts.UnitList)) queue.ClearRetry(site);
        else queue.RetryLater(site);
    }
}
