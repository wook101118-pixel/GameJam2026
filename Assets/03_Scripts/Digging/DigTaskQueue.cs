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

    // Shortlist nearby sites before doing the more expensive tunnel path checks.
    public void CollectCandidates(List<UnitController> units, List<DigSite> result)
    {
        result.Clear();
        int budget = distances.Length;
        int fewest = DigSite.WorkerLimit;
        foreach (var site in sites)
        {
            if (site.AssignedCount >= DigSite.WorkerLimit || site.AssignedCount > fewest || IsWaitingForRetry(site)) continue;
            if (site.AssignedCount < fewest)
            {
                result.Clear();
                fewest = site.AssignedCount;
            }
            float distance = float.PositiveInfinity;
            foreach (var unit in units)
                if (unit is AntController ant && ant.CanDig)
                    distance = Mathf.Min(distance, (ant.transform.position - site.transform.position).sqrMagnitude);
            int index = result.Count;
            while (index > 0 && distances[index - 1] > distance) index--;
            if (index >= budget) continue;
            result.Insert(index, site);
            if (result.Count > budget) result.RemoveAt(budget);
            for (int i = result.Count - 1; i > index; i--) distances[i] = distances[i - 1];
            distances[index] = distance;
        }
    }

    private readonly float[] distances = new float[4];

    public void RetryLater(DigSite site) => retryAt[site] = Time.time + RetryDelay;
    public void ClearRetry(DigSite site) => retryAt.Remove(site);

    private bool IsWaitingForRetry(DigSite site) =>
        retryAt.TryGetValue(site, out float time) && Time.time < time;
}
