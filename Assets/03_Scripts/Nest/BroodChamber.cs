using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Keeps a fixed number of ants alive. Dead ones are hatched again for sugar.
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

    private readonly List<UnitController> ants = new List<UnitController>();
    private RTSController rts;
    private float elapsed;
    private bool  isPaid;

    public AntData Kind => kind;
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

        if (!isPaid)
        {
            isPaid = isFree || ResourceManager.Instance.UseResource(ResourceType.Sugar, kind.SugarCost);
            RefreshLabel(isPaid ? "부화 중" : "당분 부족");
            if (!isPaid) return;
        }

        elapsed += Time.deltaTime;
        if (elapsed < kind.HatchSeconds) return;

        elapsed = 0f;
        isPaid  = false;
        Hatch();
        RefreshLabel("");
    }

    private void Hatch()
    {
        Vector2 side = Random.insideUnitCircle.normalized * spawnDistance;
        Vector3 point = transform.position + new Vector3(side.x, 0f, side.y);
        if (NavMesh.SamplePosition(point, out var hit, 5f, NavMesh.AllAreas)) point = hit.position;

        UnitController ant = Instantiate(kind.UnitPrefab, point, Quaternion.identity);
        ant.Strengthen(Colony.Instance.StrengthOf(kind));
        ants.Add(ant);
        ant.Health.Died += () =>
        {
            ants.Remove(ant);
            RefreshLabel("");
        };

        rts.AddUnit(ant);
        Group?.Add(ant);
    }

    private void RefreshLabel(string status)
    {
        if (label) label.Show($"{kind.DisplayName} {ants.Count}/{capacity}\n{status}", Color.white);
    }
}
