using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public sealed class ResourceManager : MonoBehaviour
{
    private sealed class Balance
    {
        public int Amount;
        public int Max;
    }

    [SerializeField] private ResourceDictionary resourceDictionary;
    private readonly Dictionary<ResourceType, Balance> balances = new();
    private static ResourceManager instance;
    public static ResourceManager Instance
    {
        get
        {
            if (!instance) instance = FindFirstObjectByType<ResourceManager>();
            if (instance && instance.balances.Count == 0) instance.ResetResources();
            return instance;
        }
    }

    // Resource type, current amount, current limit (-1 means unlimited).
    public event Action<ResourceType, int, int> OnResourceChanged;
    public ResourceSO GetResourceData(ResourceType type) => resourceDictionary[type];

    private void Awake()
    {
        if (instance && instance != this)
        {
            Destroy(this);
            return;
        }
        instance = this;
        if (balances.Count == 0) ResetResources();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public void ResetResources()
    {
        if (!resourceDictionary) throw new InvalidOperationException("Assign ResourceDictionary.");
        foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
        {
            var data = resourceDictionary[type];
            balances[type] = new Balance { Amount = Limit(data.DefaultAmount, data.MaxAmount), Max = data.MaxAmount };
        }
        foreach (var pair in balances) Notify(pair.Key, pair.Value);
    }

    public int GetResource(ResourceType type) => balances[type].Amount;
    public int GetMaxResource(ResourceType type) => balances[type].Max;
    public bool CanUseResource(ResourceType type, int amount) => amount >= 0 && GetResource(type) >= amount;

    public void AddResource(ResourceType type, int amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        var balance = balances[type];
        int next = Limit((long)balance.Amount + amount, balance.Max);
        if (next == balance.Amount) return;
        balance.Amount = next;
        Notify(type, balance);
    }

    public bool UseResource(ResourceType type, int amount)
    {
        if (!CanUseResource(type, amount)) return false;
        if (amount == 0) return true;
        var balance = balances[type];
        balance.Amount -= amount;
        Notify(type, balance);
        return true;
    }

    public void SetMaxResource(ResourceType type, int max)
    {
        if (max < -1) throw new ArgumentOutOfRangeException(nameof(max));
        var balance = balances[type];
        if (balance.Max == max) return;
        balance.Max = max;
        balance.Amount = Limit(balance.Amount, max);
        Notify(type, balance);
    }

    private static int Limit(long amount, int max) => (int)Math.Min(amount, max == -1 ? int.MaxValue : max);
    private void Notify(ResourceType type, Balance balance) =>
        OnResourceChanged?.Invoke(type, balance.Amount, balance.Max);
}
