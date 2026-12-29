using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// An attack that a boss repeats. It marks the cells first, so that the player can move away.
[RequireComponent(typeof(Health), typeof(Fighter), typeof(NavMeshAgent))]
public abstract class BossSkill : MonoBehaviour
{
    private const float RetryDelay = 0.5f;

    [SerializeField, Min(0.1f), Tooltip("Seconds between two uses")]
    private float cooldown = 6f;
    [SerializeField, Min(0.1f), Tooltip("Seconds between the warning and the hit")]
    private float warningTime = 2f;
    [SerializeField, Min(1f), Tooltip("Only ants this close are considered")]
    private float range = 34f;
    [SerializeField]
    private CellWarning warningPrefab;
    [SerializeField]
    private string warningMessage;
    [SerializeField, Tooltip("Shown on those who cannot move")]
    protected GameObject stunEffect;

    private readonly List<CellWarning> warnings = new List<CellWarning>();

    protected Health Health { get; private set; }
    protected Fighter Fighter { get; private set; }
    protected NavMeshAgent Agent { get; private set; }
    protected UndergroundHexMap Map { get; private set; }

    private void Awake()
    {
        Health  = GetComponent<Health>();
        Fighter = GetComponent<Fighter>();
        Agent   = GetComponent<NavMeshAgent>();
        Map     = FindAnyObjectByType<UndergroundHexMap>();
    }

    private IEnumerator Start()
    {
        while (true)
        {
            yield return new WaitForSeconds(cooldown);

            List<HexCoord> cells = ChooseCells();
            while (cells.Count == 0)
            {
                yield return new WaitForSeconds(RetryDelay);
                cells = ChooseCells();
            }

            Colony.Instance.Announce(warningMessage);
            foreach (var cell in cells) warnings.Add(warningPrefab.Show(Map.CellToWorld(cell), warningTime));
            OnWarning(cells);
            yield return new WaitForSeconds(warningTime);
            warnings.Clear();

            yield return Hit(cells);
        }
    }

    // A dead boss does not finish its attack.
    private void OnDestroy()
    {
        foreach (var warning in warnings)
            if (warning) Destroy(warning.gameObject);
    }

    // Empty when there is nothing to attack right now.
    protected abstract List<HexCoord> ChooseCells();
    protected virtual void OnWarning(List<HexCoord> cells) { }
    protected abstract IEnumerator Hit(List<HexCoord> cells);

    // The queen is not included.
    protected List<Health> FindAnts()
    {
        var ants = new List<Health>();
        foreach (var other in Health.Active)
            if (other.IsAlive && other.TryGetComponent<UnitController>(out _)
                && Vector3.Distance(other.transform.position, transform.position) <= range) ants.Add(other);
        return ants;
    }

    protected HexCoord CellOf(Component other) => Map.WorldToCell(other.transform.position);
}
