using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// A place where workers bring food: the queen and every storage chamber.
public class FoodStore : MonoBehaviour
{
    private static readonly List<FoodStore> active = new List<FoodStore>();

    [SerializeField, Min(0), Tooltip("Added to the colony's limit for sugar and protein")]
    private int extraCapacity = 50;
    [SerializeField, Min(0f), Tooltip("Ants this close can hand over their food")]
    private float reach = 3f;
    [SerializeField]
    private ContentLabel labelPrefab;

    public float Reach => reach;
    public event System.Action Deposited;

    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);

    private void Start()
    {
        if (ColonySave.Restoring) return;
        AddCapacity(ResourceType.Sugar);
        AddCapacity(ResourceType.Protein);
    }

    public static FoodStore FindNearest(NavMeshAgent agent, NavMeshPath path, out Vector3 destination)
    {
        destination = default;
        FoodStore nearest = null;
        float best = float.PositiveInfinity;
        foreach (var store in active)
        {
            if (!NavMesh.SamplePosition(store.transform.position, out var hit, store.Reach, agent.areaMask) ||
                !agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            float length = DigPathFinder.Length(path);
            if (length >= best) continue;
            nearest = store;
            destination = hit.position;
            best = length;
        }
        return nearest;
    }

    // Returns how much did not fit.
    public int Deposit(ResourceType type, int amount)
    {
        ResourceManager resources = ResourceManager.Instance;
        int before = resources.GetResource(type);
        resources.AddResource(type, amount);
        int stored = resources.GetResource(type) - before;

        if (stored > 0)
        {
            Deposited?.Invoke();
            ContentLabel label = Instantiate(labelPrefab, transform.position, Quaternion.identity);
            label.Show("", Color.white);
            label.FloatAway($"{resources.GetResourceData(type).ResourceName} +{stored}");
        }
        return amount - stored;
    }

    private void AddCapacity(ResourceType type)
    {
        ResourceManager resources = ResourceManager.Instance;
        resources.SetMaxResource(type, resources.GetMaxResource(type) + extraCapacity);
    }
}
