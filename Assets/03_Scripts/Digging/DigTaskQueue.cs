using System.Collections.Generic;
using UnityEngine;

// The tiles waiting to be dug, and which of them should get an ant next.
public class DigTaskQueue
{
    private const float RetryDelay = 0.5f;

    // A site stays here until it is dug out, so an interrupted job is given
    // to another idle ant.
    private readonly List<DigSite> sites = new List<DigSite>();
    public int Count => sites.Count;
    public DigSite this[int index] => sites[index];
    private readonly HashSet<DigSite> dragged = new();
    public bool HasDragSelection => dragged.Count > 0;
    public void MarkDragged(DigSite site) => dragged.Add(site);
    public void EndDragSelection() => dragged.Clear();
    private readonly Dictionary<DigSite, float> retryAt = new Dictionary<DigSite, float>();

    public void Add(DigSite site)
    {
        sites.Add(site);
        site.SetRequested(true);
    }

    public bool Remove(DigSite site)
    {
        if (!sites.Remove(site)) return false;

        dragged.Remove(site);
        retryAt.Remove(site);
        site.SetRequested(false);
        return true;
    }

    public void RemoveFinished()
    {
        for (int i = sites.Count - 1; i >= 0; --i)
        {
            var site = sites[i];
            if (site && site.Tile.CanBeDug) continue;

            if (site) site.SetRequested(false);
            dragged.Remove(site);
            retryAt.Remove(site);
            sites.RemoveAt(i);
        }
    }

    public bool HasOpenTask()
    {
        foreach (var site in sites)
            if (HasFreeEdge(site)) return true;
        return false;
    }

    // Spread workers across the requested tiles before filling extra edges.
    // Tiles with the same number of workers are served in request order.
    public DigSite FindNext()
    {
        DigSite next = null;
        foreach (var site in sites)
        {
            if (!HasFreeEdge(site) || IsWaitingForRetry(site)) continue;
            if (!next || site.AssignedCount < next.AssignedCount) next = site;
        }
        return next;
    }

    public void RetryLater(DigSite site) => retryAt[site] = Time.time + RetryDelay;
    public void ClearRetry(DigSite site) => retryAt.Remove(site);

    private static bool HasFreeEdge(DigSite site) => site.AssignedCount < DigSite.EdgeCount;

    private bool IsWaitingForRetry(DigSite site) =>
        retryAt.TryGetValue(site, out float time) && Time.time < time;
}
