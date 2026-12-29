using UnityEngine;

// Sends idle workers to food piles. It runs before AntTaskManager, so food comes before digging.
[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(RTSController))]
public class FoodTaskManager : MonoBehaviour
{
    private const float RetryDelay = 0.5f;

    private RTSController rts;
    private float nextTryTime;

    private void Awake() => rts = GetComponent<RTSController>();

    private void LateUpdate()
    {
        if (Time.time < nextTryTime) return;

        // One ant per frame is enough, and limits path searches.
        foreach (var pile in FoodPile.Active)
            if (pile.HasFreeFood && HasSpaceFor(pile.Type) && TrySendAntTo(pile)) return;

        nextTryTime = Time.time + RetryDelay;
    }

    private bool TrySendAntTo(FoodPile pile)
    {
        AntCarrier nearest = null;
        float nearestDistance = float.PositiveInfinity;

        foreach (var unit in rts.UnitList)
        {
            if (!unit.TryGetComponent(out AntCarrier carrier) || !carrier.IsFree) continue;

            float distance = (unit.transform.position - pile.transform.position).sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearest = carrier;
            nearestDistance = distance;
        }
        return nearest && nearest.TryCarry(pile);
    }

    private static bool HasSpaceFor(ResourceType type) =>
        ResourceManager.Instance.GetResource(type) < ResourceManager.Instance.GetMaxResource(type);
}
