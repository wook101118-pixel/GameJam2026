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
        while (startsFull && ants.Count < capacity) Hatch();
        RefreshLabel("");
    }

    private void Update()
    {
        if (ants.Count >= capacity) return;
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
            RefreshLabel("부화 중");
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
        Hatch();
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

    private void Hatch()
    {
        UnitController ant = Hatchery.Hatch(kind, transform.position, spawnDistance, rts);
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
