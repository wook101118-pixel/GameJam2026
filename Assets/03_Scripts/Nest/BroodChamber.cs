using System.Collections.Generic;
using UnityEngine;

// Keeps a fixed number of ants alive. Dead ones are hatched again for food.
public class BroodChamber : MonoBehaviour
{
    [SerializeField]
    private AntData kind;
    [SerializeField, Min(1)]
    private int capacity = 2;
    [SerializeField, Tooltip("The queen's own workers are free, so the colony can never get stuck")]
    private bool isFree;
    [SerializeField]
    private bool startsFull;
    [SerializeField, Min(0f)]
    private float spawnDistance = 2f;
    [SerializeField, Tooltip("Optional")]
    private ContentLabel label;
    [SerializeField, Tooltip("Optional egg displayed while hatching")]
    private Animator egg;
    private bool wiggling;

    private readonly List<UnitController> ants = new List<UnitController>();
    private RTSController rts;
    private float elapsed;
    private bool  isPaid;

    public AntData Kind => kind;
    public bool IsHatching => isPaid;
    public int Capacity => capacity;
    public int HatchPercent => isPaid ? Mathf.FloorToInt(100f * elapsed / kind.HatchSeconds) : 0;
    private string lastStatus;
    private int lastCount = -1;
    // Set by ChamberBuilder for soldiers. Workers have no group.
    public AntGroup Group { get; set; }

    private void Start()
    {
        rts = FindAnyObjectByType<RTSController>();
        if (startsFull && !restored)
        {
            var map = FindAnyObjectByType<UndergroundHexMap>();
            int first = Random.Range(0, HexCoord.DirectionCount);
            for (int i = 0; i < capacity; i++)
            {
                // Spread the queen's starting workers across different open cells.
                int side = (first + i * HexCoord.DirectionCount / capacity) % HexCoord.DirectionCount;
                var cell = new HexCoord(0, 0).Neighbor(side);
                if (map && map.IsOpen(cell))
                    Hatch(map.CellToWorld(cell), map.Spacing * 0.22f);
                else Hatch(transform.position, spawnDistance);
            }
        }
        RefreshLabel("");
    }

    private void Update()
    {
        if (Time.timeScale == 0f || ants.Count >= capacity) return;
        if (!isPaid && Group != null && !Group.Reinforce)
        {
            RefreshLabel("부화 중지");
            return;
        }

        if (!isPaid)
        {
            isPaid = isFree || TryPay();
            if (!isPaid) return;
            if (egg)
            {
                egg.gameObject.SetActive(true);
                egg.Play("IDLE", 0, 0f);
                wiggling = false;
            }
            RefreshLabel(isFree || kind.ProteinCost > 0 ? "부화 중" : $"부화 중 · 당분 -{kind.SugarCost}");
        }

        elapsed += Time.deltaTime;
        if (egg && !wiggling && kind.HatchSeconds - elapsed <= 0.77f)
        {
            egg.Play("WIGGLE", 0, 0f);
            wiggling = true;
        }
        if (elapsed < kind.HatchSeconds) return;

        if (egg) egg.gameObject.SetActive(false);
        elapsed = 0f;
        isPaid  = false;
        Hatch(transform.position, spawnDistance);
        RefreshLabel("");
    }

    private bool TryPay()
    {
        ResourceManager food = ResourceManager.Instance;
        bool hasSugar   = food.CanUseResource(ResourceType.Sugar, kind.SugarCost);
        bool hasProtein = food.CanUseResource(ResourceType.Protein, kind.ProteinCost);
        if (!hasSugar || !hasProtein)
        {
            RefreshLabel(hasSugar ? "단백질 부족" : "당분 부족");
            return false;
        }

        food.UseResource(ResourceType.Sugar, kind.SugarCost);
        food.UseResource(ResourceType.Protein, kind.ProteinCost);
        return true;
    }

    private void Hatch(Vector3 center, float radius)
    {
        UnitController ant = Hatchery.Hatch(kind, center, radius, rts);
        Track(ant);
    }

    private bool restored;
    internal IReadOnlyList<UnitController> Children => ants;
    internal float PaidTime => isPaid ? elapsed : -1f;
    internal void RestoreHatch(float paidTime)
    {
        restored = true;
        isPaid = paidTime >= 0f;
        elapsed = Mathf.Max(0, paidTime);
        if (egg) egg.gameObject.SetActive(isPaid);
    }

    internal void Track(UnitController ant)
    {
        ants.Add(ant);
        ant.Health.Died += () =>
        {
            ants.Remove(ant);
            RefreshLabel("");
        };
        Group?.Add(ant);
    }

    private void RefreshLabel(string status)
    {
        if (lastStatus == status && lastCount == ants.Count) return;
        lastStatus = status;
        lastCount = ants.Count;
        if (label) label.Show($"{kind.DisplayName} {ants.Count}/{capacity}\n{status}", Color.white);
    }
}
