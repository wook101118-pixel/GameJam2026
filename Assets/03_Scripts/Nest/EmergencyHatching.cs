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
    private ResourceManager food;
    private ChamberBuilder builder;
    private bool  hasHarvested;
    private int   eggs;
    private float elapsed;

    public bool HasHarvested => hasHarvested;
    public int PendingSoldiers => eggs;
    public event System.Action EggsLaid;

    private void Start()
    {
        rts = FindAnyObjectByType<RTSController>();
        builder = rts.GetComponent<ChamberBuilder>();
        food = ResourceManager.Instance;
        hasHarvested |= food.GetResource(ResourceType.Sugar) > 0;
        food.OnResourceChanged += ObserveHarvest;
    }

    private void OnDestroy()
    {
        if (food) food.OnResourceChanged -= ObserveHarvest;
    }

    // A chamber can spend the whole delivery before the queen's next Update.
    private void ObserveHarvest(ResourceType type, int amount, int max)
    {
        if (type == ResourceType.Sugar && amount > 0) hasHarvested = true;
    }

    internal void Capture(ColonySnapshot snapshot)
    {
        snapshot.hasHarvested = hasHarvested;
        snapshot.emergencyEggs = eggs;
        snapshot.emergencyElapsed = elapsed;
    }

    internal void Restore(ColonySnapshot snapshot)
    {
        eggs = Mathf.Clamp(snapshot.emergencyEggs, 0, minFighters);
        elapsed = Mathf.Clamp(snapshot.emergencyElapsed, 0, hatchSeconds);
        hasHarvested = snapshot.hasHarvested || eggs > 0;
        // Older saves can already have spent the first delivery on a paid brood.
        if (!hasHarvested)
            hasHarvested = snapshot.broods.Exists(b => b.point.Cell.DistanceFromCenter > 0 && b.paidTime >= 0)
                || snapshot.ants.Exists(a => a.brood >= 0 && snapshot.broods[a.brood].point.Cell.DistanceFromCenter > 0);
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        if (eggs > 0)
        {
            elapsed += Time.deltaTime;
            if (elapsed >= hatchSeconds) HatchEggs();
            return;
        }

        if (!hasHarvested || food.CanUseResource(ResourceType.Sugar, kind.SugarCost)) return;

        int missing = minFighters - CountFighters();
        if (missing > 0) LayEggs(missing);
    }

    private void LayEggs(int count)
    {
        eggs    = count;
        elapsed = 0f;
        EggsLaid?.Invoke();
        Colony.Instance.Announce($"긴급 부화: {hatchSeconds:0}초 뒤 {kind.DisplayName} {eggs}마리 부화");
    }

    private void HatchEggs()
    {
        // Soldiers may already have been paid for during the countdown.
        eggs = Mathf.Clamp(minFighters - CountFighters(), 0, eggs);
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
        if (builder && count < minFighters)
            foreach (var room in builder.Chambers)
                if (room.TryGetComponent(out BroodChamber chamber) && chamber.IsHatching &&
                    chamber.Kind.UnitPrefab is SoldierController) count++;
        return count;
    }
}
