using UnityEngine;
using UnityEngine.AI;

// Delivers food to the nearest store.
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

    private float retryAfter;
    private float stalled;
    private float remaining = float.PositiveInfinity;
    public bool IsFree => amount == 0 && ant.CanDig && Time.time >= retryAfter;
    public ResourceType CargoType => type;
    public int ReservedAmount => amount;
    public bool IsHolding => isHolding;
    public bool IsSurfaceTrip { get; private set; }

    private void Awake()
    {
        ant   = GetComponent<AntController>();
        agent = GetComponent<NavMeshAgent>();
        path  = new NavMeshPath();
        if (loadView) loadView.SetActive(false);
        GetComponent<Health>().Died += GiveUp;
    }

    public bool TryMeasure(FoodPile target, out float distance)
    {
        distance = float.PositiveInfinity;
        if (!IsFree || !target || !target.HasFreeFood ||
            !NavMesh.SamplePosition(target.transform.position, out var hit, PileReach, agent.areaMask) ||
            !agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
        distance = DigPathFinder.Length(path);
        return true;
    }

    public bool TryCarry(FoodPile target, int space)
    {
        if (space <= 0 || !TryMeasure(target, out _) || !agent.SetPath(path)) return false;
        ResetProgress();
        ant.BeginCarry();
        pile   = target;
        if (!pilePrefab) pilePrefab = target.Source;
        type   = target.Type;
        amount = target.Reserve(Mathf.Min(capacity, space));
        IsSurfaceTrip = SurfaceWorld.IsAbove(target.transform.position);
        return true;
    }

    private void Update()
    {
        if (amount == 0) return;

        if (!isHolding && (ant.State != EAntState.Carry || !agent.isActiveAndEnabled || !agent.isOnNavMesh))
        {
            GiveUp();
            return;
        }
        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh || agent.isOnOffMeshLink) return;
        if (!isHolding)
        {
            PickUp();
            return;
        }

        // A movement order can interrupt delivery, but it must not discard the cargo.
        if (ant.State != EAntState.Carry)
        {
            store = null;
            if (ant.State != EAntState.Idle) return;
            ant.BeginCarry();
        }
        if (Time.time >= retryAfter) BringToStore();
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
        if (type == ResourceType.Sugar)
            ColonyAudio.At("SFX_jinditmul", transform.position, 0.65f, 0.35f);
        SetHolding(true);
        ResetProgress();
        agent.ResetPath();
    }

    private void BringToStore()
    {
        if (!store)
        {
            store = FoodStore.FindNearest(agent, path, out var destination);
            if (!store || !agent.CalculatePath(destination, path) || path.status != NavMeshPathStatus.PathComplete ||
                !agent.SetPath(path))
            {
                RetryDelivery();
                return;
            }
            ResetProgress();
        }
        if (!Reached(store.transform.position, store.Reach)) return;

        amount = store.Deposit(type, amount);
        if (amount == 0) Finish();
        else retryAfter = Time.time + 0.5f; // Another source filled the store during the trip.
    }

    private void RetryDelivery()
    {
        store = null;
        retryAfter = Time.time + 0.5f;
        ResetProgress();
    }

    public void CancelPickup()
    {
        if (!isHolding) GiveUp();
    }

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
        ant.EndCarry();
    }

    internal void RestoreCargo(ResourceType resource, int count)
    {
        type = resource;
        amount = count;
        ant.BeginCarry();
        SetHolding(true);
    }

    private void SetHolding(bool value)
    {
        isHolding = value;
        if (loadView) loadView.SetActive(value);
    }

    private void ResetProgress()
    {
        remaining = float.PositiveInfinity;
        stalled = 0f;
    }

    private bool Reached(Vector3 goal, float distance)
    {
        Vector3 offset = goal - transform.position;
        offset.y = 0f;
        if (offset.magnitude <= distance) return true;
        if (agent.pathPending || agent.isOnOffMeshLink) return false;
        if (isHolding && (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete))
        {
            RetryDelivery();
            return false;
        }
        if (agent.hasPath && agent.remainingDistance < remaining - 0.1f)
        {
            remaining = agent.remainingDistance;
            stalled = 0f;
        }
        else if ((stalled += Time.deltaTime) > 3f)
        {
            agent.ResetPath();
            if (isHolding) RetryDelivery();
            else
            {
                retryAfter = Time.time + 1f;
                GiveUp();
            }
        }
        return false;
    }
}
