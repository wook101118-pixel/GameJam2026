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
    private float surfaceDetour;
    public bool SurfaceGather { get; private set; } = true;
    public int SurfaceWorkers { get; private set; }

    private void Awake()
    {
        rts = GetComponent<RTSController>();
        digging = GetComponent<AntTaskManager>();
        var map = FindAnyObjectByType<UndergroundHexMap>();
        surfaceDetour = map ? map.Spacing * 2.5f : 20f;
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
            if (worker.CanDig && SurfaceWorld.IsAbove(worker.transform.position) && !SurfaceGather)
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
        if (above && (!SurfaceGather || SurfaceWorkers > 0 || (digging && digging.PendingCount > 0))) return false;

        foreach (var unit in rts.UnitList)
        {
            if (!unit.TryGetComponent(out AntCarrier carrier) || !carrier.IsFree) continue;

            Vector3 position = unit.transform.position;
            float distance = (position - pile.transform.position).sqrMagnitude;
            if (above && !SurfaceWorld.IsAbove(position))
                distance = (position - SurfaceWorld.Instance.UndergroundEntrance).sqrMagnitude + surfaceDetour * surfaceDetour;
            if (distance >= nearestDistance) continue;
            nearest = carrier;
            nearestDistance = distance;
        }
        return nearest && nearest.TryCarry(pile);
    }

    private static bool HasSpaceFor(ResourceType type) =>
        ResourceManager.Instance.GetResource(type) < ResourceManager.Instance.GetMaxResource(type);
}
