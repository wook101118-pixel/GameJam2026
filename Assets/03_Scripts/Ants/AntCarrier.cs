using UnityEngine;
using UnityEngine.AI;

// Workers and assigned soldiers deliver food to the nearest store.
[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class AntCarrier : MonoBehaviour
{
    private const float PileReach = 2f;

    [SerializeField, Min(1)]
    private int capacity = 5;
    [SerializeField, Tooltip("Shown while the ant holds food")]
    private GameObject loadView;
    [SerializeField, Tooltip("Dropped when the ant cannot finish the trip")]
    private FoodPile pilePrefab;

    private AntController ant;
    private SoldierController soldier;
    private NavMeshAgent  agent;
    private NavMeshPath   path;

    private FoodPile     pile;
    private FoodStore    store;
    private ResourceType type;
    private int          amount; // Reserved in the pile first, then held by the ant
    private bool         isHolding;
    private SpriteRenderer loadIndicator;

    public bool IsFree => amount == 0 && (ant ? ant.CanDig : soldier && soldier.CanGather);
    public bool IsHolding => isHolding;
    public bool IsSurfaceTrip { get; private set; }

    private void Awake()
    {
        ant   = GetComponent<AntController>();
        soldier = GetComponent<SoldierController>();
        agent = GetComponent<NavMeshAgent>();
        path  = new NavMeshPath();
        if (loadView) loadView.SetActive(false);
        GetComponent<Health>().Died += GiveUp;
    }

    public bool TryCarry(FoodPile target)
    {
        if (!IsFree || !target || !target.HasFreeFood || !agent.CalculatePath(target.transform.position, path)) return false;
        if (path.status != NavMeshPathStatus.PathComplete) return false;

        if (!agent.SetPath(path)) return false;
        if (ant) ant.BeginCarry();
        else soldier.SetCarrying(true);
        pile   = target;
        if (!pilePrefab) pilePrefab = target.Source;
        type   = target.Type;
        amount = target.Reserve(capacity);
        IsSurfaceTrip = SurfaceWorld.IsAbove(target.transform.position);
        return true;
    }

    private void Update()
    {
        if (amount == 0) return;

        // The player or a new job took the ant away.
        if ((ant && ant.State != EAntState.Carry) || !agent.isActiveAndEnabled || !agent.isOnNavMesh) GiveUp();
        else if (isHolding)               BringToStore();
        else                              PickUp();
    }

    private void PickUp()
    {
        if (!pile)
        {
            Finish();
            return;
        }
        if (!Reached(pile.transform.position, PileReach)) return;

        pile.TakeReserved(amount);
        SetHolding(true);
        agent.ResetPath();
    }

    private void BringToStore()
    {
        if (!store)
        {
            Vector3 from = SurfaceWorld.IsAbove(transform.position)
                ? SurfaceWorld.Instance.UndergroundEntrance : transform.position;
            store = FoodStore.FindNearest(from, IsSurfaceTrip);
        }
        if (!store || !Reached(store.transform.position, store.Reach)) return;

        amount = store.Deposit(type, amount);
        if (amount > 0) GiveUp(); // The store is full.
        else            Finish();
    }

    public void CancelPickup()
    {
        if (!isHolding) GiveUp();
    }

    public void Interrupt() => GiveUp();

    private void GiveUp()
    {
        if (amount == 0) return;

        if (isHolding && pilePrefab)
            pilePrefab.Drop(type, amount, GetComponent<Health>().GroundPosition);
        else if (!isHolding && pile)
            pile.CancelReservation(amount);
        Finish();
    }

    private void Finish()
    {
        amount = 0;
        IsSurfaceTrip = false;
        pile   = null;
        store  = null;
        SetHolding(false);
        if (ant) ant.EndCarry();
        else if (soldier)
        {
            if (agent.isActiveAndEnabled && agent.isOnNavMesh) agent.ResetPath();
            soldier.SetCarrying(false);
        }
    }

    private void SetHolding(bool value)
    {
        isHolding = value;
        if (loadView) loadView.SetActive(value);
        if (value && !loadIndicator)
        {
            var settings = FindAnyObjectByType<UndergroundLighting>();
            if (settings && settings.ResourceOutlines)
            {
                Transform parent = loadView ? loadView.transform : transform;
                loadIndicator = WorldIndicators.Create(parent, WorldIndicators.Ring, Color.white, 2.8f);
                if (!loadView)
                {
                    loadIndicator.transform.localPosition = Vector3.up * 0.7f;
                    loadIndicator.transform.localScale = Vector3.one * (2f / transform.lossyScale.x);
                }
                loadIndicator.transform.localRotation = Quaternion.identity;
            }
        }
        if (loadIndicator) loadIndicator.enabled = value;
        if (value && loadIndicator)
            loadIndicator.color = type == ResourceType.Sugar ? new Color(1f, 0.86f, 0.35f) : new Color(1f, 0.48f, 0.38f);
    }

    private void LateUpdate()
    {
        if (isHolding && loadIndicator && Camera.main)
            loadIndicator.transform.rotation = Camera.main.transform.rotation;
    }

    private bool Reached(Vector3 goal, float distance)
    {
        Vector3 offset = goal - transform.position;
        offset.y = 0f;
        if (offset.magnitude <= distance) return true;

        if (!agent.hasPath && !agent.pathPending)
        {
            goal.y = 0f;
            agent.SetDestination(goal);
        }
        return false;
    }
}
