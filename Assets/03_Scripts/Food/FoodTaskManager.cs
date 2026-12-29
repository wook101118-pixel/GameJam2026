using System.Collections.Generic;
using UnityEngine;

// Sends idle workers to food piles. It runs before AntTaskManager, so food comes before digging.
[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(RTSController))]
public class FoodTaskManager : MonoBehaviour
{
    private const float RetryDelay = 0.5f;

    private RTSController rts;
    private AntTaskManager digging;
    private float nextTryTime;
    private readonly Dictionary<ResourceType, int> incoming = new();
    private readonly List<AntCarrier> idle = new();
    public bool SurfaceGather { get; private set; } = true;
    public int SurfaceWorkers { get; private set; }

    private void Awake()
    {
        rts = GetComponent<RTSController>();
        digging = GetComponent<AntTaskManager>();
    }

    public void SetSurfaceGather(bool enabled)
    {
        SurfaceGather = enabled;
        nextTryTime = 0f;
        if (enabled) return;
        foreach (var unit in rts.UnitList)
            if (unit is AntController && unit.TryGetComponent(out AntCarrier carrier) && carrier.IsSurfaceTrip)
                carrier.CancelPickup();
    }

    private void LateUpdate()
    {
        if (!rts.isActiveAndEnabled || Time.timeScale == 0f || Time.time < nextTryTime) return;

        SurfaceWorkers = 0;
        incoming.Clear();
        idle.Clear();
        foreach (var unit in rts.UnitList)
        {
            if (unit is not AntController worker || !worker.TryGetComponent(out AntCarrier carrier)) continue;
            if (carrier.IsSurfaceTrip) SurfaceWorkers++;
            incoming.TryGetValue(carrier.CargoType, out int count);
            incoming[carrier.CargoType] = count + carrier.ReservedAmount;
            if (worker.CanDig && SurfaceWorld.IsAbove(worker.transform.position) && !SurfaceGather)
                worker.MoveTo(SurfaceWorld.Instance.UndergroundEntrance);
            else if (carrier.IsFree) idle.Add(carrier);
        }

        if (idle.Count > 0 && TryDispatch(false)) return;
        if (SurfaceGather && SurfaceWorkers == 0 && idle.Count > 0 &&
            (idle.Count > 1 || !digging || digging.PendingCount == 0) && TryDispatch(true)) return;
        nextTryTime = Time.time + RetryDelay;
    }

    private bool TryDispatch(bool above)
    {
        AntCarrier chosen = null;
        FoodPile target = null;
        float shortest = float.PositiveInfinity;
        int available = 0;
        var resources = ResourceManager.Instance;
        foreach (var pile in FoodPile.Active)
        {
            if (!pile || !pile.HasFreeFood || SurfaceWorld.IsAbove(pile.transform.position) != above) continue;
            incoming.TryGetValue(pile.Type, out int reserved);
            int max = resources.GetMaxResource(pile.Type);
            int space = max < 0 ? int.MaxValue : max - resources.GetResource(pile.Type) - reserved;
            if (space <= 0) continue;
            foreach (var carrier in idle)
            {
                if (!carrier.TryMeasure(pile, out float distance) || distance >= shortest) continue;
                shortest = distance;
                chosen = carrier;
                target = pile;
                available = space;
            }
        }
        return chosen && chosen.TryCarry(target, available);
    }
}
