using UnityEngine;

// The queen hatches a few soldiers for free when the colony can neither fight nor pay for a soldier.
public class EmergencyHatching : MonoBehaviour
{
    [SerializeField]
    private AntData kind;
    [SerializeField, Min(1), Tooltip("Starts when there are fewer fighters, and fills up to this number")]
    private int minFighters = 2;
    [SerializeField, Min(0.1f)]
    private float hatchSeconds = 15f;
    [SerializeField, Min(0f)]
    private float spawnDistance = 4f;

    private RTSController rts;
    private bool  hasHarvested;
    private int   eggs;
    private float elapsed;

    private void Start() => rts = FindAnyObjectByType<RTSController>();

    private void Update()
    {
        if (eggs > 0)
        {
            elapsed += Time.deltaTime;
            if (elapsed >= hatchSeconds) HatchEggs();
            return;
        }

        int sugar = ResourceManager.Instance.GetResource(ResourceType.Sugar);
        // The colony starts without sugar. That is not an emergency yet.
        if (sugar > 0) hasHarvested = true;
        if (!hasHarvested || sugar >= kind.SugarCost) return;

        int missing = minFighters - CountFighters();
        if (missing > 0) LayEggs(missing);
    }

    private void LayEggs(int count)
    {
        eggs    = count;
        elapsed = 0f;
        Colony.Instance.Announce($"긴급 부화: {hatchSeconds:0}초 뒤 {kind.DisplayName} {eggs}마리 부화");
    }

    private void HatchEggs()
    {
        var builder = rts.GetComponent<ChamberBuilder>();
        for (; eggs > 0; eggs--)
        {
            var ant = Hatchery.Hatch(kind, transform.position, spawnDistance, rts);
            if (builder && ant is SoldierController soldier) builder.JoinReserve(soldier);
        }
    }

    // Also counts the ones that are paid for and still hatching.
    private int CountFighters()
    {
        int count = 0;
        foreach (var unit in rts.UnitList)
            if (unit is SoldierController) count++;
        foreach (var chamber in FindObjectsByType<BroodChamber>())
            if (chamber.IsHatching && chamber.Kind.UnitPrefab is SoldierController) count++;
        return count;
    }
}
