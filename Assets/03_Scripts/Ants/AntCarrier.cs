using UnityEngine;
using UnityEngine.AI;

// Lets a worker carry food from a pile to the nearest store.
[RequireComponent(typeof(AntController), typeof(NavMeshAgent), typeof(Health))]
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
    private NavMeshAgent  agent;
    private NavMeshPath   path;

    private FoodPile     pile;
    private FoodStore    store;
    private ResourceType type;
    private int          amount; // Reserved in the pile first, then held by the ant
    private bool         isHolding;

    public bool IsFree => ant.CanDig && amount == 0;

    private void Awake()
    {
        ant   = GetComponent<AntController>();
        agent = GetComponent<NavMeshAgent>();
        path  = new NavMeshPath();
        loadView.SetActive(false);
        GetComponent<Health>().Died += GiveUp;
    }

    public bool TryCarry(FoodPile target)
    {
        if (!IsFree || !agent.CalculatePath(target.transform.position, path)) return false;
        if (path.status != NavMeshPathStatus.PathComplete) return false;

        ant.BeginCarry();
        agent.SetPath(path);
        pile   = target;
        type   = target.Type;
        amount = target.Reserve(capacity);
        return true;
    }

    private void Update()
    {
        if (amount == 0) return;

        // The player or a new job took the ant away.
        if (ant.State != EAntState.Carry) GiveUp();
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
        if (!store) store = FoodStore.FindNearest(transform.position);
        if (!store || !Reached(store.transform.position, store.Reach)) return;

        amount = store.Deposit(type, amount);
        if (amount > 0) GiveUp(); // The store is full.
        else            Finish();
    }

    private void GiveUp()
    {
        if (amount == 0) return;

        if (isHolding)
            pilePrefab.Drop(type, amount, GetComponent<Health>().GroundPosition);
        else if (pile)
            pile.CancelReservation(amount);
        Finish();
    }

    private void Finish()
    {
        amount = 0;
        pile   = null;
        store  = null;
        SetHolding(false);
        ant.EndCarry();
    }

    private void SetHolding(bool value)
    {
        isHolding = value;
        loadView.SetActive(value);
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
