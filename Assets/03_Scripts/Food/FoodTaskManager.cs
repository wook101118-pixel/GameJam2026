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
    private float gatherRadius;
    public bool WorkersGather { get; private set; } = true;
    public bool SurfaceGather { get; private set; } = true;
    public int SurfaceWorkers { get; private set; }

    private void Awake()
    {
        rts = GetComponent<RTSController>();
        digging = GetComponent<AntTaskManager>();
        var map = FindAnyObjectByType<UndergroundHexMap>();
        gatherRadius = map ? map.Spacing * 2.5f : 20f;
    }

    public void SetWorkersGather(bool enabled)
    {
        WorkersGather = enabled;
        nextTryTime = 0f;
        if (enabled) return;
        foreach (var unit in rts.UnitList)
            if (unit is AntController && unit.TryGetComponent(out AntCarrier carrier)) carrier.CancelPickup();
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
        foreach (var unit in rts.UnitList)
        {
            if (unit is not AntController worker || !worker.TryGetComponent(out AntCarrier carrier)) continue;
            if (carrier.IsSurfaceTrip) SurfaceWorkers++;
            if (worker.CanDig && SurfaceWorld.IsAbove(worker.transform.position) && (!SurfaceGather || !WorkersGather))
                worker.MoveTo(SurfaceWorld.Instance.UndergroundEntrance);
        }

        // One ant per frame is enough, and limits path searches.
        foreach (var pile in FoodPile.Active)
            if (!SurfaceWorld.IsAbove(pile.transform.position) && pile.HasFreeFood && HasSpaceFor(pile.Type) && TrySendAntTo(pile)) return;
        foreach (var pile in FoodPile.Active)
            if (SurfaceWorld.IsAbove(pile.transform.position) && pile.HasFreeFood && HasSpaceFor(pile.Type) && TrySendAntTo(pile)) return;

        nextTryTime = Time.time + RetryDelay;
    }

    private bool TrySendAntTo(FoodPile pile)
    {
        AntCarrier nearest = null;
        float nearestDistance = float.PositiveInfinity;
        bool above = SurfaceWorld.IsAbove(pile.transform.position);
        // Leave the other workers available for excavation and local food.
        bool allowWorker = WorkersGather && (!above || (SurfaceGather && SurfaceWorkers == 0 &&
            (!digging || !digging.DiggingEnabled || digging.PendingCount == 0)));

        foreach (var unit in rts.UnitList)
        {
            if (unit is SoldierController soldier)
            {
                if (!soldier.CanGather ||
                    (soldier.Group.Marker.Value - pile.transform.position).sqrMagnitude > gatherRadius * gatherRadius)
                    continue;
                if (!unit.TryGetComponent<AntCarrier>(out _)) unit.gameObject.AddComponent<AntCarrier>();
            }
            else if (!allowWorker) continue;
            if (!unit.TryGetComponent(out AntCarrier carrier) || !carrier.IsFree) continue;

            Vector3 position = unit.transform.position;
            float distance = (position - pile.transform.position).sqrMagnitude;
            if (above && !SurfaceWorld.IsAbove(position))
                distance = (position - SurfaceWorld.Instance.UndergroundEntrance).sqrMagnitude + gatherRadius * gatherRadius;
            if (distance >= nearestDistance) continue;
            nearest = carrier;
            nearestDistance = distance;
        }
        return nearest && nearest.TryCarry(pile);
    }

    private static bool HasSpaceFor(ResourceType type) =>
        ResourceManager.Instance.GetResource(type) < ResourceManager.Instance.GetMaxResource(type);
}
